using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace TinyPalworld
{
    public enum Tool { Move, Dig, Suck, Smooth, Collect, Pour, Prop }

    /// <summary>
    /// 등에 메고 다니는 비바리움 = 인벤토리. 잡은 생물이 모두 이 안에서 살며 회복하고 재료를 모읍니다.
    /// 평소에는 플레이어 등에 작게 붙어 있고, 열면 작업대로 옮겨 크게 보여 줍니다(같은 물체라 상태가 그대로 이어짐).
    /// </summary>
    public class Vivarium : MonoBehaviour
    {
        class Resident { public Transform root, model, bubble; public Transform[] wings; public Vector3 dest; public float wait, gather, t; }
        public class Placed { public PropDef def; public Transform t; public float x, z, yaw, scale, growth, bob; }

        class Undo
        {
            public float[][] sim; public float[] used = new float[Db.MatCount]; public int[] bag = new int[Db.Props.Length];
            public List<(PropDef def, float x, float z, float yaw, float scale, float growth)> props = new List<(PropDef, float, float, float, float, float)>();
        }

        static readonly Vector3 Studio = new Vector3(0, 300, 0);
        const float PalScale = 0.6f, Cell = 0.2f;
        const int WornPals = 4;          // 등에 멨을 때 보이는 생물 수
        const float WornPalScale = 1.7f; // 작아도 알아보이게 키우는 배율

        public int level;
        public TankSim sim;
        public readonly List<Placed> props = new List<Placed>();
        public Tool tool = Tool.Pour;
        public int selMat = (int)Mat.Soil, selProp;
        public float brush = 0.9f;
        public bool pouredLand, pouredLiquid, plantedProp; // 목표 확인용

        readonly Dictionary<Pal, Resident> residents = new Dictionary<Pal, Resident>();
        readonly List<Undo> undo = new List<Undo>();
        readonly System.Random rng = new System.Random(5);
        TankMesh mesh;
        Transform shell, ghost, stream, table;
        LineRenderer ring;
        Placed held;
        float acc, meshT, growT, grassT, fxT, ghostYaw, ghostScale = 1, statT;
        float camYaw = 25, camPitch = 34, camDist = 13;
        Vector3 lastPos, lastVel, tilt;
        bool stroking;

        // 환경 통계 (0~1 또는 개수)
        public float waterCover, grassCover, sandCover, wetCover;
        public int trees, flowers, rocks;

        static int GridN(int lv) => 40 + lv * 8;
        static float Wall(int lv) => 4.2f + lv * 0.35f;
        public float Half => sim.size * 0.5f;
        float Inner => Half - 0.3f;
        public int ResidentCount => residents.Count;
        public int UndoCount => undo.Count;
        bool Open => Game.I.mode == Mode.Panel;

        public void Build(Game g)
        {
            sim = new TankSim(GridN(0), Cell, Wall(0));
            sim.Starter();
            for (int i = 0; i < 260; i++) { sim.Step(1 / 60f, 0, 0); if (i % 10 == 0) sim.Grow(rng); }
            sim.Seed(-1, 1, 3.2f, 900);
            mesh = new TankMesh(transform, g.terrainMat, g.grassMat, g.waterMat, g.honeyMat);
            BuildShell();
            Spawn(Db.Props[Db.PropIndex("oak")], -2.2f, 1.4f, 20, 1, 1);
            Spawn(Db.Props[Db.PropIndex("daisy")], -0.6f, 2.4f, 0, 0.9f, 1);

            table = Shapes.Part(null, Shape.Cylinder, Shapes.Lit("#B98A5E"), Studio + Vector3.down * 0.75f, new Vector3(34, 0.3f, 34), default, "Table");
            stream = Shapes.Part(transform, Shape.Cylinder, Shapes.Lit("#FFFFFF"), Vector3.zero, Vector3.one, default, "Stream");
            stream.gameObject.SetActive(false);
            ring = new GameObject("BrushRing").AddComponent<LineRenderer>();
            ring.transform.SetParent(transform, false);
            ring.useWorldSpace = false; ring.loop = true; ring.positionCount = 48; ring.widthMultiplier = 0.06f;
            ring.sharedMaterial = Shapes.Glow("#FFF3C4");
            ring.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ring.gameObject.SetActive(false);
            RefreshMesh(true);
            UpdateStats();
        }

        void BuildShell()
        {
            if (shell) Destroy(shell.gameObject);
            shell = new GameObject("Shell").transform;
            shell.SetParent(transform, false);
            float s = sim.size + 0.08f, wall = sim.wall;
            var wood = Shapes.Lit("#9C6B45"); var glass = Shapes.Glass("#CFF3FF", 0.09f); var rim = Shapes.Lit("#F4EBD6");
            Shapes.Part(shell, Shape.Cube, wood, new Vector3(0, -0.26f, 0), new Vector3(s + 0.5f, 0.5f, s + 0.5f));
            for (int i = 0; i < 4; i++)
            {
                var q = Quaternion.Euler(0, i * 90, 0); var e = new Vector3(0, i * 90, 0);
                Shapes.Part(shell, Shape.Cube, glass, q * new Vector3(0, wall / 2, s / 2 + 0.05f), new Vector3(s, wall, 0.06f), e);
                Shapes.Part(shell, Shape.Cube, rim, q * new Vector3(0, wall, s / 2 + 0.05f), new Vector3(s + 0.2f, 0.16f, 0.18f), e);
                Shapes.Part(shell, Shape.Cube, rim, q * new Vector3(s / 2 + 0.05f, wall / 2, s / 2 + 0.05f), new Vector3(0.18f, wall, 0.18f), e);
            }
        }

        // ---------- 메기 / 펼치기 ----------
        public void Wear(Transform back)
        {
            Cancel();
            float w = 0.85f + level * 0.11f;
            transform.SetParent(back, false);
            transform.localScale = Vector3.one * (w / sim.size);
            transform.localPosition = new Vector3(0, 0.05f, -w * 0.5f - 0.04f);
            transform.localRotation = Quaternion.identity;
            lastPos = transform.position; lastVel = Vector3.zero;
            undo.Clear();
            ApplyDetail();
        }

        public void PlaceOnTable()
        {
            transform.SetParent(null, false);
            transform.localScale = Vector3.one;
            transform.SetPositionAndRotation(Studio, Quaternion.identity);
            camDist = sim.size * 1.5f + 1;
            tilt = Vector3.zero;
            ApplyDetail();
            RefreshMesh(true);
        }

        /// <summary>보유 생물 수로 레벨 갱신. 커졌으면 true.</summary>
        public bool Refresh(int owned)
        {
            int lv = 0;
            while (lv + 1 < Db.VivariumLevels.Length && owned >= Db.VivariumLevels[lv + 1]) lv++;
            if (lv <= level) return false;
            level = lv;
            sim.Resize(GridN(lv), Wall(lv));
            BuildShell();
            undo.Clear();
            RefreshMesh(true);
            return true;
        }

        /// <summary>등에 멨을 때는 간소화: 생물 몇 마리와 지형·물·나무·바위만 보입니다. 숨은 생물도 회복과 수집은 계속합니다.</summary>
        public void ApplyDetail()
        {
            bool full = Open;
            mesh.ShowGrass(full);
            foreach (var p in props) p.t.gameObject.SetActive(full || p.def.tree || p.def.rock);

            var show = new HashSet<Pal>();
            if (!full)
            {
                foreach (var q in Game.I.quick) if (q != null && residents.ContainsKey(q)) show.Add(q);
                var kinds = new HashSet<Species>();
                foreach (var q in show) kinds.Add(q.species);
                foreach (var q in residents.Keys) if (show.Count < WornPals && kinds.Add(q.species)) show.Add(q); // 서로 다른 종 우선
            }
            foreach (var kv in residents)
            {
                kv.Value.root.gameObject.SetActive(full || show.Contains(kv.Key));
                kv.Value.root.localScale = Vector3.one * PalScale * Mathf.Min(kv.Key.species.size, 1.5f) * (full ? 1 : WornPalScale);
            }
        }

        // ---------- 생물 ----------
        public void Add(Pal pal)
        {
            if (residents.ContainsKey(pal)) return;
            var root = new GameObject("Resident_" + pal.species.id).transform;
            root.SetParent(transform, false);
            root.localPosition = PickSpot(pal.species);
            root.localScale = Vector3.one * PalScale * Mathf.Min(pal.species.size, 1.5f);
            var model = Creature.BuildModel(pal.species, root, true);
            residents[pal] = new Resident { root = root, model = model, bubble = model.Find("Bubble"), wings = Creature.FindWings(model), dest = root.localPosition, t = Random.value * 9, gather = Random.value * Db.GatherSeconds * 0.6f };
            if (!Open) ApplyDetail();
        }

        public void Remove(Pal pal)
        {
            if (!residents.TryGetValue(pal, out var r)) return;
            Destroy(r.root.gameObject);
            residents.Remove(pal);
            if (!Open) ApplyDetail();
        }

        bool Suits(Species s, float x, float z)
        {
            if (Mathf.Abs(x) > Inner || Mathf.Abs(z) > Inner) return false;
            if (s.hover > 0) return true;
            if (sim.Sample(sim.rock, x, z) > 0.25f) return false; // 바위는 돌아서 감
            float d = sim.WaterDepth(x, z);
            return s.swims ? d > 0.4f : d < 0.2f && sim.Sample(sim.honey, x, z) < 0.2f;
        }

        Vector3 PickSpot(Species s)
        {
            var p = Vector3.zero;
            for (int i = 0; i < 40; i++)
            {
                p = new Vector3(Random.Range(-Inner, Inner), 0, Random.Range(-Inner, Inner));
                if (Suits(s, p.x, p.z)) break;
            }
            p.y = sim.Surface(p.x, p.z);
            return p;
        }

        void UpdateResidents(float dt)
        {
            foreach (var kv in residents)
            {
                var pal = kv.Key; var r = kv.Value; var s = pal.species;
                r.t += dt;
                bool resting = pal.hp < pal.MaxHp;
                if (resting)
                {
                    pal.hp = Mathf.Min(pal.MaxHp, pal.hp + pal.MaxHp * Db.HealPerSecond * dt);
                    if (pal.hp >= pal.MaxHp * Db.ReviveRatio) pal.down = false;
                }
                else if ((r.gather += dt * (1 + Comfort(s)) * (1 + 0.1f * (pal.level - 1))) >= Db.GatherSeconds)
                {
                    r.gather = 0;
                    Gathered(pal, r);
                }
                if (!r.root.gameObject.activeSelf) continue; // 숨은 생물은 움직임 계산 생략

                var p = r.root.localPosition;
                var to = r.dest - p; to.y = 0;
                bool here = Suits(s, p.x, p.z), moving = !pal.down && to.magnitude > 0.15f;
                if (moving)
                {
                    var next = p + to.normalized * Mathf.Min((s.swims || s.hover > 0 ? 1.4f : 0.9f) * dt, to.magnitude);
                    if (!here || Suits(s, next.x, next.z)) p = next; else r.dest = p; // 길이 막히면 다시 고름
                    r.root.localRotation = Quaternion.Slerp(r.root.localRotation, Quaternion.LookRotation(to), 5 * dt);
                    if (s.swims && here && Random.value < 4 * dt) sim.Ripple(p.x, p.z, 0.02f);
                }
                else if ((r.wait -= dt) < 0) { r.wait = Random.Range(0.5f, 4f); r.dest = PickSpot(s); }

                float ground = sim.Ground(p.x, p.z), surface = sim.Surface(p.x, p.z), body = r.root.localScale.x, y;
                bool swimming = s.swims && surface - ground > 0.35f;
                if (swimming) y = Mathf.Max(ground + 0.02f, Mathf.Lerp(ground, surface, 0.55f) - body * 0.5f + Mathf.Sin(r.t * 1.6f) * 0.08f);
                else if (s.swims) y = surface + 0.3f + Mathf.Sin(r.t * 2) * 0.08f;
                else if (s.hover > 0) y = surface + 0.9f + Mathf.Sin(r.t * 2) * 0.2f;
                else y = Mathf.Max(ground, surface - body * 0.35f) + (moving ? Mathf.Abs(Mathf.Sin(r.t * 9)) * 0.06f : 0);
                if (r.bubble) r.bubble.gameObject.SetActive(!swimming);
                p.y = Mathf.Lerp(p.y, y, 8 * dt);
                r.root.localPosition = p;
                r.model.localRotation = Quaternion.Euler(0, swimming ? Mathf.Sin(r.t * 9) * 8 : 0, pal.down ? 160 : 0);
                r.model.localPosition = Vector3.up * (pal.down ? 0.8f : 0);
                Creature.Flap(r.wings, r.t, s.swims ? 7 : 16);
            }
        }

        void Gathered(Pal pal, Resident r)
        {
            var g = Game.I; var s = pal.species;
            if (Random.value < 0.1f) // 가끔 고향의 자연물을 발견
            {
                var found = System.Array.FindAll(Db.Props, d => d.population > 0 && d.biome == s.biome && d.id != "spring");
                var def = found[Random.Range(0, found.Length)];
                g.bag[System.Array.IndexOf(Db.Props, def)]++;
                g.ui.Toast($"{Db.Ko(s.name, "이", "가")} {Db.Ko(def.name, "을", "를")} 찾아왔습니다!");
                return;
            }
            var m = s.gathers[Random.Range(0, s.gathers.Length)];
            int n = m <= Mat.Water ? 2 : 1;
            g.AddMat(m, n, r.root.position + Vector3.up, Open);
        }

        /// <summary>환경 만족도 0~1. 만족할수록 재료를 빨리 모읍니다(최대 2배).</summary>
        public float Comfort(Species s)
        {
            float v;
            switch (s.id)
            {
                case "ladybug": v = grassCover / 0.25f; break;
                case "butterfly": v = flowers / 4f; break;
                case "snail": v = wetCover / 0.3f; break;
                case "stag": v = trees / 3f; break;
                case "firefly": v = trees / 4f + waterCover / 0.3f; break;
                case "goldfish": v = waterCover / 0.18f; break;
                case "puffer": v = waterCover / 0.3f; break;
                case "scorpion": v = sandCover / 0.25f; break;
                default: v = trees / 6f + rocks / 6f; break;
            }
            return Mathf.Clamp01(v);
        }

        void UpdateStats()
        {
            int k = sim.h.Length, w = 0, g = 0, s = 0, d = 0;
            for (int i = 0; i < k; i++)
            {
                if (sim.water[i] > 0.3f) w++;
                if (sim.grass[i] > 0.3f) g++;
                if (sim.top[TankSim.Sand][i] > 0.5f && sim.water[i] < 0.1f) s++;
                if (sim.wet[i] > 0.4f && sim.water[i] < 0.1f) d++;
            }
            waterCover = w / (float)k; grassCover = g / (float)k; sandCover = s / (float)k; wetCover = d / (float)k;
            trees = props.FindAll(p => p.def.tree).Count; flowers = props.FindAll(p => p.def.flower).Count; rocks = props.FindAll(p => p.def.rock).Count;
        }

        // ---------- 자연물 ----------
        Placed Spawn(PropDef def, float x, float z, float yaw, float scale, float growth)
        {
            var p = new Placed { def = def, t = Shapes.Prop(def.id, transform), x = x, z = z, yaw = yaw, scale = scale, growth = growth, bob = Random.value * 6 };
            props.Add(p);
            SettleProp(p, 1);
            return p;
        }

        void SettleProp(Placed p, float k)
        {
            float ground = sim.Ground(p.x, p.z), surface = sim.Surface(p.x, p.z);
            bool afloat = p.def.floats && surface - ground > 0.12f;
            float y = afloat ? surface - (p.def.id == "lily" ? 0 : 0.12f * p.scale) : ground - 0.03f;
            float sway = afloat ? Mathf.Sin(Time.time * 1.7f + p.bob) * 3 : 0;
            var pos = new Vector3(p.x, Mathf.Lerp(p.t.localPosition.y, y, k), p.z);
            p.t.localPosition = pos;
            p.t.localRotation = Quaternion.Euler(sway, p.yaw, sway * 0.7f);
            p.t.localScale = Vector3.one * p.scale * (p.def.grows ? Mathf.Lerp(0.45f, 1, p.growth) : 1);
        }

        /// <summary>놓인 바위를 액체가 못 지나가는 장애물로 새깁니다. 들고 옮기는 동안에는 막지 않습니다.</summary>
        public void UpdateRocks()
        {
            sim.ClearRocks();
            foreach (var p in props)
            {
                if (p.def.solid == null || p == held) continue;
                float ground = sim.Ground(p.x, p.z) - 0.03f;
                foreach (var (c, r) in p.def.solid)
                {
                    var o = Quaternion.Euler(0, p.yaw, 0) * c * p.scale;
                    sim.StampRock(new Vector3(p.x + o.x, ground + o.y, p.z + o.z), r * p.scale, p.yaw);
                }
            }
        }

        void UpdateProps(float dt)
        {
            foreach (var p in props)
            {
                if (p == held) continue;
                if (p.def.grows && p.growth < 1 && (sim.Sample(sim.wet, p.x, p.z) > 0.25f || p.def.id == "cactus")) p.growth = Mathf.Min(1, p.growth + dt / 45);
                if (p.def.floats && sim.WaterDepth(p.x, p.z) > 0.15f) // 물살을 타고 떠내려감
                {
                    float nx = Mathf.Clamp(p.x + sim.Sample(sim.vx, p.x, p.z) * dt * 0.5f, -Inner, Inner), nz = Mathf.Clamp(p.z + sim.Sample(sim.vz, p.x, p.z) * dt * 0.5f, -Inner, Inner);
                    if (sim.WaterDepth(nx, nz) > 0.12f) { p.x = nx; p.z = nz; }
                }
                if (p.def.id == "spring") sim.Pump(p.x, p.z, 0.9f * dt, rng);
                SettleProp(p, Mathf.Clamp01(10 * dt));
            }
        }

        // ---------- 매 프레임 ----------
        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            if (!Open) Slosh(dt);
            UpdateRocks();
            acc += dt;
            float step = Open ? 1 / 60f : 1 / 30f; // 등에 멨을 때는 계산도 절반
            for (int i = 0; i < 3 && acc >= step; i++) { acc -= step; sim.Step(step, tilt.x, tilt.z); }
            if ((growT += dt) > 0.5f) { growT = 0; sim.Grow(rng); }
            if ((statT += dt) > 1) { statT = 0; UpdateStats(); }
            UpdateProps(dt);
            UpdateResidents(dt);
            if (Open) EditUpdate(dt);
            RefreshMesh(false);
        }

        /// <summary>달리거나 멈추면 등에 멘 비바리움의 물이 출렁입니다.</summary>
        void Slosh(float dt)
        {
            if (dt < 1e-4f) return;
            var vel = (transform.position - lastPos) / dt;
            lastPos = transform.position;
            if (vel.magnitude > 25) { vel = Vector3.zero; lastVel = vel; }
            var a = transform.InverseTransformDirection((vel - lastVel) / dt); a.y = 0;
            lastVel = Vector3.Lerp(lastVel, vel, 12 * dt);
            tilt = Vector3.Lerp(tilt, Vector3.ClampMagnitude(-a * 0.02f, 0.4f), 10 * dt);
        }

        void RefreshMesh(bool force)
        {
            meshT += Time.deltaTime; grassT += Time.deltaTime;
            if (!force && meshT < (Open ? 1 / 45f : 1 / 20f)) return;
            meshT = 0;
            mesh.BuildTerrain(sim);
            mesh.BuildLiquids(sim);
            if ((force || Open) && (force || sim.terrainDirty && grassT > (Open ? 0.25f : 2f))) { grassT = 0; sim.terrainDirty = false; mesh.BuildGrass(sim); }
        }

        // ---------- 편집 ----------
        public void Select(Tool t, int index = -1)
        {
            Cancel();
            tool = t;
            if (t == Tool.Pour) selMat = index;
            if (t == Tool.Prop)
            {
                selProp = index;
                ghostScale = 1;
                ghost = Shapes.Prop(Db.Props[index].id, transform);
                ghost.gameObject.SetActive(false);
            }
        }

        void Cancel()
        {
            held = null; stroking = false;
            if (ghost) Destroy(ghost.gameObject);
            ghost = null;
            if (ring) ring.gameObject.SetActive(false);
            if (stream) stream.gameObject.SetActive(false);
        }

        void EditUpdate(float dt)
        {
            var mouse = Mouse.current; var kb = Keyboard.current; var cam = Game.I.player.cam;
            if (mouse == null || kb == null) return;
            bool overUi = EventSystem.current && EventSystem.current.IsPointerOverGameObject();
            float wheel = overUi ? 0 : mouse.scroll.ReadValue().y;
            bool shift = kb.leftShiftKey.isPressed;

            // 카메라
            if (mouse.rightButton.isPressed && !overUi) { var d = mouse.delta.ReadValue(); camYaw += d.x * 0.25f; camPitch -= d.y * 0.2f; }
            camYaw += ((kb.aKey.isPressed ? 1 : 0) - (kb.dKey.isPressed ? 1 : 0)) * 90 * dt;
            camPitch = Mathf.Clamp(camPitch + ((kb.wKey.isPressed ? 1 : 0) - (kb.sKey.isPressed ? 1 : 0)) * 60 * dt, 6, 86);
            if (!shift && Mathf.Abs(wheel) > 0.01f) camDist = Mathf.Clamp(camDist * (wheel > 0 ? 0.9f : 1.1f), 4, sim.size * 2.4f);
            var rot = Quaternion.Euler(camPitch, camYaw, 0);
            cam.transform.SetPositionAndRotation(Studio + Vector3.up * 1.2f + rot * Vector3.back * camDist, rot);

            if (kb.zKey.wasPressedThisFrame) UndoLast();
            if (kb.rKey.wasPressedThisFrame) { ghostYaw += 30; if (held != null) held.yaw += 30; }
            bool usesBrush = tool == Tool.Dig || tool == Tool.Suck || tool == Tool.Smooth || tool == Tool.Pour;
            if (shift && Mathf.Abs(wheel) > 0.01f)
            {
                float k = wheel > 0 ? 1.1f : 0.9f;
                if (usesBrush) SetBrush(brush * k);
                else if (held != null) held.scale = Mathf.Clamp(held.scale * k, 0.4f, 2.2f);
                else ghostScale = Mathf.Clamp(ghostScale * k, 0.4f, 2.2f);
            }
            if (kb.leftBracketKey.wasPressedThisFrame) SetBrush(brush - 0.15f);
            if (kb.rightBracketKey.wasPressedThisFrame) SetBrush(brush + 0.15f);

            var ray = cam.ScreenPointToRay(mouse.position.ReadValue());
            ray.origin = transform.InverseTransformPoint(ray.origin);
            bool hit = Raycast(ray, out var p) && !overUi;
            bool down = mouse.leftButton.wasPressedThisFrame && hit, hold = mouse.leftButton.isPressed;
            if (!hold) stroking = false;

            ring.gameObject.SetActive(hit && usesBrush);
            if (ring.gameObject.activeSelf)
                for (int i = 0; i < 48; i++)
                {
                    float a = i / 48f * Mathf.PI * 2, x = Mathf.Clamp(p.x + Mathf.Cos(a) * brush, -Half, Half), z = Mathf.Clamp(p.z + Mathf.Sin(a) * brush, -Half, Half);
                    ring.SetPosition(i, new Vector3(x, sim.Surface(x, z) + 0.06f, z));
                }
            if (ghost)
            {
                ghost.gameObject.SetActive(hit && Game.I.CountProp(selProp) > 0);
                bool afloat = Db.Props[selProp].floats && sim.WaterDepth(p.x, p.z) > 0.12f;
                ghost.localPosition = new Vector3(p.x, (afloat ? sim.Surface(p.x, p.z) : sim.Ground(p.x, p.z)) + 0.05f, p.z);
                ghost.localEulerAngles = Vector3.up * ghostYaw;
                ghost.localScale = Vector3.one * ghostScale * (1 + Mathf.Sin(Time.time * 6) * 0.03f);
            }

            stream.gameObject.SetActive(false);
            if (usesBrush)
            {
                if (down) { BeginStroke(); stroking = true; }
                if (stroking && hit) Stroke(p.x, p.z, dt);
            }
            else if (tool == Tool.Prop) { if (down && PlaceProp(selProp, p.x, p.z, ghostYaw, ghostScale)) ghostYaw = Random.Range(0, 360); }
            else
            {
                var target = PickProp(ray);
                if (down && target != null)
                {
                    BeginStroke();
                    if (tool == Tool.Collect) CollectProp(target); else held = target;
                }
                if (held != null)
                {
                    if (!hold) { Burst.Spawn(held.t.position, "#E6D3A1", 6, 2, 0.1f); held = null; }
                    else if (hit)
                    {
                        held.x = Mathf.Clamp(p.x, -Inner, Inner); held.z = Mathf.Clamp(p.z, -Inner, Inner);
                        SettleProp(held, 1);
                        held.t.localPosition += Vector3.up * 0.25f;
                    }
                }
            }
        }

        public void SetBrush(float r) => brush = Mathf.Clamp(r, 0.3f, 2.4f);

        bool Raycast(Ray ray, out Vector3 p)
        {
            for (float d = 0; d < 60; d += 0.08f)
            {
                p = ray.GetPoint(d);
                if (Mathf.Abs(p.x) > Half || Mathf.Abs(p.z) > Half) continue;
                if (p.y <= sim.Surface(p.x, p.z)) return p.y > -0.3f;
            }
            p = default;
            return false;
        }

        Placed PickProp(Ray ray)
        {
            Placed best = null; float bd = float.MaxValue;
            foreach (var o in props)
            {
                float s = o.t.localScale.x;
                var c = o.t.localPosition + Vector3.up * (o.def.tree ? 0.9f : 0.3f) * s;
                float along = Vector3.Dot(c - ray.origin, ray.direction), off = Vector3.Cross(ray.direction, c - ray.origin).magnitude;
                if (off < (o.def.tree ? 0.8f : 0.45f) * Mathf.Max(0.6f, s) && along > 0 && off + along * 0.2f < bd) { bd = off + along * 0.2f; best = o; }
            }
            return best;
        }

        public void BeginStroke()
        {
            var u = new Undo { sim = sim.Snapshot() };
            foreach (var p in props) u.props.Add((p.def, p.x, p.z, p.yaw, p.scale, p.growth));
            undo.Add(u);
            if (undo.Count > 25) undo.RemoveAt(0);
        }

        /// <summary>재료를 쓰거나(+) 되돌려 받습니다(-). 되돌리기를 위해 기록합니다.</summary>
        void Use(int mat, float units)
        {
            Game.I.mats[mat] = Mathf.Max(0, Game.I.mats[mat] - units);
            if (undo.Count > 0) undo[undo.Count - 1].used[mat] += units;
        }

        void UseProp(int index, int n)
        {
            if (Db.Props[index].fromMat is Mat m) { Use((int)m, n); return; }
            Game.I.bag[index] -= n;
            if (undo.Count > 0) undo[undo.Count - 1].bag[index] += n;
        }

        public void UndoLast()
        {
            if (undo.Count == 0) { Game.I.ui.Toast("되돌릴 작업이 없습니다."); return; }
            var u = undo[undo.Count - 1];
            undo.RemoveAt(undo.Count - 1);
            if (!sim.Restore(u.sim)) return;
            for (int i = 0; i < u.used.Length; i++) Game.I.mats[i] = Mathf.Max(0, Game.I.mats[i] + u.used[i]);
            for (int i = 0; i < u.bag.Length; i++) Game.I.bag[i] += u.bag[i];
            foreach (var p in props) Destroy(p.t.gameObject);
            props.Clear();
            foreach (var p in u.props) Spawn(p.def, p.x, p.z, p.yaw, p.scale, p.growth);
            held = null; stroking = false;
            Sfx.Play("click");
        }

        static int SimTarget(int mat) => mat == (int)Mat.Stone ? 0 : mat == (int)Mat.Soil ? 1 : mat == (int)Mat.Sand ? 2 : mat == (int)Mat.Water ? 3 : 4;

        /// <summary>브러시 한 틱. 누르고 있는 동안 매 프레임 호출됩니다.</summary>
        public void Stroke(float x, float z, float dt)
        {
            var g = Game.I;
            float volume = (0.9f + 2.2f * brush * brush) * dt;
            bool fx = (fxT += dt) > 0.05f;
            if (fx) fxT = 0;
            var top = transform.TransformPoint(new Vector3(x, sim.Surface(x, z), z));
            if (tool == Tool.Dig)
            {
                var got = sim.Dig(x, z, brush, volume * 1.3f);
                Use((int)Mat.Stone, -got[0] / Db.UnitVolume); Use((int)Mat.Soil, -got[1] / Db.UnitVolume); Use((int)Mat.Sand, -got[2] / Db.UnitVolume);
                if (fx) Burst.Spawn(top, "#9A6A45", 2, 2.5f, 0.09f);
            }
            else if (tool == Tool.Suck)
            {
                var got = sim.Suck(x, z, brush, volume * 1.8f);
                Use((int)Mat.Water, -got.x / Db.UnitVolume); Use((int)Mat.Honey, -got.y / Db.UnitVolume);
                if (fx && got.x + got.y > 0) Burst.Spawn(top, got.x > got.y ? "#8FDBFF" : "#F2A422", 2, 2.5f, 0.08f);
            }
            else if (tool == Tool.Smooth) sim.Smooth(x, z, brush);
            else if (selMat == (int)Mat.Fiber)
            {
                int n = sim.Seed(x, z, brush, Mathf.Min(6, Mathf.FloorToInt(g.mats[selMat] * 12)));
                Use(selMat, n / 12f);
                if (fx && n > 0) Burst.Spawn(top, "#8BC34A", 2, 2, 0.07f);
            }
            else
            {
                if (g.mats[selMat] < 0.02f) { if (fx) g.ui.Toast($"{Db.Ko(Db.MatNames[selMat], "이", "가")} 부족합니다. 밖에서 E로 채집하세요."); return; }
                bool liquid = selMat == (int)Mat.Water || selMat == (int)Mat.Honey;
                float put = sim.Add(SimTarget(selMat), x, z, liquid ? brush * 0.6f : brush, Mathf.Min(volume, g.mats[selMat] * Db.UnitVolume));
                Use(selMat, put / Db.UnitVolume);
                if (put <= 0) { if (fx) g.ui.Toast("벽 높이까지 가득 찼습니다."); return; }
                if (liquid) pouredLiquid = true; else pouredLand = true;
                if (liquid)
                {
                    float y = sim.Surface(x, z), h = 2.6f, w = (selMat == (int)Mat.Water ? 0.14f : 0.1f) + brush * 0.1f;
                    stream.gameObject.SetActive(true);
                    stream.localPosition = new Vector3(x, y + h / 2, z);
                    stream.localScale = new Vector3(w, h / 2, w) * 1f;
                    stream.GetComponent<MeshRenderer>().sharedMaterial = selMat == (int)Mat.Water ? Shapes.Glass("#7FD4FF", 0.6f) : Shapes.Glass("#F5A623", 0.9f);
                    if (fx && selMat == (int)Mat.Water) Burst.Spawn(top, "#CFF3FF", 3, 2.4f, 0.07f);
                }
                else if (fx) Burst.Spawn(top + Vector3.up * 0.8f, Db.MatHex[selMat], 3, 1.2f, 0.1f);
            }
        }

        public bool PlaceProp(int index, float x, float z, float yaw, float scale)
        {
            if (Game.I.CountProp(index) < 1) { Game.I.ui.Toast($"{Db.Ko(Db.Props[index].name, "이", "가")} 없습니다. 밖에서 E로 채집하세요."); return false; }
            BeginStroke();
            UseProp(index, 1);
            var p = Spawn(Db.Props[index], Mathf.Clamp(x, -Inner, Inner), Mathf.Clamp(z, -Inner, Inner), yaw, scale, 0.25f);
            if (sim.WaterDepth(p.x, p.z) > 0.1f) sim.Ripple(p.x, p.z, 0.25f);
            Burst.Spawn(p.t.position + Vector3.up * 0.2f, "#E6D3A1", 8, 2.4f, 0.1f);
            Sfx.Play("pick");
            plantedProp = true;
            UpdateStats();
            return true;
        }

        public void CollectProp(Placed p)
        {
            props.Remove(p);
            Destroy(p.t.gameObject);
            UseProp(System.Array.IndexOf(Db.Props, p.def), -1);
            Sfx.Play("pick");
            UpdateStats();
        }
    }
}
