using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace TinyWorld
{
    public class VivariumTank : MonoBehaviour
    {
        class Resident
        {
            public Transform root, model;
            public Vector3 goal;
            public float wait, gather, glow, time;
        }

        const float Cell = 0.2f;
        const int GridSize = 40;
        const float WallHeight = 4.2f;
        const float WornWidth = 0.85f;
        const float ResidentScale = 0.72f;
        const float WornResidentScale = 1.1f;
        const float EggScale = 0.55f;
        const int WornResidents = 4;
        const float WarmupSeconds = 4.3f;

        [Tooltip("등에 메는 자리")] public Transform back;
        [Tooltip("펼쳐 놓는 자리")] public Transform table;
        public Material terrainMaterial, grassMaterial, waterMaterial, honeyMaterial;
        public Transform floor;
        [Tooltip("유리벽 4면. 자식은 유리, 위 테두리, 모서리 기둥 순서")] public Transform[] sides;

        public TankSim Sim { get; private set; }
        public TankEditor Editor { get; private set; }
        public TankMood Mood { get; private set; }
        public bool Opened { get; private set; }
        public float Half => Sim.size * 0.5f;
        public float Inner => Half - 0.3f;

        Vivarium vivarium;
        GameDatabase database;
        TankMesh mesh;
        readonly Dictionary<CreatureInstance, Resident> residents = new Dictionary<CreatureInstance, Resident>();
        readonly Dictionary<Egg, Transform> eggs = new Dictionary<Egg, Transform>();
        readonly Dictionary<PlacedProp, Transform> props = new Dictionary<PlacedProp, Transform>();
        readonly System.Random random = new System.Random(5);
        float simTime, meshTime, growTime, grassTime, statTime, pulse, terrainTime;
        Vector3 lastPosition, lastVelocity, tilt, wornScale;

        public void Build(Vivarium vivarium, GameDatabase database, SaveData saved)
        {
            this.vivarium = vivarium;
            this.database = database;
            Editor = GetComponent<TankEditor>();
            Sim = new TankSim(GridSize, Cell, WallHeight);
            if (saved == null || !Sim.Restore(System.Array.ConvertAll(saved.tank, SaveData.Unpack))) Fill();
            mesh = new TankMesh(transform, terrainMaterial, grassMaterial, waterMaterial, honeyMaterial);
            FitShell();
            Mood = GetComponent<TankMood>();
            if (Mood != null) Mood.Build(this, saved);
            if (saved == null) SpawnStarters();
            else foreach (var p in saved.placed.Select(p => p.Load(database)).Where(p => p != null)) Spawn(p);
            UpdateStats();
            Wear();
            Sync();
        }

        void Fill()
        {
            Sim.Starter();
            for (int i = 0; i < WarmupSeconds * 60f; i++)
            {
                Sim.Step(1f / 60f, 0f, 0f);
                if (i % 10 == 0) Sim.Grow(random);
            }
            Sim.Seed(-1f, 1f, 3.2f, 900);
        }

        void SpawnStarters()
        {
            var tree = System.Array.Find(database.props, p => p.tree && p.bonus == 0f);
            var flower = System.Array.Find(database.props, p => p.flower);
            Spawn(new PlacedProp { data = tree, x = -2.2f, z = 1.4f, yaw = 20f });
            Spawn(new PlacedProp { data = flower, x = -0.6f, z = 2.4f, scale = 0.9f });
        }

        public void Save(SaveData data)
        {
            data.tank = System.Array.ConvertAll(Sim.Snapshot(), SaveData.Pack);
            if (Mood != null) Mood.Save(data);
        }

        void FitShell()
        {
            float size = Sim.size + 0.08f, wall = Sim.wall;
            floor.localPosition = new Vector3(0f, -0.26f, 0f);
            floor.localScale = new Vector3(size + 0.5f, 0.5f, size + 0.5f);
            foreach (var side in sides)
            {
                Transform glass = side.GetChild(0), rim = side.GetChild(1), post = side.GetChild(2);
                glass.localPosition = new Vector3(0f, wall / 2f, size / 2f + 0.05f);
                glass.localScale = new Vector3(size, wall, 0.06f);
                rim.localPosition = new Vector3(0f, wall, size / 2f + 0.05f);
                rim.localScale = new Vector3(size + 0.24f, 0.16f, 0.18f);
                post.localPosition = new Vector3(size / 2f + 0.05f, wall / 2f, size / 2f + 0.05f);
                post.localScale = new Vector3(0.18f, wall, 0.18f);
            }
        }

        public void Wear()
        {
            Opened = false;
            Editor.Cancel();
            Editor.ClearUndo();
            wornScale = Vector3.one * (WornWidth / Sim.size);
            transform.SetParent(back, false);
            transform.localScale = wornScale;
            transform.localPosition = new Vector3(0f, 0f, -WornWidth * 0.5f);
            transform.localRotation = Quaternion.identity;
            lastPosition = transform.position;
            lastVelocity = Vector3.zero;
            ApplyDetail();
            RefreshMesh(true);
        }

        public void PlaceOnTable()
        {
            Opened = true;
            transform.SetParent(table, false);
            transform.localScale = Vector3.one;
            transform.localPosition = Vector3.zero;
            transform.localRotation = Quaternion.identity;
            tilt = Vector3.zero;
            if (Mood != null) Mood.Light();
            ApplyDetail();
            RefreshMesh(true);
        }

        public void Pulse() => pulse = 1f;

        public void Sync()
        {
            foreach (var gone in residents.Keys.Where(c => c == vivarium.Out || !vivarium.Residents.Contains(c)).ToList())
            {
                Destroy(residents[gone].root.gameObject);
                residents.Remove(gone);
            }
            foreach (var c in vivarium.Residents)
                if (c != vivarium.Out && !residents.ContainsKey(c)) AddResident(c);
            foreach (var egg in vivarium.Eggs)
                if (!eggs.ContainsKey(egg)) LayEgg(egg);
            ApplyDetail();
        }

        void LayEgg(Egg egg)
        {
            var parent = residents.FirstOrDefault(r => r.Key.species == egg.child.species).Value;
            var view = MeshMerge.Copy(database.egg, transform).transform;
            var at = parent != null && !egg.child.species.swims ? parent.root.localPosition : PickSpot(false);
            view.localPosition = new Vector3(at.x, Sim.Ground(at.x, at.z), at.z);
            eggs[egg] = view;
        }

        public void Hatch(Egg egg)
        {
            var view = eggs[egg];
            eggs.Remove(egg);
            var at = view.localPosition;
            Fx.Burst(view.position, Palette.Cream, Opened ? 26 : 8, Opened ? 3.5f : 1.5f);
            if (Opened) Fx.Confetti(view.position + Vector3.up, 24);
            Destroy(view.gameObject);
            Sync();
            if (residents.TryGetValue(egg.child, out var baby)) baby.root.localPosition = baby.goal = at;
        }

        void UpdateEggs()
        {
            foreach (var egg in eggs)
            {
                var p = egg.Value.localPosition;
                p.y = Mathf.Max(Sim.Ground(p.x, p.z), Sim.Surface(p.x, p.z) - 0.25f);
                egg.Value.localPosition = p;
                float shiver = Mathf.Sin(Time.time * Mathf.Lerp(3f, 26f, egg.Key.Ripe)) * 14f * egg.Key.Ripe * egg.Key.Ripe;
                egg.Value.localRotation = Quaternion.Euler(shiver * 0.5f, p.x * 90f, shiver);
                egg.Value.localScale = Vector3.one * EggScale * (0.8f + egg.Key.Ripe * 0.2f);
            }
        }

        public Transform ViewOf(CreatureInstance creature) => residents.TryGetValue(creature, out var r) ? r.root : null;

        public CreatureInstance PickResident(Ray ray)
        {
            CreatureInstance best = null;
            float nearest = float.MaxValue;
            foreach (var r in residents)
            {
                float scale = r.Value.root.localScale.x;
                var center = r.Value.root.localPosition + Vector3.up * (r.Key.species.height * 0.45f * scale);
                float along = Vector3.Dot(center - ray.origin, ray.direction), off = Vector3.Cross(ray.direction, center - ray.origin).magnitude;
                if (along < 0f || along >= nearest || off > Mathf.Max(0.3f, 0.8f * scale)) continue;
                nearest = along;
                best = r.Key;
            }
            return best;
        }

        void AddResident(CreatureInstance creature)
        {
            var root = new GameObject("Resident " + creature.species.name).transform;
            root.SetParent(transform, false);
            root.localPosition = PickSpot(creature.species.swims);
            var model = MeshMerge.Copy(creature.species.model, root).transform;
            Tint.Apply(model, creature);
            residents[creature] = new Resident
            {
                root = root,
                model = model,
                goal = root.localPosition,
                time = Random.value * 9f,
                gather = Random.value * Vivarium.GatherSeconds * 0.6f
            };
        }

        void ApplyDetail()
        {
            mesh.ShowGrass(Opened);
            foreach (var p in props) p.Value.gameObject.SetActive(Opened || p.Key.data.tree || p.Key.data.rock);
            var worn = vivarium.Residents.Where(residents.ContainsKey).Take(WornResidents).ToList();
            foreach (var r in residents)
            {
                r.Value.root.gameObject.SetActive(Opened || worn.Contains(r.Key));
                r.Value.root.localScale = Vector3.one * (Opened ? ResidentScale : WornResidentScale) * r.Key.Size;
            }
            foreach (var egg in eggs.Values) egg.gameObject.SetActive(Opened);
        }

        bool Suits(bool swims, float x, float z)
        {
            if (Mathf.Abs(x) > Inner || Mathf.Abs(z) > Inner) return false;
            if (Sim.Sample(Sim.rock, x, z) > 0.25f) return false;
            float depth = Sim.WaterDepth(x, z);
            return swims ? depth > 0.4f : depth < 0.2f && Sim.Sample(Sim.honey, x, z) < 0.2f;
        }

        Vector3 PickSpot(bool swims)
        {
            var p = Vector3.zero;
            for (int i = 0; i < 40; i++)
            {
                p = new Vector3(Random.Range(-Inner, Inner), 0f, Random.Range(-Inner, Inner));
                if (Suits(swims, p.x, p.z)) break;
            }
            p.y = Sim.Surface(p.x, p.z);
            return p;
        }

        void UpdateResidents(float dt)
        {
            foreach (var pair in residents)
            {
                var creature = pair.Key;
                var species = creature.species;
                var r = pair.Value;
                r.time += dt;
                if (creature.HpRatio >= 1f && (r.gather += dt * (1f + vivarium.Comfort(species) + (creature.Has(Trait.Busy) ? Traits.BusyGather : 0f))) >= Vivarium.GatherSeconds)
                {
                    r.gather = 0f;
                    GameManager.Instance.OnGathered(species, r.root.position + Vector3.up);
                }
                if (creature.Has(Trait.Shiny) && (r.glow += dt) >= Traits.ShinySeconds)
                {
                    r.glow = 0f;
                    GameManager.Instance.Gather(Mat.Glow, r.root.position + Vector3.up);
                }
                if (r.root.gameObject.activeSelf) MoveResident(r, creature, dt);
            }
        }

        void MoveResident(Resident r, CreatureInstance creature, float dt)
        {
            bool swims = creature.species.swims;
            var p = r.root.localPosition;
            var to = r.goal - p;
            to.y = 0f;
            bool moving = !creature.Fainted && to.magnitude > 0.15f;
            if (moving)
            {
                bool here = Suits(swims, p.x, p.z);
                var next = p + to.normalized * Mathf.Min((swims ? 1.1f : 0.6f) * dt, to.magnitude);
                if (!here || Suits(swims, next.x, next.z)) p = next; else r.goal = p;
                r.root.localRotation = Quaternion.Slerp(r.root.localRotation, Quaternion.LookRotation(to), 5f * dt);
                if (swims && here && Random.value < 4f * dt) Sim.Ripple(p.x, p.z, 0.02f);
            }
            else if ((r.wait -= dt) < 0f)
            {
                r.wait = Random.Range(0.5f, 4f);
                r.goal = PickSpot(swims);
            }

            float ground = Sim.Ground(p.x, p.z), surface = Sim.Surface(p.x, p.z), body = r.root.localScale.x * creature.species.height;
            bool swimming = swims && surface - ground > 0.35f;
            float y = swimming ? Mathf.Lerp(ground, surface, 0.55f) - body * 0.4f + Mathf.Sin(r.time * 1.6f) * 0.08f : surface - body * 0.35f;
            p.y = Mathf.Lerp(p.y, Mathf.Max(ground, y), 8f * dt);
            r.root.localPosition = p;
            r.model.localRotation = Quaternion.Euler(0f, swimming ? Mathf.Sin(r.time * 6f) * 6f : 0f, creature.Fainted ? 160f : 0f);
            r.model.localPosition = creature.Fainted ? Vector3.up * creature.species.height * 0.8f : Vector3.zero;
            float stretch = moving ? Mathf.Sin(r.time * 6f) * 0.06f : Mathf.Sin(r.time * 2.6f) * 0.025f;
            r.model.localScale = new Vector3(1f - stretch, 1f - stretch, 1f + stretch * 2f);
        }

        void UpdateStats()
        {
            int n = Sim.h.Length, water = 0, grass = 0, sand = 0, wet = 0;
            for (int i = 0; i < n; i++)
            {
                if (Sim.water[i] > 0.3f) water++;
                if (Sim.grass[i] > 0.3f) grass++;
                if (Sim.water[i] >= 0.1f) continue;
                if (Sim.top[TankSim.Sand][i] > 0.5f) sand++;
                if (Sim.wet[i] > 0.4f) wet++;
            }
            vivarium.Stats = new TankStats
            {
                water = water / (float)n,
                grass = grass / (float)n,
                sand = sand / (float)n,
                wet = wet / (float)n,
                trees = vivarium.Props.Count(p => p.data.tree),
                flowers = vivarium.Props.Count(p => p.data.flower),
                rocks = vivarium.Props.Count(p => p.data.rock)
            };
        }

        public Transform ViewOf(PlacedProp p) => props[p];

        public Transform CreateModel(PropData data)
        {
            var model = MeshMerge.Copy(data.model, transform).transform;
            foreach (var c in model.GetComponentsInChildren<Collider>()) c.enabled = false;
            return model;
        }

        public void Spawn(PlacedProp p)
        {
            vivarium.Props.Add(p);
            props[p] = CreateModel(p.data);
            Settle(p, 1f);
            UpdateStats();
        }

        public void Remove(PlacedProp p)
        {
            Destroy(props[p].gameObject);
            props.Remove(p);
            vivarium.Props.Remove(p);
            UpdateStats();
        }

        public float RestHeight(PropData data, float x, float z, float scale)
        {
            float ground = Sim.Ground(x, z), surface = Sim.Surface(x, z);
            return data.floats && surface - ground > 0.12f ? surface - data.draft * scale : ground - 0.03f;
        }

        public void Settle(PlacedProp p, float blend)
        {
            var t = props[p];
            float sway = p.data.floats && Sim.WaterDepth(p.x, p.z) > 0.12f ? Mathf.Sin(Time.time * 1.7f + p.yaw) * 3f : 0f;
            t.localPosition = new Vector3(p.x, Mathf.Lerp(t.localPosition.y, RestHeight(p.data, p.x, p.z, p.scale) + p.lift, blend), p.z);
            t.localRotation = Quaternion.Euler(sway, p.yaw, sway * 0.7f);
            t.localScale = Vector3.one * p.Size;
        }

        void UpdateRocks()
        {
            Sim.ClearRocks();
            foreach (var p in vivarium.Props)
            {
                if (p == Editor.Held) continue;
                float ground = Sim.Ground(p.x, p.z) - 0.03f + p.lift;
                foreach (var solid in p.data.solids)
                {
                    var at = Quaternion.Euler(0f, p.yaw, 0f) * solid.center * p.Size;
                    Sim.StampRock(new Vector3(p.x + at.x, ground + at.y, p.z + at.z), solid.radius * p.Size, p.yaw);
                }
            }
        }

        void UpdateProps(float dt)
        {
            foreach (var p in vivarium.Props)
            {
                if (p == Editor.Held) continue;
                if (p.data.grows && (p.data.growsDry || Sim.Sample(Sim.wet, p.x, p.z) > 0.25f)) p.growth = Mathf.Min(1f, p.growth + dt / 45f);
                if (p.data.floats && Sim.WaterDepth(p.x, p.z) > 0.15f)
                {
                    float x = Mathf.Clamp(p.x + Sim.Sample(Sim.vx, p.x, p.z) * dt * 0.5f, -Inner, Inner);
                    float z = Mathf.Clamp(p.z + Sim.Sample(Sim.vz, p.x, p.z) * dt * 0.5f, -Inner, Inner);
                    if (Sim.WaterDepth(x, z) > 0.12f) { p.x = x; p.z = z; }
                }
                if (p.data.pumps) Sim.Pump(p.x, p.z, 0.9f * dt, random);
                Settle(p, Mathf.Clamp01(10f * dt));
            }
        }

        void Update()
        {
            if (Sim == null) return;
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            if (!Opened)
            {
                Slosh(dt);
                pulse = Mathf.MoveTowards(pulse, 0f, 2.2f * dt);
                transform.localScale = wornScale * (1f + Mathf.Sin(pulse * Mathf.PI * 3f) * pulse * 0.28f);
            }
            UpdateRocks();
            simTime += dt;
            float step = Opened ? 1f / 60f : 1f / 30f;
            for (int i = 0; i < 3 && simTime >= step; i++)
            {
                simTime -= step;
                Sim.Step(step, tilt.x, tilt.z);
            }
            if ((growTime += dt) > 0.5f) { growTime = 0f; Sim.Grow(random); }
            if ((statTime += dt) > 1f) { statTime = 0f; UpdateStats(); }
            UpdateProps(dt);
            UpdateResidents(dt);
            UpdateEggs();
            RefreshMesh(false);
        }

        void Slosh(float dt)
        {
            if (dt < 1e-4f) return;
            var velocity = (transform.position - lastPosition) / dt;
            lastPosition = transform.position;
            if (velocity.magnitude > 25f) velocity = lastVelocity = Vector3.zero;
            var push = Quaternion.Inverse(transform.rotation) * ((velocity - lastVelocity) / dt);
            push.y = 0f;
            lastVelocity = Vector3.Lerp(lastVelocity, velocity, 12f * dt);
            tilt = Vector3.Lerp(tilt, Vector3.ClampMagnitude(-push * 0.02f, 0.4f), 10f * dt);
        }

        void RefreshMesh(bool force)
        {
            meshTime += Time.deltaTime;
            grassTime += Time.deltaTime;
            terrainTime += Time.deltaTime;
            if (!force && meshTime < (Opened ? 1f / 45f : 1f / 20f)) return;
            // 등에 메고 있을 때: 화면(그림자 포함)에 안 보이면 만들지 않고, 보이게 되면 바로 만든다.
            // 땅은 천천히 바뀌므로 1초에 10번, 물은 예전처럼 1초에 20번 만든다.
            if (!force && !Opened && !mesh.Seen) return;
            meshTime = 0f;
            if (force || Opened || terrainTime >= 0.1f)
            {
                terrainTime = 0f;
                mesh.BuildTerrain(Sim);
            }
            mesh.BuildLiquids(Sim);
            if (!force && !(Opened && Sim.terrainDirty && grassTime > 0.25f)) return;
            grassTime = 0f;
            Sim.terrainDirty = false;
            mesh.BuildGrass(Sim);
        }

        public Transform AddTinyBoss(GameObject model)
        {
            var boss = Instantiate(model, transform).transform;
            boss.localScale = Vector3.one * 0.22f;
            boss.localPosition = new Vector3(0f, Sim.Surface(0f, 0f), 0f);
            boss.localRotation = Quaternion.Euler(0f, 180f, 0f);
            return boss;
        }
    }
}
