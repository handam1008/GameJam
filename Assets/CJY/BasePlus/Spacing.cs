using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using TinyWorld;
using UnityEngine;

namespace BasePlus
{
    /// 달팽이의 바닥 자리. 모델 크기에 맞춘 타원으로 본다.
    public struct Foot
    {
        public Vector2 centre, half;
        public float height;

        static readonly Dictionary<GameObject, Foot> known = new Dictionary<GameObject, Foot>();

        public static Foot Of(SpeciesData species)
        {
            if (known.TryGetValue(species.model, out var foot)) return foot;
            Vector3 min = Vector3.positiveInfinity, max = Vector3.negativeInfinity;
            void Take(Matrix4x4 matrix, Bounds box)
            {
                for (int i = 0; i < 8; i++)
                {
                    var corner = box.center + Vector3.Scale(box.extents, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1));
                    var p = matrix.MultiplyPoint3x4(corner);
                    min = Vector3.Min(min, p);
                    max = Vector3.Max(max, p);
                }
            }
            foreach (var filter in species.model.GetComponentsInChildren<MeshFilter>())
                if (filter.sharedMesh != null) Take(filter.transform.localToWorldMatrix, filter.sharedMesh.bounds);
            foreach (var skin in species.model.GetComponentsInChildren<SkinnedMeshRenderer>())
                if (skin.sharedMesh != null) Take(skin.transform.localToWorldMatrix, skin.sharedMesh.bounds);
            if (min.x > max.x) { min = new Vector3(-species.radius, 0f, -species.radius); max = new Vector3(species.radius, species.height, species.radius); }
            foot.centre = new Vector2(min.x + max.x, min.z + max.z) * 0.5f;
            foot.half = Vector2.Max(new Vector2(max.x - min.x, max.z - min.z) * 0.5f, Vector2.one * 0.1f);
            foot.height = max.y;
            return known[species.model] = foot;
        }
    }

    /// 땅 위에 놓인 타원 하나
    public struct Oval
    {
        public Vector2 at, half, ahead;
        public float bottom, height;

        public Oval(Foot foot, Vector3 position, Quaternion turn, float scale)
        {
            var forward = turn * Vector3.forward;
            ahead = new Vector2(forward.x, forward.z).normalized;
            if (ahead == Vector2.zero) ahead = Vector2.up;
            var right = new Vector2(ahead.y, -ahead.x);
            at = new Vector2(position.x, position.z) + (right * foot.centre.x + ahead * foot.centre.y) * scale;
            half = foot.half * scale;
            bottom = position.y;
            height = foot.height * scale;
        }

        float Reach(Vector2 way)
        {
            float x = way.x * ahead.y - way.y * ahead.x, z = Vector2.Dot(way, ahead);
            return half.x * half.y / Mathf.Sqrt(half.y * half.y * x * x + half.x * half.x * z * z);
        }

        /// 겹친 깊이. way는 b에서 a로 가는 방향이다. 위아래로 떨어져 있으면 겹친 것이 아니다.
        public static float Depth(in Oval a, in Oval b, out Vector2 way)
        {
            way = Vector2.up;
            // 막 태어나 크기가 0인 달팽이는 자리를 차지하지 않는다.
            if (Mathf.Min(Mathf.Min(a.half.x, a.half.y), Mathf.Min(b.half.x, b.half.y)) < 0.001f) return 0f;
            var gap = a.at - b.at;
            float distance = gap.magnitude;
            way = distance > 0.001f ? gap / distance : b.ahead;
            if (a.bottom > b.bottom + b.height * 0.8f || b.bottom > a.bottom + a.height * 0.8f) return 0f;
            return Mathf.Max(0f, a.Reach(way) + b.Reach(way) - distance);
        }
    }

    /// 겹친 달팽이끼리 서로 밀어내고, 나무나 바위 같은 환경물 밖으로도 밀어낸다. 움직임이 다 정해진 뒤, 카메라가 보기 전에 돈다.
    [DefaultExecutionOrder(-50)]
    public class Spacing : MonoBehaviour
    {
        const float Quickness = 20f, FieldSpeed = 4f, TankSpeed = 3f, GiveUp = 0.7f;
        const int SettlePasses = 60, SettleFrames = 10;
        const float TitleRoom = 1.12f;

        class Tenant
        {
            public CreatureInstance creature;
            public Transform root;
            public object resident;
            public float blocked;
            public Oval oval;
        }

        class Walker
        {
            public Creature creature;
            public CharacterController body;
            public Oval oval;
            public Vector2 shove;
            public float blocked;
        }

        static readonly BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
        // 정면으로 만나면 서로 미느라 멈춰 버려서, 살짝 옆으로 비켜 돌아가게 한다.
        static readonly FieldInfo TitleSnail = typeof(ThirdPersonCamera).GetField("titleSnail", Hidden);
        const float SideStep = 20f;
        static readonly float[] Turns = { 0f, 45f, -45f, 80f, -80f };

        readonly Dictionary<CreatureInstance, Tenant> tenants = new Dictionary<CreatureInstance, Tenant>();
        readonly List<Tenant> inside = new List<Tenant>();
        readonly List<Walker> walkers = new List<Walker>();
        readonly List<Oval> blocks = new List<Oval>();
        static readonly FieldInfo WanderPoint = typeof(Creature).GetField("wanderPoint", Hidden);
        IDictionary residents;
        FieldInfo goal;
        bool? opened;
        int settling;
        SpeciesData titleKind;
        bool title;
        Oval titleOval;

        static GameManager Game => GameManager.Instance;

        static Vector2 Turn(Vector2 way, float degrees)
        {
            float cos = Mathf.Cos(degrees * Mathf.Deg2Rad), sin = Mathf.Sin(degrees * Mathf.Deg2Rad);
            return new Vector2(way.x * cos - way.y * sin, way.x * sin + way.y * cos);
        }

        static Vector2 Aside(Vector2 way) => Turn(way, SideStep);

        void LateUpdate()
        {
            if (Game == null || Game.tank.Sim == null || Time.deltaTime <= 0f) return;
            Tank(Game.tank, Time.deltaTime);
            Field(Time.deltaTime);
        }

        void Tank(VivariumTank tank, float dt)
        {
            if (residents == null) residents = typeof(VivariumTank).GetField("residents", Hidden)?.GetValue(tank) as IDictionary;
            inside.Clear();
            foreach (var c in Game.Vivarium.Residents)
            {
                var root = tank.ViewOf(c);
                if (root == null || !root.gameObject.activeSelf) continue;
                if (!tenants.TryGetValue(c, out var tenant) || tenant.root != root)
                    tenants[c] = tenant = new Tenant { creature = c, root = root, resident = residents?[c] };
                if (goal == null && tenant.resident != null) goal = tenant.resident.GetType().GetField("goal", Hidden);
                inside.Add(tenant);
            }
            if (inside.Count < tenants.Count / 2 - 8) tenants.Clear();

            // 비바리움을 펼치거나 다시 멜 때는 크기와 보이는 달팽이가 바뀌므로 그 자리에서 바로 떼어 놓는다.
            if (opened != tank.Opened) settling = SettleFrames;
            bool settle = settling-- > 0;
            FindTitle(tank);
            FindBlocks(tank);
            opened = tank.Opened;
            for (int i = settle ? SettlePasses : 1; i > 0; i--)
                if (!Part(tank, settle ? 1f : 1f - Mathf.Exp(-Quickness * dt), settle ? 0f : dt)) break;
        }

        /// 시작 화면에는 비바리움 식구가 아닌 달팽이 한 마리가 세워져 있다. 이 달팽이는 그대로 두고 식구들이 비킨다.
        void FindTitle(VivariumTank tank)
        {
            var root = Game.view != null && !Game.view.RevealComplete ? TitleSnail?.GetValue(Game.view) as Transform : null;
            title = root != null;
            if (!title) return;
            if (titleKind == null) titleKind = Game.database.SpeciesNamed("Snail_Apple");
            titleOval = new Oval(Foot.Of(titleKind), root.localPosition, root.localRotation, root.localScale.x * TitleRoom);
        }

        void FindBlocks(VivariumTank tank)
        {
            blocks.Clear();
            foreach (var p in Game.Vivarium.Props)
            {
                var feet = Obstacle.InTank(p.data);
                if (feet.Length == 0) continue;
                var view = tank.ViewOf(p);
                if (!view.gameObject.activeSelf) continue;
                foreach (var foot in feet) blocks.Add(new Oval(foot, view.localPosition, Quaternion.Euler(0f, p.yaw, 0f), p.Size));
            }
        }

        /// 비킬 자리가 없으면 그쪽으로 가기를 그만둔다.
        bool Unblock(VivariumTank tank, float share, float dt)
        {
            bool any = false;
            foreach (var t in inside)
            {
                if (Mating.Holds(t.creature)) continue;
                foreach (var block in blocks)
                {
                    float depth = Oval.Depth(t.oval, block, out var way);
                    if (depth <= 0.005f) continue;
                    any = true;
                    var move = Aside(way) * (depth * share);
                    if (dt > 0f) move = Vector2.ClampMagnitude(move, TankSpeed * dt);
                    if (!Shift(tank, t, move, dt) && goal != null && t.resident != null) goal.SetValue(t.resident, t.root.localPosition);
                }
            }
            return any;
        }

        bool Part(VivariumTank tank, float share, float dt)
        {
            foreach (var t in inside) t.oval = OvalOf(t);
            bool any = false;
            if (title)
                foreach (var t in inside)
                {
                    titleOval.bottom = t.oval.bottom;
                    float depth = Oval.Depth(t.oval, titleOval, out var way);
                    if (depth <= 0.005f) continue;
                    any = true;
                    // 주인공 앞으로 나와 얼굴을 가리지 않게 뒤쪽으로 비킨다.
                    way = new Vector2(way.x, Mathf.Abs(way.y));
                    var move = way * (depth * share);
                    if (dt > 0f) move = Vector2.ClampMagnitude(move, TankSpeed * dt);
                    if (!Shift(tank, t, move, dt)) Slide(tank, t, move, dt, true);
                }
            for (int i = 0; i < inside.Count; i++)
                for (int j = i + 1; j < inside.Count; j++)
                {
                    Tenant a = inside[i], b = inside[j];
                    float depth = Oval.Depth(a.oval, b.oval, out var way);
                    if (depth <= 0.005f) continue;
                    // 짝짓는 두 마리는 붙어 있어야 하므로 밀지 않고, 다른 달팽이가 비킨다.
                    bool heldA = Mating.Holds(a.creature), heldB = Mating.Holds(b.creature);
                    if (heldA && heldB) continue;
                    any = true;
                    var move = Aside(way) * (depth * share);
                    if (dt > 0f) move = Vector2.ClampMagnitude(move, TankSpeed * dt);
                    if (heldA) { Shift(tank, b, -move, dt); continue; }
                    if (heldB) { Shift(tank, a, move, dt); continue; }
                    // 한쪽이 벽이나 물에 막히면 다른 쪽이 마저 비킨다.
                    if (!Shift(tank, a, move * 0.5f, dt)) Shift(tank, b, -move, dt);
                    else if (!Shift(tank, b, move * -0.5f, dt)) Shift(tank, a, move * 0.5f, dt);
                }
            // 환경물은 움직이지 않으므로 마지막에 맞춘다.
            return Unblock(tank, share, dt) || any;
        }

        static Oval OvalOf(Tenant t) => new Oval(Foot.Of(t.creature.species), t.root.localPosition, t.root.localRotation, t.root.localScale.x);

        /// 곧장 비킬 수 없으면 물가나 벽을 따라 옆으로 비킨다.
        bool Shift(VivariumTank tank, Tenant t, Vector2 move, float dt)
        {
            foreach (float turn in Turns)
                if (Slide(tank, t, turn == 0f ? move : Turn(move, turn), dt)) return true;
            return false;
        }

        bool Slide(VivariumTank tank, Tenant t, Vector2 move, float dt, bool anywhere = false)
        {
            var from = t.root.localPosition;
            var to = from + new Vector3(move.x, 0f, move.y);
            bool swims = t.creature.species.swims;
            if (!anywhere && !Suits(tank, swims, to) && Suits(tank, swims, from)) return false;
            to.x = Mathf.Clamp(to.x, -tank.Inner, tank.Inner);
            to.z = Mathf.Clamp(to.z, -tank.Inner, tank.Inner);
            t.root.localPosition = to;
            t.oval.at += new Vector2(to.x - from.x, to.z - from.z);
            if (goal == null || t.resident == null) return true;

            var aim = (Vector3)goal.GetValue(t.resident);
            var ahead = new Vector2(aim.x - from.x, aim.z - from.z);
            if (ahead.magnitude <= 0.16f || t.creature.Fainted)
            {
                // 쉬던 달팽이는 밀려난 자리에서 그대로 쉰다.
                goal.SetValue(t.resident, to);
                t.blocked = 0f;
            }
            else if (Vector2.Dot(move, ahead) < 0f && (t.blocked += dt) > GiveUp)
            {
                // 가려던 곳에 다른 달팽이가 있으면 포기하고 새 자리를 고른다.
                goal.SetValue(t.resident, to);
                t.blocked = 0f;
            }
            return true;
        }

        /// VivariumTank.Suits와 같은 규칙
        public static bool Suits(VivariumTank tank, bool swims, Vector3 p)
        {
            if (Mathf.Abs(p.x) > tank.Inner || Mathf.Abs(p.z) > tank.Inner) return false;
            var sim = tank.Sim;
            if (sim.Sample(sim.rock, p.x, p.z) > 0.25f) return false;
            float depth = sim.WaterDepth(p.x, p.z);
            return swims ? depth > 0.4f : depth < 0.2f && sim.Sample(sim.honey, p.x, p.z) < 0.2f;
        }

        void Field(float dt)
        {
            int count = 0;
            foreach (var c in Combatant.All)
            {
                if (!(c is Creature creature) || creature.Covered) continue;
                if (count == walkers.Count) walkers.Add(new Walker());
                var w = walkers[count++];
                if (w.creature != creature) { w.creature = creature; w.blocked = 0f; w.body = creature.GetComponent<CharacterController>(); }
                w.oval = new Oval(Foot.Of(creature.Species), creature.transform.position, creature.transform.rotation, creature.transform.localScale.x);
                w.shove = Vector2.zero;
            }
            float share = 1f - Mathf.Exp(-Quickness * dt);
            for (int i = 0; i < count; i++)
                for (int j = i + 1; j < count; j++)
                {
                    Walker a = walkers[i], b = walkers[j];
                    float far = Mathf.Max(a.oval.half.x, a.oval.half.y) + Mathf.Max(b.oval.half.x, b.oval.half.y);
                    if ((a.oval.at - b.oval.at).sqrMagnitude > far * far) continue;
                    float depth = Oval.Depth(a.oval, b.oval, out var way);
                    if (depth <= 0.01f) continue;
                    float heavyA = Weight(a), heavyB = Weight(b);
                    if (heavyA + heavyB <= 0f) continue;
                    var move = Aside(way) * (depth * share);
                    a.shove += move * (heavyB / (heavyA + heavyB));
                    b.shove -= move * (heavyA / (heavyA + heavyB));
                }
            for (int i = 0; i < count; i++) Avoid(walkers[i], share, dt);
            for (int i = 0; i < count; i++)
            {
                var w = walkers[i];
                if (w.shove == Vector2.zero || w.creature.Ridden || !w.body.enabled) continue;
                var step = Vector2.ClampMagnitude(w.shove, FieldSpeed * dt);
                w.body.Move(new Vector3(step.x, w.body.isGrounded ? -0.03f : 0f, step.y));
            }
        }

        /// 담아 갈 수 있는 나무나 바위에는 충돌체가 없어서 여기서 막는다. 배경 나무와 바위는 원래 부딪힌다.
        void Avoid(Walker w, float share, float dt)
        {
            if (w.creature.Ridden) return;
            bool stuck = false;
            float own = Mathf.Max(w.oval.half.x, w.oval.half.y);
            foreach (var prop in ShrinkableProp.All)
            {
                var at = prop.transform.position;
                if ((new Vector2(at.x, at.z) - w.oval.at).sqrMagnitude > (own + 4f) * (own + 4f)) continue;
                foreach (var foot in Obstacle.Outside(prop.Data))
                {
                    float depth = Oval.Depth(w.oval, new Oval(foot, at, prop.transform.rotation, prop.transform.localScale.x), out var way);
                    if (depth <= 0.01f) continue;
                    w.shove += Aside(way) * (depth * share);
                    stuck = true;
                }
            }
            // 가려던 곳이 나무 속이면 포기하고 새 자리를 고른다.
            w.blocked = Mathf.Max(0f, w.blocked + (stuck ? dt : -dt * 0.5f));
            if (w.blocked < GiveUp) return;
            w.blocked = 0f;
            WanderPoint?.SetValue(w.creature, w.creature.transform.position);
        }

        /// 큰 달팽이일수록 덜 밀린다. 타고 있는 달팽이와 수호신은 거의 비키지 않는다.
        static float Weight(Walker w) => w.creature.Ridden || w.creature.IsGuardian ? 1000f : w.oval.half.x * w.oval.half.y;
    }
}
