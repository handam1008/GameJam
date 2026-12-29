using System.Collections.Generic;
using UnityEngine;

namespace TinyWorld
{
    public class Chaser : MonoBehaviour
    {
        const float Behind = 7f, Reach = 2.4f, TrailStep = 0.4f, Jump = 6f;

        [Tooltip("소환하면 쫓기는 달팽이")] public SpeciesData runner;
        [Tooltip("뒤에서 쫓아오는 달팽이")] public SpeciesData chaser;
        public string[] shouts;

        readonly List<Vector3> trail = new List<Vector3>();
        Creature prey;
        Transform body, model;
        Vector3 last;
        float shoutLeft, dustLeft;

        void Update()
        {
            var ally = GameManager.Instance.Ally;
            if (ally != null && ally.Species != runner) ally = null;
            if (ally != prey)
            {
                Leave();
                prey = ally;
                if (prey != null) Appear();
            }
            if (prey != null) Chase();
        }

        void Appear()
        {
            if (body == null)
            {
                body = new GameObject(chaser.name).transform;
                body.SetParent(transform, false);
                model = MeshMerge.Copy(chaser.model, body).transform;
            }
            last = prey.transform.position;
            var from = last - GameManager.Instance.player.transform.forward * Behind;
            float ground = WorldLayout.Height(from.x, from.z);
            from.y = Mathf.Abs(ground - last.y) < 3f ? ground : last.y;
            trail.Clear();
            trail.Add(last);
            body.position = from;
            body.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(last - from, Vector3.up));
            body.localScale = prey.transform.localScale;
            shoutLeft = 0.4f;
            Fx.Dust(from, 10);
        }

        void Leave()
        {
            if (body == null) return;
            Fx.Burst(body.position + Vector3.up, Palette.Cream, 12);
            Destroy(body.gameObject);
            body = null;
        }

        void Chase()
        {
            var at = prey.transform.position;
            if (Vector3.Distance(at, last) > Jump) { Appear(); return; }
            if (Vector3.Distance(at, last) > TrailStep) trail.Add(last = at);

            float gap = Gap(at);
            float speed = gap > Reach ? Mathf.Clamp((gap - Reach) * 1.6f, 2.5f, 18f) : 0f;
            Follow(speed * Time.deltaTime);

            var facing = Vector3.ProjectOnPlane((speed > 0f && trail.Count > 0 ? trail[0] : at) - body.position, Vector3.up);
            if (facing.sqrMagnitude > 0.01f) body.rotation = Quaternion.Slerp(body.rotation, Quaternion.LookRotation(facing), 10f * Time.deltaTime);
            Animate(speed);

            shoutLeft -= Time.deltaTime;
            if (shoutLeft > 0f) return;
            shoutLeft = Random.Range(3f, 5f);
            Fx.WorldText(body.position + Vector3.up * (chaser.height * body.localScale.y + 0.6f), shouts[Random.Range(0, shouts.Length)], Palette.Danger, 0.12f);
        }

        float Gap(Vector3 at)
        {
            float gap = 0f;
            var from = body.position;
            foreach (var point in trail)
            {
                gap += Vector3.Distance(from, point);
                from = point;
            }
            return gap + Vector3.Distance(from, at);
        }

        void Follow(float step)
        {
            while (step > 0f && trail.Count > 0)
            {
                float left = Vector3.Distance(body.position, trail[0]);
                body.position = Vector3.MoveTowards(body.position, trail[0], step);
                step -= left;
                if (step >= 0f) trail.RemoveAt(0);
            }
        }

        void Animate(float speed)
        {
            bool running = speed > 0f;
            float wave = Mathf.Sin(Time.time * 14f);
            model.localPosition = running ? Vector3.zero : Vector3.up * (Mathf.Abs(wave) * 0.25f);
            model.localScale = running ? new Vector3(1f - wave * 0.06f, 1f - wave * 0.06f, 1f + wave * 0.14f) : Vector3.one;
            dustLeft -= Time.deltaTime;
            if (!running || dustLeft > 0f) return;
            dustLeft = 0.25f;
            Fx.Dust(body.position, 2);
        }
    }
}
