using System.Collections.Generic;
using TinyWorld;
using UnityEngine;
using UnityEngine.UI;

namespace SnailPlus
{
    /// 쓰다듬는 손: 문지르는 소리와 손끝에서 흩어지는 반짝이
    public class PetPalm
    {
        class Glint { public Image image; public Vector2 at, speed; public float life, length, size, spin; }

        const float GlintGap = 24f, RubGap = 95f, RubRest = 0.16f, Fall = 130f;
        const int Voices = 3;
        static readonly Color[] Shades = { new Color(1f, 0.78f, 0.2f), Color.white, new Color(1f, 0.5f, 0.64f) };

        readonly RectTransform root;
        readonly Image hand, halo;
        readonly Sprite star, dot;
        readonly List<Glint> glints = new List<Glint>();
        readonly AudioSource[] voices = new AudioSource[Voices];
        readonly AudioClip[] rubs;
        Vector2 last;
        float walked, rubbed, rest, squeeze, ring = 1f;
        int turn;
        bool was;

        public PetPalm(RectTransform root, Image hand)
        {
            (this.root, this.hand) = (root, hand);
            star = Draw((x, y) => Mathf.Clamp01(1.15f - Mathf.Pow(Mathf.Sqrt(Mathf.Abs(x)) + Mathf.Sqrt(Mathf.Abs(y)), 2f) * 1.15f) * 3f);
            dot = Draw((x, y) => Mathf.Pow(Mathf.Clamp01(1f - Mathf.Sqrt(x * x + y * y)), 1.5f));
            halo = PlusUi.Picture("Halo", root, Vector2.zero, Vector2.zero, Vector2.one * 150f, dot, Palette.Gold.Alpha(0f));
            halo.rectTransform.pivot = Vector2.one * 0.5f;
            halo.transform.SetSiblingIndex(hand.transform.GetSiblingIndex());
            // 손바닥이 오가는 소리라서 가는 쪽과 오는 쪽의 높이가 조금 다르다.
            rubs = new[] { Rub("Rub Out", 900f, 2300f), Rub("Rub Back", 2000f, 800f) };
            for (int i = 0; i < Voices; i++)
            {
                voices[i] = root.gameObject.AddComponent<AudioSource>();
                voices[i].playOnAwake = false;
            }
        }

        static AudioClip Rub(string name, float from, float to)
        {
            var samples = new Synth(0.24f).Hiss(0f, 0.22f, from, to, 0.8f, 7f, 0.05f).Finish(0.6f);
            var clip = AudioClip.Create(name, samples.Length, 1, Synth.Rate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        static Sprite Draw(System.Func<float, float, float> alpha)
        {
            const int size = 64;
            var picture = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                    picture.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(alpha((x + 0.5f) / size * 2f - 1f, (y + 0.5f) / size * 2f - 1f))));
            picture.Apply();
            return Sprite.Create(picture, new Rect(0f, 0f, size, size), Vector2.one * 0.5f);
        }

        /// 손을 옮긴 다음에 부른다.
        public void Tick(bool stroking, float dt)
        {
            var at = hand.rectTransform.anchoredPosition;
            rest -= dt;
            if (stroking && !was) { rubbed = RubGap; last = at; }
            if (stroking)
            {
                float moved = Mathf.Min((at - last).magnitude, 120f);
                walked += moved;
                rubbed += moved;
                for (; walked >= GlintGap; walked -= GlintGap) Shed(at, (at - last).normalized);
                if (rubbed >= RubGap && rest <= 0f) Sound();
            }
            was = stroking;
            last = at;

            squeeze = Mathf.MoveTowards(squeeze, 0f, dt * 5f);
            hand.rectTransform.localScale = Vector3.one * ((stroking ? 1.12f : 1f) + squeeze * 0.25f);
            ring = Mathf.Min(1f, ring + dt * 2.6f);
            halo.rectTransform.anchoredPosition = at;
            halo.rectTransform.localScale = Vector3.one * (0.6f + ring * 1.1f);
            halo.color = Palette.Gold.Alpha(hand.enabled ? Mathf.Max((1f - ring) * 0.75f, stroking ? 0.22f : 0f) : 0f);
            Fly(dt);
        }

        /// 한 번 쓰다듬기를 채웠을 때 손에서 한꺼번에 터진다.
        public void Burst()
        {
            squeeze = 1f;
            ring = 0f;
            var at = hand.rectTransform.anchoredPosition;
            for (int i = 0; i < 9; i++) Add(at, Quaternion.Euler(0f, 0f, i * 40f + Random.Range(-12f, 12f)) * Vector2.up * Random.Range(260f, 420f), Random.Range(42f, 68f), 0.8f);
        }

        void Sound()
        {
            rubbed = 0f;
            rest = RubRest;
            var voice = voices[turn % Voices];
            voice.clip = rubs[turn++ % rubs.Length];
            voice.pitch = Random.Range(0.92f, 1.1f);
            voice.volume = 0.5f * Settings.Effects;
            voice.Play();
        }

        void Shed(Vector2 at, Vector2 way) =>
            Add(at + Random.insideUnitCircle * 26f, -way * Random.Range(20f, 70f) + Random.insideUnitCircle * 60f + Vector2.up * 50f, Random.Range(28f, 50f), Random.Range(0.45f, 0.75f));

        void Add(Vector2 at, Vector2 speed, float size, float length)
        {
            var image = PlusUi.Picture("Glint", root, Vector2.zero, at, Vector2.one * size, Random.value < 0.7f ? star : dot, Shades[Random.Range(0, Shades.Length)]);
            image.rectTransform.pivot = Vector2.one * 0.5f;
            image.transform.SetSiblingIndex(hand.transform.GetSiblingIndex());
            glints.Add(new Glint { image = image, at = at, speed = speed, size = size, length = length, spin = Random.Range(-140f, 140f) });
        }

        void Fly(float dt)
        {
            for (int i = glints.Count - 1; i >= 0; i--)
            {
                var g = glints[i];
                g.life += dt;
                float k = g.life / g.length;
                if (k >= 1f)
                {
                    Object.Destroy(g.image.gameObject);
                    glints.RemoveAt(i);
                    continue;
                }
                g.speed = g.speed * Mathf.Exp(-2.5f * dt) + Vector2.down * (Fall * dt);
                g.at += g.speed * dt;
                g.image.rectTransform.anchoredPosition = g.at;
                g.image.rectTransform.localRotation = Quaternion.Euler(0f, 0f, g.spin * g.life);
                g.image.rectTransform.localScale = Vector3.one * Mathf.Sin(Mathf.Sqrt(k) * Mathf.PI);
            }
        }

        public void Clear()
        {
            foreach (var g in glints) Object.Destroy(g.image.gameObject);
            glints.Clear();
            was = false;
            ring = 1f;
            squeeze = walked = 0f;
        }
    }
}
