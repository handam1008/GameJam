using System.Collections;
using UnityEngine;

namespace TinyWorld
{
    public class Fx : MonoBehaviour
    {
        static Fx instance;
        ParticleSystem dots, sparks, rings, circles, flashes, crystals, drops, rocks, blobs;

        void Awake()
        {
            instance = this;
            var db = GameManager.Instance.database;
            dots = Make("Dots", db.glowDot, ParticleSystemRenderMode.Billboard, Shrink(), 0.6f, 2.5f);
            sparks = Make("Sparks", db.glowSpark, ParticleSystemRenderMode.Billboard, Shrink(), 0f, 3f);
            rings = Make("Rings", db.glowRing, ParticleSystemRenderMode.HorizontalBillboard, Grow(), 0f, 0f);
            circles = Make("Circles", db.magicCircle, ParticleSystemRenderMode.HorizontalBillboard, Pop(), 0f, 0f);
            flashes = Make("Flashes", db.glowDot, ParticleSystemRenderMode.Billboard, Shrink(), 0f, 0f);
            crystals = Make("Crystals", db.solidPiece, ParticleSystemRenderMode.Mesh, Pop(), 0f, 0f, db.crystalMesh);
            drops = Make("Drops", db.solidPiece, ParticleSystemRenderMode.Mesh, Shrink(), 2.2f, 0f, db.dropMesh);
            rocks = Make("Rocks", db.solidPiece, ParticleSystemRenderMode.Mesh, Shrink(), 2.6f, 0f, db.rockMesh);
            blobs = Make("Blobs", db.solidPiece, ParticleSystemRenderMode.Mesh, Pop(), 0f, 0f, db.blobMesh);
        }

        static AnimationCurve Shrink() => new AnimationCurve(new Keyframe(0f, 1f, 0f, -0.3f), new Keyframe(1f, 0f, -2f, 0f));
        static AnimationCurve Grow() => new AnimationCurve(new Keyframe(0f, 0.1f, 0f, 3.5f), new Keyframe(1f, 1f, 0f, 0f));
        static AnimationCurve Pop() => new AnimationCurve(new Keyframe(0f, 0f, 0f, 14f), new Keyframe(0.16f, 1.12f), new Keyframe(0.26f, 1f), new Keyframe(0.75f, 1f), new Keyframe(1f, 0f, -5f, 0f));

        ParticleSystem Make(string name, Material material, ParticleSystemRenderMode mode, AnimationCurve size, float gravity, float drag, Mesh mesh = null)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 1500;
            main.gravityModifier = gravity;
            main.startRotation3D = mesh != null;
            var emission = ps.emission;
            emission.enabled = false;
            var shape = ps.shape;
            shape.enabled = false;
            var sizeOver = ps.sizeOverLifetime;
            sizeOver.enabled = true;
            sizeOver.size = new ParticleSystem.MinMaxCurve(1f, size);
            if (drag > 0f)
            {
                var limit = ps.limitVelocityOverLifetime;
                limit.enabled = true;
                limit.drag = drag;
                limit.limit = 100f;
            }
            if (mesh == null)
            {
                var colorOver = ps.colorOverLifetime;
                colorOver.enabled = true;
                var gradient = new Gradient();
                gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f) },
                    new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.8f, 0.5f), new GradientAlphaKey(0f, 1f) });
                colorOver.color = gradient;
            }
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            renderer.renderMode = mode;
            renderer.maxParticleSize = 5f;
            if (mesh != null)
            {
                renderer.mesh = mesh;
                renderer.alignment = ParticleSystemRenderSpace.World;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            }
            return ps;
        }

        static void Emit(ParticleSystem ps, Vector3 position, Vector3 velocity, Color color, float size, float life) =>
            ps.Emit(new ParticleSystem.EmitParams { position = position, velocity = velocity, startColor = color, startSize = size, startLifetime = life }, 1);

        public static void Burst(Vector3 position, Color color, int count, float speed = 6f)
        {
            for (int i = 0; i < count; i++)
                Emit(i % 3 == 0 ? instance.sparks : instance.dots, position, Random.onUnitSphere * Random.Range(speed * 0.25f, speed),
                    Color.Lerp(color, Palette.Cream, Random.value * 0.25f), Random.Range(0.18f, 0.5f), Random.Range(0.3f, 0.75f));
        }

        public static void Ring(Vector3 position, Color color, float radius, float life = 0.5f) =>
            Emit(instance.rings, position + Vector3.up * 0.12f, Vector3.zero, color, radius * 2f, life);

        public static void Circle(Vector3 position, Color color, float radius, float life) =>
            Emit(instance.circles, position + Vector3.up * 0.1f, Vector3.zero, color, radius * 2f, life);

        public static void Flash(Vector3 position, Color color, float size, float life = 0.22f) =>
            Emit(instance.flashes, position, Vector3.zero, color, size, life);

        public static void Impact(Vector3 position, Color color, bool strong)
        {
            Burst(position, color, strong ? 22 : 9, strong ? 9f : 5f);
            Flash(position, color, strong ? 3.2f : 1.5f, 0.16f);
            if (strong) Emit(instance.sparks, position, Vector3.zero, Palette.Gold, 3.4f, 0.28f);
        }

        public static void Dust(Vector3 position, int count)
        {
            for (int i = 0; i < count; i++)
            {
                Vector2 side = Random.insideUnitCircle.normalized * Random.Range(1f, 3f);
                Emit(instance.dots, position + Vector3.up * 0.15f, new Vector3(side.x, Random.Range(0.6f, 1.6f), side.y), Palette.Cream.Alpha(0.35f), Random.Range(0.4f, 0.8f), Random.Range(0.3f, 0.55f));
            }
        }

        public static void Confetti(Vector3 position, int count)
        {
            Color[] colors = { Palette.Gold, Palette.Magic, Palette.Heal, Palette.Water, Palette.Fire };
            for (int i = 0; i < count; i++)
            {
                var velocity = new Vector3(Random.Range(-3f, 3f), Random.Range(6f, 12f), Random.Range(-3f, 3f));
                Emit(instance.rocks, position, velocity, colors[i % colors.Length], Random.Range(0.12f, 0.24f), Random.Range(0.9f, 1.4f));
            }
        }

        public static void Trail(Vector3 position, Color color, float size = 0.35f) =>
            Emit(instance.dots, position + Random.insideUnitSphere * 0.15f, Random.insideUnitSphere * 0.5f, color, size, 0.45f);

        public static void Skill(Element element, Vector3 center, float radius)
        {
            Color color = ElementChart.Color(element);
            Color shade = element == Element.Ice ? Palette.Cream : Palette.StoneDark;
            Circle(center, color, radius, 1f);
            Ring(center, color, radius * 1.5f, 0.55f);
            Flash(center + Vector3.up, color, radius * 2.4f, 0.3f);
            Feel.Shake(0.55f);
            Feel.Kick(5f);
            Sfx.Play(Sfx.Of(element));
            switch (element)
            {
                case Element.Fire:
                    for (int i = 0; i < 26; i++)
                    {
                        Vector2 p = Random.insideUnitCircle * radius * 0.8f;
                        Piece(instance.crystals, center + new Vector3(p.x, 0.2f, p.y), new Vector3(p.x * 0.3f, Random.Range(3f, 9f), p.y * 0.3f),
                            Color.Lerp(Palette.Fire, Palette.Gold, Random.value), Random.Range(0.5f, 1.3f), Random.Range(0.4f, 0.8f), new Vector3(Random.Range(-15f, 15f), Random.value * 360f, Random.Range(-15f, 15f)));
                    }
                    Burst(center + Vector3.up, Palette.Gold, 50, 13f);
                    break;
                case Element.Water:
                    for (int i = 0; i < 40; i++)
                    {
                        Vector2 p = Random.insideUnitCircle * 3.2f;
                        Piece(instance.drops, center + Vector3.up * 0.3f, new Vector3(p.x, Random.Range(9f, 17f), p.y), Color.Lerp(Palette.Water, Palette.Cream, Random.value * 0.5f), Random.Range(0.35f, 0.85f), Random.Range(0.8f, 1.2f), Vector3.zero);
                    }
                    Ring(center + Vector3.up * 0.6f, Palette.Water, radius, 0.7f);
                    Burst(center + Vector3.up * 2f, Palette.Water, 40, 8f);
                    break;
                case Element.Wind:
                    instance.StartCoroutine(Tornado(center, radius));
                    break;
                default:
                    for (int ring = 1; ring <= 3; ring++)
                        for (int i = 0; i < ring * 5; i++)
                        {
                            float angle = (i + ring * 0.3f) * Mathf.PI * 2f / (ring * 5);
                            Vector3 side = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                            Vector3 tilt = Quaternion.FromToRotation(Vector3.up, (Vector3.up * 2f + side * (ring - 1)).normalized).eulerAngles;
                            Piece(instance.crystals, center + side * (ring * radius / 3.4f) + Vector3.up * 0.4f, Vector3.zero, Color.Lerp(color, shade, Random.value * 0.6f), Random.Range(1.7f, 2.6f), 0.85f + ring * 0.08f, tilt);
                        }
                    for (int i = 0; i < 22; i++)
                    {
                        Vector3 v = Random.onUnitSphere * 6f;
                        Piece(instance.rocks, center + Vector3.up * 0.5f, new Vector3(v.x, Random.Range(5f, 11f), v.z), shade, Random.Range(0.2f, 0.5f), 1f, Random.insideUnitSphere * 360f);
                    }
                    Dust(center, 30);
                    break;
            }
        }

        static void Piece(ParticleSystem ps, Vector3 position, Vector3 velocity, Color color, float size, float life, Vector3 rotation) =>
            ps.Emit(new ParticleSystem.EmitParams { position = position, velocity = velocity, startColor = color, startSize = size, startLifetime = life, rotation3D = rotation }, 1);

        static IEnumerator Tornado(Vector3 center, float radius)
        {
            const float duration = 0.8f;
            for (float t = 0f; t < duration; t += Time.deltaTime)
            {
                for (int i = 0; i < 5; i++)
                {
                    float h = Random.value;
                    float angle = t * 22f + h * 9f + i * 1.257f;
                    float r = Mathf.Lerp(0.5f, radius * 0.75f, h);
                    Vector3 p = center + new Vector3(Mathf.Cos(angle) * r, h * 6f + 0.2f, Mathf.Sin(angle) * r);
                    Vector3 v = new Vector3(-Mathf.Sin(angle), 0.35f, Mathf.Cos(angle)) * 7f;
                    Emit(i == 0 ? instance.sparks : instance.dots, p, v, Color.Lerp(Palette.Wind, Palette.Cream, Random.value * 0.6f).Alpha(0.55f), Random.Range(0.3f, 0.7f), 0.35f);
                }
                if (Random.value < 0.35f) Ring(center + Vector3.up * Random.Range(0.3f, 4f), Palette.Wind, Random.Range(1.5f, radius), 0.3f);
                yield return null;
            }
        }

        public static void Puddle(Vector3 center, float radius, Color color, Color light, float life)
        {
            int count = Mathf.CeilToInt(radius * radius * 1.3f) + 3;
            for (int i = 0; i < count; i++)
            {
                float r = radius * 0.85f * Mathf.Sqrt((i + 0.5f) / count);
                float angle = i * 2.4f;
                Vector3 p = center + new Vector3(Mathf.Cos(angle) * r, 0f, Mathf.Sin(angle) * r);
                float ground = WorldLayout.Height(p.x, p.z);
                if (Mathf.Abs(ground - center.y) < 2f) p.y = ground;
                float size = Random.Range(1.1f, 1.7f);
                instance.blobs.Emit(new ParticleSystem.EmitParams
                {
                    position = p + Vector3.up * 0.04f, velocity = Vector3.zero, startColor = Color.Lerp(color, light, Random.value * 0.5f),
                    startSize3D = new Vector3(size, 0.22f, size * Random.Range(0.8f, 1.1f)), startLifetime = life * Random.Range(0.92f, 1f), rotation3D = Vector3.zero
                }, 1);
            }
        }

        public static void Swirl(Vector3 center, float radius, float height, float turn, Color color, bool inward)
        {
            for (int i = 0; i < 6; i++)
            {
                float h = Random.value;
                float angle = turn + h * 9f + i * 1.05f;
                var side = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                Vector3 along = new Vector3(-side.z, 0.1f, side.x) * 6f - (inward ? side * 9f : Vector3.zero);
                Emit(instance.dots, center + side * (radius * Random.Range(0.55f, 1f)) + Vector3.up * (h * height + 0.2f), along,
                    Color.Lerp(color, Palette.Cream, Random.value * 0.25f).Alpha(0.75f), Random.Range(0.6f, 1.2f), 0.5f);
            }
        }

        public static void DamageText(Vector3 position, float amount, float multiplier)
        {
            Color color = multiplier > 1f ? Palette.Gold : multiplier < 1f ? Palette.Stone : Palette.Cream;
            WorldText(position + Random.insideUnitSphere * 0.4f, Mathf.CeilToInt(amount) + (multiplier > 1f ? "!" : ""), color, multiplier > 1f ? 0.15f : 0.095f);
        }

        public static void WorldText(Vector3 position, string content, Color color, float size)
        {
            var text = texts.Take(0);
            text.gameObject.SetActive(true);
            text.transform.position = position;
            text.transform.localScale = Vector3.zero;
            text.characterSize = size;
            text.color = color;
            text.text = content;
            instance.StartCoroutine(FloatUp(text.transform, text, color));
        }

        static readonly Pool<int, TextMesh> texts = new Pool<int, TextMesh>(BuildText);

        static TextMesh BuildText(int key)
        {
            var text = new GameObject("WorldText").AddComponent<TextMesh>();
            text.font = GameUI.Font;
            text.fontSize = 54;
            text.anchor = TextAnchor.MiddleCenter;
            text.GetComponent<MeshRenderer>().sharedMaterial = GameUI.Font.material;
            return text;
        }

        public static void LevelUp(Vector3 ground, float radius)
        {
            Ring(ground, Palette.Gold, radius * 1.6f, 0.7f);
            Circle(ground, Palette.Gold, radius, 1.1f);
            Flash(ground + Vector3.up, Palette.Gold, radius * 3f, 0.35f);
            for (int i = 0; i < 46; i++)
            {
                float a = i * 0.7f;
                var side = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                Emit(i % 4 == 0 ? instance.sparks : instance.dots, ground + side * (radius * 0.7f) + Vector3.up * 0.1f, Vector3.up * Random.Range(3f, 9f) + side * 0.4f,
                    Color.Lerp(Palette.Gold, Palette.Cream, Random.value * 0.6f), Random.Range(0.2f, 0.5f), Random.Range(0.5f, 1.1f));
            }
        }

        public static void Orbs(Vector3 from, int count, System.Action onArrive) => instance.StartCoroutine(OrbRoutine(from, count, onArrive));

        static IEnumerator OrbRoutine(Vector3 from, int count, System.Action onArrive)
        {
            var player = GameManager.Instance.player;
            var burst = new Vector3[count];
            for (int i = 0; i < count; i++) burst[i] = Vector3.Scale(Random.onUnitSphere, new Vector3(2f, 1f, 2f)) + Vector3.up * 1.4f;
            const float duration = 0.75f;
            for (float t = 0f; t < duration; t += Time.deltaTime)
            {
                float k = t / duration;
                for (int i = 0; i < count; i++)
                {
                    var p = Vector3.Lerp(from + burst[i] * Ease.OutCubic(Mathf.Min(1f, k * 2f)), player.Center, k * k * k);
                    Emit(instance.dots, p, Vector3.zero, Palette.Gold, 0.3f, 0.12f);
                }
                yield return null;
            }
            Flash(player.Center, Palette.Gold, 1.6f, 0.16f);
            Sfx.Play(Sound.Orb, 0.5f);
            onArrive();
        }

        static IEnumerator FloatUp(Transform t, TextMesh text, Color color)
        {
            const float duration = 0.8f;
            for (float time = 0f; time < duration; time += Time.deltaTime)
            {
                float k = time / duration;
                t.position += Vector3.up * (2.6f * (1f - k) * Time.deltaTime);
                t.rotation = Camera.main.transform.rotation;
                t.localScale = Vector3.one * Ease.OutBack(Mathf.Clamp01(k * 5f));
                text.color = color.Alpha(1f - Mathf.Clamp01((k - 0.6f) / 0.4f));
                yield return null;
            }
            texts.Give(0, text);
        }

        public static void ShrinkInto(Transform target, Vector3 center, float radius, System.Action onDone) =>
            instance.StartCoroutine(instance.ShrinkRoutine(target, center, radius, onDone));

        IEnumerator ShrinkRoutine(Transform target, Vector3 center, float radius, System.Action onDone)
        {
            var tank = GameManager.Instance.tank;
            var jar = tank.transform;
            Vector3 startScale = target.localScale;
            Vector3 ground = target.position;
            Color slime = Palette.Slime;
            Sfx.Play(Sound.Beam);
            Circle(ground, slime, radius * 1.9f, 1.1f);
            Feel.Kick(-5f);

            const float hold = 0.45f;
            for (float t = 0f; t < hold; t += Time.deltaTime)
            {
                float k = t / hold;
                target.localScale = startScale * (1f + Mathf.Sin(t * 55f) * 0.05f * (1f + k));
                float a = t * 14f;
                Trail(center + new Vector3(Mathf.Cos(a), Mathf.Sin(a * 0.7f) * 0.7f, Mathf.Sin(a)) * radius * 1.3f, slime);
                yield return null;
            }
            Flash(center, slime, radius * 5f, 0.25f);
            Burst(center, slime, 34, 8f);

            const float duration = 0.6f;
            Vector3 offset = target.position - center;
            for (float t = 0f; t < duration; t += Time.deltaTime)
            {
                float k = t / duration;
                float scale = Mathf.Lerp(1f, 0.06f, Ease.OutCubic(k));
                float angle = k * k * 12f;
                Vector3 path = Vector3.Lerp(center, jar.position + Vector3.up * 0.4f, k * k);
                path += new Vector3(Mathf.Cos(angle), 1.2f, Mathf.Sin(angle)) * (Mathf.Sin(k * Mathf.PI) * 1.3f);
                target.localScale = startScale * scale;
                target.position = path + offset * scale;
                target.Rotate(0f, 1100f * Time.deltaTime, 0f);
                Trail(path, slime, 0.45f);
                yield return null;
            }
            tank.Pulse();
            Burst(jar.position + Vector3.up * 0.5f, Palette.Gold, 22, 5f);
            Flash(jar.position + Vector3.up * 0.4f, Palette.Gold, 2.2f, 0.25f);
            Sfx.Play(Sound.Capture, 1f, 0f);
            onDone();
        }
    }
}
