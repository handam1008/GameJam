using System.Collections.Generic;
using TinyWorld;
using UnityEngine;

namespace BasePlus
{
    /// 야생 외도 팽이 뒤에는 반만 한 민달팽이가 조금 떨어져 쫓아온다. 플레이어가 잡은 외도 팽이는 쫓지 않는다.
    /// 원래 것은 거꾸로 꺼낸 달팽이만 쫓았으므로 끄고 이것이 대신한다.
    public class SlugTails
    {
        const float Size = 0.5f, Room = 1.6f, Behind = 6f, TrailStep = 0.4f, Jump = 6f, Lost = 30f, Hearing = 25f;

        class Tail
        {
            public Creature prey;
            public Transform body, model;
            public Vector3 last;
            public float shoutLeft, dustLeft;
            public readonly List<Vector3> trail = new List<Vector3>();
        }

        readonly Host host;
        readonly Chaser source;
        readonly List<Tail> tails = new List<Tail>();
        readonly float runnerHalf, slugHalf;

        public SlugTails(Host host)
        {
            this.host = host;
            source = Object.FindAnyObjectByType<Chaser>(FindObjectsInactive.Include);
            if (source == null) return;
            source.enabled = false;
            (runnerHalf, slugHalf) = (Foot.Of(source.runner).half.y, Foot.Of(source.chaser).half.y);
        }

        public void Late()
        {
            if (source == null) return;
            foreach (var body in Combatant.All)
                if (body is Creature c && c.Species == source.runner && Shown(c) && Find(c) == null) tails.Add(Begin(c));
            for (int i = tails.Count - 1; i >= 0; i--)
            {
                if (Shown(tails[i].prey)) { Chase(tails[i], Time.deltaTime); continue; }
                if (tails[i].body != null)
                {
                    Fx.Burst(tails[i].body.position + Vector3.up * 0.5f, Palette.Cream, 8);
                    Object.Destroy(tails[i].body.gameObject);
                }
                tails.RemoveAt(i);
            }
        }

        static bool Shown(Creature c) => c != null && c.isActiveAndEnabled && c.Team == Team.Wild && !c.Covered && !c.IsDown;

        Tail Find(Creature c)
        {
            foreach (var tail in tails)
                if (tail.prey == c) return tail;
            return null;
        }

        Tail Begin(Creature prey)
        {
            var body = new GameObject("Slug Tail").transform;
            var tail = new Tail { prey = prey, body = body, model = MeshMerge.Copy(source.chaser.model, body).transform };
            Appear(tail);
            return tail;
        }

        void Appear(Tail tail)
        {
            var at = tail.last = tail.prey.transform.position;
            var from = at - tail.prey.transform.forward * Behind;
            float ground = WorldLayout.Height(from.x, from.z);
            from.y = Mathf.Abs(ground - at.y) < 3f ? ground : at.y;
            tail.trail.Clear();
            tail.trail.Add(at);
            tail.body.position = from;
            tail.body.rotation = Quaternion.LookRotation(tail.prey.transform.forward);
            tail.shoutLeft = 0.4f;
            Fx.Dust(from, 6);
        }

        void Chase(Tail tail, float dt)
        {
            var at = tail.prey.transform.position;
            float moved = Vector3.Distance(at, tail.last), scale = tail.prey.transform.localScale.x;
            tail.body.localScale = Vector3.one * (scale * Size);
            if (moved > Jump) { Appear(tail); return; }
            if (moved > TrailStep) tail.trail.Add(tail.last = at);

            // 두 마리의 몸이 닿지 않고 사이가 벌어져 보일 거리
            float reach = (runnerHalf + slugHalf * Size) * scale + Room, gap = Gap(tail, at);
            if (gap > Lost) { Appear(tail); return; }
            float speed = gap > reach ? Mathf.Clamp((gap - reach) * 1.8f, 1f, 40f) : 0f;
            Follow(tail, Mathf.Min(speed * dt, Mathf.Max(0f, gap - reach)));
            bool backing = BackOff(tail, at, reach, dt);

            var facing = Vector3.ProjectOnPlane((speed > 0f && tail.trail.Count > 0 ? tail.trail[0] : at) - tail.body.position, Vector3.up);
            if (facing.sqrMagnitude > 0.01f) tail.body.rotation = Quaternion.Slerp(tail.body.rotation, Quaternion.LookRotation(facing), 10f * dt);
            Animate(tail, backing ? 1f : speed, dt);

            if ((tail.shoutLeft -= dt) > 0f) return;
            tail.shoutLeft = Random.Range(3f, 5f);
            if (source.shouts.Length == 0 || Vector3.Distance(tail.body.position, host.Game.player.transform.position) > Hearing) return;
            Fx.WorldText(tail.body.position + Vector3.up * (source.chaser.height * tail.body.localScale.y + 0.6f), source.shouts[Random.Range(0, source.shouts.Length)], Palette.Danger, 0.12f);
        }

        /// 외도 팽이가 돌아서서 다가오면 그만큼 뒤로 물러선다.
        static bool BackOff(Tail tail, Vector3 at, float reach, float dt)
        {
            var away = Vector3.ProjectOnPlane(tail.body.position - at, Vector3.up);
            float near = away.magnitude;
            if (near > reach * 0.85f || Mathf.Abs(tail.body.position.y - at.y) > 3f) return false;
            var way = near > 0.05f ? away / near : -tail.prey.transform.forward;
            var to = tail.body.position + way * Mathf.Min(8f * dt, reach - near);
            float ground = WorldLayout.Height(to.x, to.z);
            // 벽이나 물가, 낭떠러지로는 물러서지 않는다.
            if (Mathf.Abs(ground - tail.body.position.y) > 0.8f || Physics.CheckSphere(to + Vector3.up * 0.9f, 0.3f, WorldLayout.Solid, QueryTriggerInteraction.Ignore)) return false;
            to.y = Mathf.MoveTowards(tail.body.position.y, ground, 6f * dt);
            tail.body.position = to;
            tail.trail.Clear();
            tail.trail.Add(at);
            tail.last = at;
            return true;
        }

        static float Gap(Tail tail, Vector3 at)
        {
            float gap = 0f;
            var from = tail.body.position;
            foreach (var point in tail.trail)
            {
                gap += Vector3.Distance(from, point);
                from = point;
            }
            return gap + Vector3.Distance(from, at);
        }

        static void Follow(Tail tail, float step)
        {
            while (step > 0f && tail.trail.Count > 0)
            {
                float left = Vector3.Distance(tail.body.position, tail.trail[0]);
                tail.body.position = Vector3.MoveTowards(tail.body.position, tail.trail[0], step);
                step -= left;
                if (step >= 0f) tail.trail.RemoveAt(0);
            }
        }

        static void Animate(Tail tail, float speed, float dt)
        {
            bool running = speed > 0f;
            float wave = Mathf.Sin(Time.time * 14f);
            tail.model.localPosition = running ? Vector3.zero : Vector3.up * (Mathf.Abs(wave) * 0.25f);
            tail.model.localScale = running ? new Vector3(1f - wave * 0.06f, 1f - wave * 0.06f, 1f + wave * 0.14f) : Vector3.one;
            if (!running || (tail.dustLeft -= dt) > 0f) return;
            tail.dustLeft = 0.25f;
            Fx.Dust(tail.body.position, 1);
        }
    }
}
