using System.Collections.Generic;
using UnityEngine;

namespace TinyWorld
{
    /// <summary>도토리 받기. 큰 나무에서 떨어지는 도토리를 땅에 닿기 전에 몸으로 받는다. 밤송이는 피한다.</summary>
    public class AcornCatch : MiniGame
    {
        const float Seconds = 40f, Catch = 1.35f, Stray = 9f;

        class Drop
        {
            public GameObject body, mark;
            public int kind;
            public Vector3 ground;
            public float height, speed;
        }

        [Tooltip("도토리가 떨어지는 마당 가운데")] public Transform yard;
        public float yardRadius = 6.5f, from = 15f;
        [Tooltip("도토리, 금빛 도토리, 밤송이")] public GameObject[] kinds;
        [Tooltip("떨어질 자리에 생기는 그림자 고리")] public GameObject mark;

        static readonly int[] points = { 1, 5, -3 };

        readonly List<Drop> drops = new List<Drop>();
        float left, wait;
        int score;

        protected override void Begin()
        {
            left = Seconds;
            wait = 0f;
            score = 0;
        }

        protected override void Clear()
        {
            foreach (var d in drops) Remove(d);
            drops.Clear();
        }

        static void Remove(Drop d)
        {
            Destroy(d.body);
            Destroy(d.mark);
        }

        void Update()
        {
            if (!Playing || !Game.CanControl) return;
            left -= Time.deltaTime;
            Vector3 away = Game.player.transform.position - yard.position;
            away.y = 0f;
            if (left <= 0f || away.magnitude > yardRadius + Stray)
            {
                Finish(Mathf.Max(0, score));
                return;
            }
            PlayBoard.Show(score.ToString(), "", left / Seconds);
            float hard = 1f - left / Seconds;
            wait -= Time.deltaTime;
            if (wait <= 0f)
            {
                wait = Mathf.Lerp(0.85f, 0.36f, hard);
                Spawn(hard);
            }
            for (int i = drops.Count - 1; i >= 0; i--)
                if (Fall(drops[i]))
                {
                    Remove(drops[i]);
                    drops.RemoveAt(i);
                }
        }

        void Spawn(float hard)
        {
            var o = Random.insideUnitCircle * yardRadius;
            var at = WorldLayout.OnGround(new Vector2(yard.position.x + o.x, yard.position.z + o.y));
            float dice = Random.value;
            int kind = dice < 0.09f ? 1 : dice < 0.09f + Mathf.Lerp(0.14f, 0.3f, hard) ? 2 : 0;
            drops.Add(new Drop
            {
                kind = kind, ground = at, height = from, speed = Mathf.Lerp(6f, 10f, hard) * (kind == 1 ? 1.25f : 1f),
                body = Instantiate(kinds[kind], at + Vector3.up * from, Random.rotation, transform),
                mark = Instantiate(mark, at + Vector3.up * 0.12f, Quaternion.identity, transform)
            });
            Sfx.Play(Sound.Hover, 0.25f, 0.1f, 1.4f);
        }

        /// <summary>받았거나 땅에 닿으면 true</summary>
        bool Fall(Drop d)
        {
            d.height -= d.speed * Time.deltaTime;
            d.body.transform.position = d.ground + Vector3.up * d.height;
            d.body.transform.Rotate(140f * Time.deltaTime, 90f * Time.deltaTime, 0f);
            float near = 1f - d.height / from;
            d.mark.transform.localScale = Vector3.one * Mathf.Lerp(1.7f, 0.7f, near);
            var me = Game.player.transform.position;
            float x = me.x - d.ground.x, z = me.z - d.ground.z, up = d.body.transform.position.y - me.y;
            if (up < 2f && up > -0.4f && x * x + z * z < Catch * Catch)
            {
                Take(d);
                return true;
            }
            if (d.height > 0.15f) return false;
            Fx.Dust(d.ground, 3);
            return true;
        }

        void Take(Drop d)
        {
            score += points[d.kind];
            var at = Game.player.Center + Vector3.up;
            if (d.kind == 2)
            {
                Fx.Burst(at, Palette.Danger, 14, 5f);
                Fx.WorldText(at, points[2].ToString(), Palette.Danger, 0.16f);
                Sfx.Play(Sound.Hurt, 0.6f);
                Feel.Shake(0.3f);
                return;
            }
            Fx.Burst(at, d.kind == 1 ? Palette.Gold : Palette.Earth, d.kind == 1 ? 24 : 10, 5f);
            Fx.WorldText(at, "+" + points[d.kind], d.kind == 1 ? Palette.Gold : Palette.Cream, d.kind == 1 ? 0.2f : 0.14f);
            Sfx.Play(Sound.Orb, 0.7f, 0f, d.kind == 1 ? 1.6f : 1f + Mathf.Repeat(score, 8) * 0.06f);
        }
    }
}
