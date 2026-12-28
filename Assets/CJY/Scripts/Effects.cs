using System.Collections.Generic;
using UnityEngine;

namespace TinyPalworld
{
    /// <summary>작은 조각이 튀는 임시 파티클.</summary>
    public class Burst : MonoBehaviour
    {
        readonly List<(Transform t, Vector3 v)> bits = new List<(Transform, Vector3)>();
        float age, scale;

        public static void Spawn(Vector3 pos, string hex, int count = 10, float speed = 4f, float size = 0.16f)
        {
            var b = new GameObject("Burst").AddComponent<Burst>();
            b.transform.position = pos;
            b.scale = size;
            for (int i = 0; i < count; i++)
            {
                var t = Shapes.Part(b.transform, Shape.Cube, Shapes.Glow(hex), Vector3.zero, Vector3.one * size, Random.insideUnitSphere * 180);
                b.bits.Add((t, (Random.onUnitSphere + Vector3.up * 0.7f) * speed * Random.Range(0.5f, 1f)));
            }
        }

        void Update()
        {
            age += Time.deltaTime;
            if (age > 0.6f) { Destroy(gameObject); return; }
            for (int i = 0; i < bits.Count; i++)
            {
                var (t, v) = bits[i];
                v += Vector3.down * 9f * Time.deltaTime;
                t.position += v * Time.deltaTime;
                t.localScale = Vector3.one * scale * (1 - age / 0.6f);
                bits[i] = (t, v);
            }
        }
    }

    /// <summary>코드로 만든 임시 효과음. 실제 사운드가 생기면 Play 안에서 교체하세요.</summary>
    public class Sfx : MonoBehaviour
    {
        static Sfx me;
        AudioSource source;
        readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();

        public static void Init(GameObject host)
        {
            me = host.AddComponent<Sfx>();
            me.source = host.AddComponent<AudioSource>();
            me.source.volume = 0.35f;
            me.Make("swing", 0.12f, 500, 180, 0.6f);
            me.Make("hit", 0.12f, 240, 90, 0.35f);
            me.Make("hurt", 0.25f, 200, 70, 0.25f);
            me.Make("throw", 0.18f, 300, 700, 0.1f);
            me.Make("shake", 0.1f, 420, 380, 0f);
            me.Make("catch", 0.5f, 520, 1040, 0f, 3);
            me.Make("fail", 0.3f, 400, 160, 0f);
            me.Make("pick", 0.1f, 800, 1200, 0f);
            me.Make("craft", 0.45f, 440, 880, 0f, 3);
            me.Make("click", 0.05f, 600, 600, 0f);
            me.Make("level", 0.8f, 392, 1175, 0f, 4);
        }

        void Make(string id, float len, float f0, float f1, float noise, int steps = 0)
        {
            const int rate = 22050;
            int n = (int)(len * rate);
            var data = new float[n];
            var rng = new System.Random(id.Length * 31);
            double phase = 0;
            for (int i = 0; i < n; i++)
            {
                float k = i / (float)n;
                float kk = steps > 0 ? Mathf.Floor(k * steps) / Mathf.Max(1, steps - 1) : k;
                phase += 2 * System.Math.PI * Mathf.Lerp(f0, f1, kk) / rate;
                float tone = (float)System.Math.Sin(phase);
                data[i] = Mathf.Lerp(tone, (float)rng.NextDouble() * 2 - 1, noise) * (1 - k) * Mathf.Min(1, i / 60f) * 0.6f;
            }
            var clip = AudioClip.Create(id, n, 1, rate, false);
            clip.SetData(data, 0);
            clips[id] = clip;
        }

        public static void Play(string id)
        {
            if (!me || !me.clips.TryGetValue(id, out var c)) return;
            me.source.pitch = Random.Range(0.94f, 1.06f);
            me.source.PlayOneShot(c);
        }
    }
}
