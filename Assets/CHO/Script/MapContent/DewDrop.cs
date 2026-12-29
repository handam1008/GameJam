using System.Collections.Generic;
using UnityEngine;

namespace TinyWorld
{
    /// <summary>플레이어가 닿으면 터지고, 잠시 뒤 잎 위에 다시 맺히는 큰 이슬방울.</summary>
    public class DewDrop : MonoBehaviour
    {
        class Bead
        {
            public Transform view;
            public Vector3 speed;
            public float size, ground, left;
        }

        const float Gravity = 17f, SwellSeconds = 0.09f, GrowSeconds = 1.6f;
        static readonly Color Mist = new Color(0.72f, 0.95f, 1f);

        [Tooltip("터질 때 사라지는 물")] public Transform water;
        public SphereCollider body;
        [Tooltip("터질 때 흩어지는 작은 방울")] public MeshRenderer bead;
        [Tooltip("다시 맺히기까지 걸리는 시간(초)")] public float regrowSeconds = 20f;

        readonly List<Bead> beads = new List<Bead>();
        float swell = -1f, growth = 1f, readyAt;

        Vector3 Middle => transform.TransformPoint(body.center);
        float Radius => body.radius * transform.lossyScale.x;

        void Update()
        {
            Fly();
            if (swell >= 0f) Swell();
            else if (growth < 1f) Grow();
            else if (Touches(0.25f)) swell = 0f;
        }

        // 플레이어의 발부터 머리까지 잇는 선과의 거리로 닿았는지 본다
        bool Touches(float margin)
        {
            var game = GameManager.Instance;
            if (!game.CanControl) return false;
            Vector3 feet = game.player.transform.position, middle = Middle;
            feet.y = Mathf.Clamp(middle.y, feet.y + 0.4f, game.player.Center.y * 2f - feet.y - 0.4f);
            float reach = Radius + game.player.Radius + margin;
            return (middle - feet).sqrMagnitude < reach * reach;
        }

        void Swell()
        {
            swell += Time.deltaTime / SwellSeconds;
            float t = Mathf.Clamp01(swell);
            water.localScale = new Vector3(1f + 0.13f * t, 1f - 0.12f * t, 1f + 0.13f * t);
            if (t >= 1f) Pop();
        }

        void Pop()
        {
            swell = -1f;
            growth = 0f;
            GameManager.Instance.Achievements.Add(Feats.Dew);
            readyAt = Time.time + regrowSeconds;
            water.gameObject.SetActive(false);
            body.enabled = false;

            Vector3 middle = Middle;
            float r = Radius;
            Fx.Flash(middle, Mist, r * 2.6f, 0.16f);
            Fx.Burst(middle, Mist, 14 + Mathf.RoundToInt(r * 6f), 4f + r * 2f);
            Fx.Ring(transform.position, Mist, r * 1.9f, 0.55f);
            Sfx.Play(Sound.Water, 0.55f + r * 0.1f, 0.06f, 1.75f - r * 0.2f);
            Sfx.Play(Sound.Orb, 0.5f, 0.1f, 1.5f - r * 0.15f);
            if (r > 3f) Feel.Shake(0.2f);
            Scatter(middle, r);
        }

        void Scatter(Vector3 middle, float r)
        {
            int count = 10 + Mathf.RoundToInt(r * 4f);
            for (int i = 0; i < count; i++)
            {
                Vector3 way = Random.onUnitSphere;
                way.y = Mathf.Abs(way.y) * 0.9f + 0.15f;
                Vector3 from = middle + way * r * 0.6f, to = from + way * r;
                var view = Instantiate(bead, from, Random.rotation).transform;
                view.gameObject.SetActive(true);
                beads.Add(new Bead
                {
                    view = view, speed = way * Random.Range(2.5f, 4.5f + r * 1.2f), size = Random.Range(0.05f, 0.13f) * Mathf.Sqrt(r),
                    ground = WorldLayout.Height(to.x, to.z), left = Random.Range(1.1f, 1.9f)
                });
            }
        }

        void Fly()
        {
            for (int i = beads.Count - 1; i >= 0; i--)
            {
                var b = beads[i];
                float dt = Time.deltaTime;
                b.left -= dt;
                b.speed.y -= Gravity * dt;
                b.view.position += b.speed * dt;
                if (b.view.position.y < b.ground + b.size && b.speed.y < 0f)
                {
                    b.speed = new Vector3(b.speed.x * 0.55f, b.speed.y * -0.42f, b.speed.z * 0.55f);
                    b.view.position = new Vector3(b.view.position.x, b.ground + b.size, b.view.position.z);
                }
                float stretch = Mathf.Clamp(Mathf.Abs(b.speed.y) * 0.03f, 0f, 0.35f);
                b.view.localScale = new Vector3(1f - stretch * 0.5f, 1f + stretch, 1f - stretch * 0.5f) * b.size * Mathf.Clamp01(b.left * 3f);
                b.view.rotation = Quaternion.identity;
                if (b.left > 0f) continue;
                Destroy(b.view.gameObject);
                beads.RemoveAt(i);
            }
        }

        void Grow()
        {
            if (growth == 0f)
            {
                if (Time.time < readyAt || Touches(1.5f)) return;
                water.gameObject.SetActive(true);
            }
            growth = Mathf.Min(1f, growth + Time.deltaTime / GrowSeconds);
            water.localScale = Vector3.one * Mathf.Max(0.01f, Ease.OutBack(growth));
            if (growth >= 1f) body.enabled = true;
        }

        void OnDisable()
        {
            foreach (var b in beads) if (b.view != null) Destroy(b.view.gameObject);
            beads.Clear();
        }
    }
}
