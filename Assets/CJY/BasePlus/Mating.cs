using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using SnailPlus;
using TinyWorld;
using UnityEngine;

namespace BasePlus
{
    /// 비바리움에서 교배하면 두 마리가 만나 얼굴을 비비고, 하트가 피어오른 뒤 그 사이에 알이 나온다.
    /// 교배 규칙과 알은 기존 게임이 정하고, 여기서는 알이 보이기 전까지의 모습만 맡는다.
    [DefaultExecutionOrder(-49)]
    public class Mating : MonoBehaviour
    {
        const float WalkSpeed = 1.9f, WalkLimit = 3.5f, LoveSeconds = 1.9f, HeartGap = 0.17f, HeartSeconds = 1.25f, PopSeconds = 0.45f, PartSeconds = 0.8f;
        const float EggGap = 0.45f;

        enum Step { Meet, Love, Pop }

        class Pair
        {
            public CreatureInstance a, b;
            public Egg egg;
            public Transform view;
            public Step step;
            public Vector3 middle, way;
            public float time, nextHeart;
        }

        class Heart
        {
            public SpriteRenderer view;
            public Vector3 from;
            public float time, sway, size;
        }

        static readonly BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
        static readonly Color Pink = new Color(1f, 0.36f, 0.5f);

        static readonly List<Pair> pairs = new List<Pair>();
        readonly HashSet<Egg> known = new HashSet<Egg>();
        System.Predicate<Egg> stale;
        readonly Dictionary<CreatureInstance, float> rests = new Dictionary<CreatureInstance, float>();
        readonly List<Heart> hearts = new List<Heart>();
        IDictionary eggs, residents;
        FieldInfo goal;
        bool started;

        static GameManager Game => GameManager.Instance;

        /// 짝짓는 동안에는 겹침을 떼어 놓지 않는다.
        public static bool Holds(CreatureInstance c)
        {
            foreach (var pair in pairs)
                if (pair.a == c || pair.b == c) return true;
            return false;
        }

        public static bool Busy => pairs.Count > 0;

        void OnDestroy() => pairs.Clear();

        void LateUpdate()
        {
            if (Game == null || Game.tank == null || Game.tank.Sim == null) return;
            Watch();
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            for (int i = pairs.Count - 1; i >= 0; i--)
                if (!Play(pairs[i], dt)) pairs.RemoveAt(i);
            Float(dt);
        }

        /// 새 알이 생긴 순간 함께 쉬기 시작한 두 마리가 부모다.
        void Watch()
        {
            var home = Game.Vivarium;
            foreach (var egg in home.Eggs)
            {
                if (!known.Add(egg) || !started || !Game.tank.Opened) continue;
                var parents = home.Residents.Where(c => c != home.Out && c.rest > (rests.TryGetValue(c, out float before) ? before : 0f) + 0.5f).Take(2).ToArray();
                if (parents.Length == 2) Begin(parents[0], parents[1], egg);
            }
            known.RemoveWhere(stale ??= e => !Game.Vivarium.Eggs.Contains(e));
            foreach (var c in home.Residents) rests[c] = c.rest;
            started = true;
        }

        void Begin(CreatureInstance a, CreatureInstance b, Egg egg)
        {
            var tank = Game.tank;
            eggs = typeof(VivariumTank).GetField("eggs", Hidden)?.GetValue(tank) as IDictionary;
            residents = typeof(VivariumTank).GetField("residents", Hidden)?.GetValue(tank) as IDictionary;
            Transform one = tank.ViewOf(a), two = tank.ViewOf(b), view = eggs?[egg] as Transform;
            if (one == null || two == null || view == null) return;
            var way = two.localPosition - one.localPosition;
            way.y = 0f;
            pairs.Add(new Pair { a = a, b = b, egg = egg, view = view, way = way.sqrMagnitude > 0.01f ? way.normalized : Vector3.right, middle = (one.localPosition + two.localPosition) * 0.5f });
        }

        bool Play(Pair pair, float dt)
        {
            var tank = Game.tank;
            if (pair.view == null) return false;
            Transform one = tank.ViewOf(pair.a), two = tank.ViewOf(pair.b);
            // 화면을 닫거나 한 마리를 꺼내면 연출을 그만두고 알만 남긴다. 알의 크기는 기존 게임이 매 프레임 다시 정한다.
            if (!tank.Opened || one == null || two == null) return false;
            pair.time += dt;
            if (pair.step == Step.Meet) Meet(pair, one, two, dt);
            else if (pair.step == Step.Love) Love(pair, one, two, dt);
            else return Pop(pair, one, two, dt);
            pair.view.localScale = Vector3.zero;
            return true;
        }

        /// 앞뒤 길이만큼 떨어져 얼굴이 맞닿는 거리
        static float Nose(CreatureInstance c, Transform root)
        {
            var foot = Foot.Of(c.species);
            return (foot.centre.y + foot.half.y) * root.localScale.x * 0.9f;
        }

        void Meet(Pair pair, Transform one, Transform two, float dt)
        {
            float a = Nose(pair.a, one), b = Nose(pair.b, two);
            bool there = Walk(pair.a, one, pair.middle - pair.way * a, pair.way, dt) & Walk(pair.b, two, pair.middle + pair.way * b, -pair.way, dt);
            if (!there && pair.time < WalkLimit) return;
            // 물가나 벽에 막혀 덜 다가갔으면 서로의 한가운데에서 마주 본다.
            pair.middle = Vector3.Lerp(one.localPosition, two.localPosition, a / (a + b));
            Next(pair, Step.Love);
        }

        bool Walk(CreatureInstance c, Transform root, Vector3 to, Vector3 face, float dt)
        {
            var from = root.localPosition;
            to.y = from.y;
            var left = to - from;
            var next = Vector3.MoveTowards(from, to, WalkSpeed * dt);
            var tank = Game.tank;
            bool swims = c.species.swims, free = Spacing.Suits(tank, swims, next) || !Spacing.Suits(tank, swims, from);
            if (free) root.localPosition = next;
            Stay(c, root);
            var ahead = left.magnitude > 0.35f && free ? left : face;
            root.localRotation = Quaternion.Slerp(root.localRotation, Quaternion.LookRotation(ahead), 1f - Mathf.Exp(-9f * dt));
            return left.magnitude < 0.05f && Vector3.Angle(root.localRotation * Vector3.forward, face) < 12f;
        }

        /// 기존 게임이 그사이 다른 곳으로 데려가지 않게 한다.
        void Stay(CreatureInstance c, Transform root) => Aim(c, root.localPosition);

        void Aim(CreatureInstance c, Vector3 to)
        {
            var resident = residents?[c];
            if (resident == null) return;
            if (goal == null) goal = resident.GetType().GetField("goal", Hidden);
            goal?.SetValue(resident, to);
        }

        void Love(Pair pair, Transform one, Transform two, float dt)
        {
            Stay(pair.a, one);
            Stay(pair.b, two);
            float beat = Mathf.Sin(pair.time * 9f);
            Nuzzle(one, pair.way, beat, dt);
            Nuzzle(two, -pair.way, -beat, dt);
            if ((pair.nextHeart -= dt) <= 0f && pair.time < LoveSeconds - 0.25f)
            {
                pair.nextHeart = HeartGap;
                float high = Mathf.Max(pair.a.species.height * one.localScale.x, pair.b.species.height * two.localScale.x);
                float ground = Mathf.Max(one.localPosition.y, two.localPosition.y);
                Bloom(Game.tank.transform.TransformPoint(new Vector3(pair.middle.x, ground + high * 0.75f, pair.middle.z)));
            }
            if (pair.time >= LoveSeconds) Next(pair, Step.Pop);
        }

        /// 서로 얼굴을 비비듯 번갈아 고개를 기울이고 살짝 들이민다.
        static void Nuzzle(Transform root, Vector3 face, float beat, float dt)
        {
            root.localRotation = Quaternion.Slerp(root.localRotation, Quaternion.LookRotation(face) * Quaternion.Euler(-4f - 5f * Mathf.Abs(beat), beat * 7f, beat * 6f), 1f - Mathf.Exp(-14f * dt));
        }

        bool Pop(Pair pair, Transform one, Transform two, float dt)
        {
            if (pair.time <= dt * 1.5f)
            {
                var at = pair.middle;
                pair.view.localPosition = new Vector3(at.x, Mathf.Max(Game.tank.Sim.Ground(at.x, at.z), Game.tank.Sim.Surface(at.x, at.z) - 0.25f), at.z);
                Fx.Burst(pair.view.position + Vector3.up * 0.4f, Color.Lerp(Pink, Palette.Cream, 0.5f), 18, 3f);
                Sfx.Play(Sound.Birth, 0.7f, 0f, 1.2f);
            }
            // 알이 두 마리 사이에 놓이게 조금씩 물러난다.
            float a = Nose(pair.a, one) + EggGap, b = Nose(pair.b, two) + EggGap;
            Walk(pair.a, one, pair.middle - pair.way * a, pair.way, dt * 0.6f);
            Walk(pair.b, two, pair.middle + pair.way * b, -pair.way, dt * 0.6f);
            pair.view.localScale *= Mathf.Max(0f, Ease.OutBack(Mathf.Clamp01(pair.time / PopSeconds)));
            return pair.time < PartSeconds;
        }

        static void Next(Pair pair, Step step)
        {
            pair.step = step;
            pair.time = 0f;
        }

        // ---------- 하트 ----------
        void Bloom(Vector3 at)
        {
            var heart = hearts.Find(h => !h.view.gameObject.activeSelf);
            if (heart == null)
            {
                var go = new GameObject("Heart");
                go.transform.SetParent(transform, false);
                heart = new Heart { view = go.AddComponent<SpriteRenderer>() };
                heart.view.sprite = Plus.Config.heart;
                heart.view.sortingOrder = 10;
                hearts.Add(heart);
            }
            var side = Random.insideUnitSphere * 0.45f;
            heart.from = at + new Vector3(side.x, side.y * 0.3f, side.z);
            heart.time = 0f;
            heart.sway = Random.value * 6f;
            heart.size = Random.Range(0.34f, 0.56f);
            heart.view.gameObject.SetActive(true);
            Sfx.Play(Sound.Orb, 0.25f, 0.1f, 1.3f);
        }

        void Float(float dt)
        {
            var camera = Camera.main;
            foreach (var heart in hearts)
            {
                if (!heart.view.gameObject.activeSelf) continue;
                heart.time += dt;
                float t = heart.time / HeartSeconds;
                if (t >= 1f || camera == null) { heart.view.gameObject.SetActive(false); continue; }
                var view = heart.view.transform;
                view.position = heart.from + Vector3.up * (1.5f * Ease.OutCubic(t)) + camera.transform.right * (Mathf.Sin(heart.sway + t * 7f) * 0.12f);
                view.rotation = camera.transform.rotation;
                float wide = Mathf.Max(0.01f, heart.view.sprite.bounds.size.x);
                view.localScale = Vector3.one * (heart.size / wide * Ease.OutBack(Mathf.Clamp01(t * 4f)));
                heart.view.color = Pink.Alpha(1f - Mathf.SmoothStep(0f, 1f, (t - 0.65f) / 0.35f));
            }
        }
    }
}
