using System;
using System.Collections.Generic;
using System.Reflection;
using SnailPlus;
using TinyWorld;
using UnityEngine;

namespace BasePlus
{
    /// 야생 달팽이의 성격. 대부분은 맞기 전까지 덤비지 않고, 레어 이상의 불·바람 달팽이만 먼저 덤빈다. 보석 달팽이는 늘 달아나고, 터보 달팽이는 지구를 한 바퀴 돌아온다.
    /// 원래 게임은 가까이 온 플레이어에게 무조건 덤비므로, 덤비면 안 되는 동안은 원래 판단을 쉬게 하고 여기서 대신 움직인다.
    public class Tempers
    {
        public const string Jam = "Snail_Jam", Turbo = "Snail_Turbo";

        // 원래 게임이 플레이어를 알아채는 거리(8)보다 넉넉히 넓어야 한다.
        const float Sense = 11f;
        const float ScareRange = 9f, CalmRange = 15f, FleeSpeed = 8.5f, FleeSeconds = 4f, FleeReach = 26f, Stride = 3.5f, StuckSeconds = 0.35f;
        const float WildLapSeconds = 8f, RideLapSeconds = 8f, StartDelay = 0.55f, EdgeGap = 4f;

        static readonly BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
        static readonly FieldInfo Dashing = typeof(Creature).GetField("dashing", Hidden), Target = typeof(Creature).GetField("target", Hidden),
            Home = typeof(Creature).GetField("home", Hidden), Model = typeof(Creature).GetField("model", Hidden), Punch = typeof(Creature).GetField("punch", Hidden);
        static readonly Action<Creature, float> Wander = Open<Action<Creature, float>>(typeof(Creature), "Wander");
        static readonly Action<Creature, Vector3, float> Walk = Open<Action<Creature, Vector3, float>>(typeof(Creature), "Walk");
        static readonly Action<Creature> Spin = Open<Action<Creature>>(typeof(Creature), "Spin");
        static readonly Action<Combatant, Vector3> Move = Open<Action<Combatant, Vector3>>(typeof(Combatant), "Move");
        static readonly float[] Turns = { 0f, 30f, -30f, 60f, -60f, 95f, -95f, 135f, -135f, 180f };

        static T Open<T>(Type owner, string name) where T : Delegate => (T)Delegate.CreateDelegate(typeof(T), owner.GetMethod(name, Hidden));

        class Mind
        {
            public Vector3 home;
            public bool fleeing;
            public float until, stuck, turn;
            public Lap lap;
        }

        /// 한 방향으로 세상 끝까지 달려 나가 반대쪽 끝에서 돌아오는 길
        class Lap
        {
            readonly Vector3 start, way;
            readonly float ahead, length, seconds;
            float time, height;

            public Quaternion Turn { get; }
            public bool Over => time >= 1f;
            /// 막 출발했거나 거의 돌아와서 눈에 보일 만한 거리인지
            public float Along { get; private set; }

            public Lap(Vector3 start, Vector3 way, float seconds)
            {
                way.y = 0f;
                way = way.sqrMagnitude > 0.01f ? way.normalized : Vector3.forward;
                (this.start, this.way, this.seconds, height) = (start, way, seconds, start.y);
                Turn = Quaternion.LookRotation(way);
                ahead = ToEdge(start, way);
                length = ahead + ToEdge(start, -way);
            }

            static float ToEdge(Vector3 from, Vector3 way)
            {
                Vector2 low = WorldLayout.Origin + Vector2.one * EdgeGap, high = WorldLayout.Origin + WorldLayout.Size - Vector2.one * EdgeGap;
                float x = Mathf.Abs(way.x) < 0.0001f ? float.MaxValue : ((way.x > 0f ? high.x : low.x) - from.x) / way.x;
                float z = Mathf.Abs(way.z) < 0.0001f ? float.MaxValue : ((way.z > 0f ? high.y : low.y) - from.z) / way.z;
                return Mathf.Max(0f, Mathf.Min(x, z));
            }

            public Vector3 Next(float dt)
            {
                time += dt / seconds;
                if (Over) return start;
                float gone = length * Mathf.Lerp(time, Mathf.SmoothStep(0f, 1f, time), 0.6f);
                bool returning = gone > ahead;
                Along = returning ? gone - length : gone;
                var at = start + way * Along;
                // 땅에 정해진 높이만 따라간다. 나무나 집은 너무 빨라서 뚫고 지나간다.
                float floor = Mathf.Max(WorldLayout.Height(at.x, at.z), WorldLayout.WaterLevel - 0.1f);
                floor = Mathf.Lerp(floor, start.y, Mathf.InverseLerp(6f, 0f, Mathf.Abs(Along)));
                height = Mathf.Max(floor, Mathf.Lerp(height, floor, 1f - Mathf.Exp(-9f * dt)));
                at.y = height + 0.05f;
                return at;
            }
        }

        readonly Host host;
        readonly Dictionary<Creature, Mind> minds = new Dictionary<Creature, Mind>();
        readonly List<Creature> held = new List<Creature>(), gone = new List<Creature>();
        Creature mount;
        Lap ride;
        float delay;

        GameManager Game => host.Game;

        /// 탄 터보 달팽이가 지구를 도는 중. 스쳐 지나는 용암이나 물에는 다치지 않는다.
        public bool Lapping => ride != null;

        public Tempers(Host host) => this.host = host;

        public void Dispose()
        {
            if (ride != null && Game != null && Game.player != null) Game.player.enabled = true;
        }

        /// 먼저 덤비는 달팽이: 지역을 지키는 수호신과, 레어 이상의 불·바람 달팽이
        public static bool Fierce(Creature c)
        {
            if (Runs(c)) return false;
            if (c.IsGuardian) return true;
            var type = SnailTypes.Of(c.Species);
            return (type == SnailType.Fire || type == SnailType.Wind) && Plus.Config.RarityOf(c.Species) >= Rarity.Rare;
        }

        /// 이름을 읽을 때마다 새 글자가 만들어지므로 한 번만 읽어 둔다.
        static readonly Dictionary<SpeciesData, string> names = new Dictionary<SpeciesData, string>();
        public static string Name(Creature c) => names.TryGetValue(c.Species, out var name) ? name : names[c.Species] = c.Species.name;

        /// 싸우지 않고 달아나기만 하는 달팽이
        public static bool Runs(Creature c) => Name(c) == Jam || Name(c) == Turbo;

        // ---------- 원래 판정 앞뒤 ----------
        public void Before()
        {
            held.Clear();
            if (Time.deltaTime <= 0f) return;
            foreach (var body in Combatant.All)
            {
                if (!(body is Creature c) || c.Team != Team.Wild || c.Covered || c.IsDown || !Tamed(c)) continue;
                Dashing.SetValue(c, true);
                held.Add(c);
            }
        }

        /// 원래 판단 대신 여기서 움직일 달팽이인지 정한다.
        bool Tamed(Creature c)
        {
            if (Fierce(c)) return false;
            bool provoked = (Combatant)Target.GetValue(c) != null;
            if (Name(c) == Turbo) return Running(c) || provoked && Bolt(c) || Close(c, Sense);
            if (Name(c) == Jam) return Scared(c, provoked) || Close(c, Sense);
            return !provoked && !c.InFight && Close(c, Sense);
        }

        static bool Close(Creature c, float range) => Threat(c, range) != null;
        static Combatant Threat(Creature c, float range) => Combatant.Nearest(c.transform.position, range, other => other.Team == Team.Player);

        public void After()
        {
            float dt = Time.deltaTime;
            foreach (var c in held)
            {
                if (c == null) continue;
                Dashing.SetValue(c, false);
                if (!c.isActiveAndEnabled || c.Covered || c.IsDown) continue;
                minds.TryGetValue(c, out var mind);
                // 달아나는 중이면 맞아도 덤비지 않는다. 그 밖에는 방금 맞은 것을 남겨 두어 다음 프레임에 덤비거나 달아나게 한다.
                if (mind != null && (mind.lap != null || mind.fleeing)) Target.SetValue(c, null);
                if (mind?.lap != null) { Dash(c, mind, dt); continue; }
                Breathe(c);
                if (c.Stunned) Move(c, Vector3.zero);
                else if (mind != null && mind.fleeing) Flee(c, mind, dt);
                else Wander(c, c.Species.moveSpeed * 0.4f);
                Spin(c);
            }
            held.Clear();
            Forget();
            Ride(dt);
        }

        static void Breathe(Creature c)
        {
            float breathe = Mathf.Sin(Time.time * 2.6f + ((Vector3)Home.GetValue(c)).x) * 0.025f, punch = (float)Punch.GetValue(c);
            ((Transform)Model.GetValue(c)).localScale = new Vector3(1f + punch * 0.22f - breathe, 1f - punch * 0.16f + breathe, 1f + punch * 0.22f - breathe);
        }

        /// 사라졌거나, 풀로 돌아갔다가 다른 자리에 새로 나온 달팽이의 기억은 지운다.
        void Forget()
        {
            if (minds.Count == 0) return;
            foreach (var pair in minds)
                if (pair.Key == null || !pair.Key.isActiveAndEnabled || pair.Key.Covered || pair.Key.Team != Team.Wild || (Vector3)Home.GetValue(pair.Key) != pair.Value.home) gone.Add(pair.Key);
            foreach (var c in gone) minds.Remove(c);
            gone.Clear();
        }

        Mind MindOf(Creature c)
        {
            var home = (Vector3)Home.GetValue(c);
            if (!minds.TryGetValue(c, out var mind) || mind.home != home) minds[c] = mind = new Mind { home = home };
            return mind;
        }

        static void Alarm(Creature c) => Fx.WorldText(c.transform.position + Vector3.up * (c.Species.height * c.transform.localScale.y + 0.9f), "!", Palette.Danger, 0.22f);

        // ---------- 달아나기 ----------
        bool Scared(Creature c, bool provoked)
        {
            minds.TryGetValue(c, out var mind);
            bool fleeing = mind != null && mind.fleeing;
            if (provoked || Close(c, fleeing ? CalmRange : ScareRange))
            {
                mind = MindOf(c);
                if (!mind.fleeing) { Alarm(c); Sfx.Play(Sound.Dodge, 0.4f); }
                mind.fleeing = true;
                mind.until = Mathf.Max(mind.until, Time.time + (provoked ? FleeSeconds : 0.8f));
            }
            else if (fleeing && Time.time > mind.until) mind.fleeing = false;
            return mind != null && mind.fleeing;
        }

        void Flee(Creature c, Mind mind, float dt)
        {
            var at = c.transform.position;
            var threat = Threat(c, 40f);
            var away = threat != null ? at - threat.transform.position : c.transform.forward;
            away.y = 0f;
            away = away.sqrMagnitude > 0.01f ? away.normalized : c.transform.forward;
            var back = mind.home - at;
            back.y = 0f;
            float far = back.magnitude;
            // 자기 동네를 너무 벗어나면 옆으로 돌아 제자리 쪽으로 휜다.
            if (far > FleeReach * 0.6f) away = (away + back / far * Mathf.InverseLerp(FleeReach * 0.6f, FleeReach, far) * 1.6f).normalized;
            if (c.GetComponent<CharacterController>().velocity.magnitude < FleeSpeed * 0.3f) mind.stuck += dt;
            else mind.stuck = Mathf.Max(0f, mind.stuck - dt);
            if (mind.stuck > StuckSeconds) { mind.stuck = -0.4f; mind.turn = (UnityEngine.Random.value < 0.5f ? -1f : 1f) * UnityEngine.Random.Range(60f, 120f); }
            mind.turn = Mathf.MoveTowards(mind.turn, 0f, 120f * dt);

            var way = away;
            foreach (float turn in Turns)
            {
                way = Quaternion.Euler(0f, turn + mind.turn, 0f) * away;
                if (Safe(at, at + way * Stride) && Safe(at, at + way * (Stride * 0.5f))) break;
            }
            Walk(c, at + way * Stride, Mathf.Max(FleeSpeed, c.Species.moveSpeed * 1.8f));
        }

        static bool Safe(Vector3 from, Vector3 to) =>
            WorldLayout.CanStand(to.x, to.z) && WorldLayout.SurfaceAt(to.x, to.z) != Surface.Lava && Mathf.Abs(WorldLayout.Height(to.x, to.z) - from.y) < 3f;

        // ---------- 지구 한 바퀴 ----------
        bool Running(Creature c) => minds.TryGetValue(c, out var mind) && mind.lap != null;

        bool Bolt(Creature c)
        {
            var from = (Combatant)Target.GetValue(c);
            var mind = MindOf(c);
            mind.lap = new Lap(c.transform.position, c.transform.position - from.transform.position, WildLapSeconds);
            // 동료 달팽이가 지구 끝까지 쫓아가지 않게 한다.
            Game.player.ForgetTarget(c);
            Alarm(c);
            TakeOff(c.transform.position);
            return true;
        }

        static void TakeOff(Vector3 at)
        {
            Fx.Dust(at, 14);
            Fx.Ring(at, Palette.Wind, 4f, 0.45f);
            Sfx.Play(Sound.Dodge, 1f, 0f, 0.7f);
        }

        static void Skid(Vector3 at)
        {
            Fx.Dust(at, 16);
            Fx.Ring(at, Palette.Cream, 3.5f, 0.45f);
            Sfx.Play(Sound.Step, 1f);
        }

        void Dash(Creature c, Mind mind, float dt)
        {
            var lap = mind.lap;
            var before = c.transform.position;
            var at = lap.Next(dt);
            c.Teleport(at);
            c.transform.rotation = lap.Turn;
            float shake = Mathf.Sin(Time.time * 60f) * 0.05f;
            ((Transform)Model.GetValue(c)).localScale = new Vector3(0.88f, 0.86f + shake, 1.35f - shake);
            if (Mathf.Abs(lap.Along) < 90f) Streak(before, at, c.Radius);
            if (!lap.Over) return;
            mind.lap = null;
            Skid(at);
        }

        static void Streak(Vector3 from, Vector3 to, float wide)
        {
            if ((to - from).sqrMagnitude > 400f) return;
            for (float k = 0f; k < 1f; k += 0.34f)
                Fx.Trail(Vector3.Lerp(from, to, k) + UnityEngine.Random.insideUnitSphere * wide + Vector3.up * 0.6f, UnityEngine.Random.value < 0.5f ? Palette.Wind : Palette.Cream, 0.6f);
            if (UnityEngine.Random.value < 0.4f) Fx.Dust(to, 2);
        }

        /// 터보 달팽이에 올라타면 플레이어를 태운 채로 한 바퀴를 돌고 탄 자리로 돌아온다.
        void Ride(float dt)
        {
            var player = Game.player;
            if (player.Mount != mount)
            {
                mount = player.Mount;
                delay = mount != null && Name(mount) == Turbo && HouseDoor.Inside == null ? StartDelay : 0f;
                if (mount == null && ride != null) Arrive();
            }
            if (ride == null)
            {
                if (delay <= 0f || !Game.CanControl || player.Climbing) return;
                if (UnityEngine.Random.value < 25f * dt) Fx.Dust(player.transform.position, 2);
                if ((delay -= dt) > 0f) return;
                ride = new Lap(player.transform.position, player.transform.forward, RideLapSeconds);
                // 달리는 동안에는 조작을 받지 않고, 스쳐 지나는 야생 달팽이도 알아채지 못한다.
                player.enabled = false;
                GameUI.Instance.Toast("터보 달팽이가 지구 한 바퀴를 달립니다!");
                TakeOff(player.transform.position);
            }
            if (dt <= 0f) return;
            var before = player.transform.position;
            var at = ride.Next(dt);
            player.Teleport(at);
            player.transform.rotation = ride.Turn;
            mount.transform.SetPositionAndRotation(at, ride.Turn);
            Game.view.Yaw = Mathf.LerpAngle(Game.view.Yaw, ride.Turn.eulerAngles.y, 1f - Mathf.Exp(-6f * dt));
            Feel.Kick(14f);
            Streak(before, at, 1.4f);
            if (ride.Over) Arrive();
        }

        void Arrive()
        {
            ride = null;
            var player = Game.player;
            player.enabled = true;
            Skid(player.transform.position);
            Feel.Shake(0.3f);
        }
    }
}
