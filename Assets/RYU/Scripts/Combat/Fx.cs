using System.Collections;
using UnityEngine;

namespace TinyWorld
{
    /// 시각 효과 모음. 입자 시스템을 종류별로 하나씩만 두고 Emit으로 재사용한다.
    public class Fx : MonoBehaviour
    {
        static Fx instance;
        ParticleSystem dots, sparks, rings, circles, flashes, crystals, drops, rocks;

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

        // ── 기본 효과 ─────────────────────────────────────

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

        // ── 속성 기술 ─────────────────────────────────────

        public static void Skill(Element element, Vector3 center, float radius)
        {
            Color color = ElementChart.Color(element);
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
                            var side = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                            var tilt = Quaternion.FromToRotation(Vector3.up, (Vector3.up * 2f + side * (ring - 1)).normalized).eulerAngles;
                            Piece(instance.crystals, center + side * (ring * radius / 3.4f) + Vector3.up * 0.4f, Vector3.zero, Color.Lerp(Palette.Earth, Palette.StoneDark, Random.value * 0.6f), Random.Range(1.7f, 2.6f), 0.85f + ring * 0.08f, tilt);
                        }
                    for (int i = 0; i < 22; i++)
                    {
                        var v = Random.onUnitSphere * 6f;
                        Piece(instance.rocks, center + Vector3.up * 0.5f, new Vector3(v.x, Random.Range(5f, 11f), v.z), Palette.StoneDark, Random.Range(0.2f, 0.5f), 1f, Random.insideUnitSphere * 360f);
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
                    var p = center + new Vector3(Mathf.Cos(angle) * r, h * 6f + 0.2f, Mathf.Sin(angle) * r);
                    var v = new Vector3(-Mathf.Sin(angle), 0.35f, Mathf.Cos(angle)) * 7f;
                    Emit(i == 0 ? instance.sparks : instance.dots, p, v, Color.Lerp(Palette.Wind, Palette.Cream, Random.value * 0.6f).Alpha(0.55f), Random.Range(0.3f, 0.7f), 0.35f);
                }
                if (Random.value < 0.35f) Ring(center + Vector3.up * Random.Range(0.3f, 4f), Palette.Wind, Random.Range(1.5f, radius), 0.3f);
                yield return null;
            }
        }

        // ── 글자 ─────────────────────────────────────────

        public static void DamageText(Vector3 position, float amount, float multiplier)
        {
            Color color = multiplier > 1f ? Palette.Gold : multiplier < 1f ? Palette.Stone : Palette.Cream;
            WorldText(position + Random.insideUnitSphere * 0.4f, Mathf.CeilToInt(amount) + (multiplier > 1f ? "!" : ""), color, multiplier > 1f ? 0.15f : 0.095f);
        }

        public static void WorldText(Vector3 position, string content, Color color, float size)
        {
            var go = new GameObject("WorldText");
            go.transform.position = position;
            var text = go.AddComponent<TextMesh>();
            text.font = GameUI.Font;
            text.fontSize = 54;
            text.fontStyle = FontStyle.Bold;
            text.characterSize = size;
            text.anchor = TextAnchor.MiddleCenter;
            text.color = color;
            text.text = content;
            go.GetComponent<MeshRenderer>().sharedMaterial = GameUI.Font.material;
            instance.StartCoroutine(FloatUp(go.transform, text, color));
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
            Destroy(t.gameObject);
        }

        // ── 축소 마법 ─────────────────────────────────────

        /// 지팡이에서 빛줄기가 나가 대상을 붙잡고, 작아진 대상이 소용돌이치며 병으로 들어간다. 끝나면 대상을 없앤다.
        public static void ShrinkInto(Transform target, Vector3 center, float radius, System.Action onDone = null) =>
            instance.StartCoroutine(instance.ShrinkRoutine(target, center, radius, onDone));

        IEnumerator ShrinkRoutine(Transform target, Vector3 center, float radius, System.Action onDone)
        {
            var player = GameManager.Instance.player;
            var jar = player.backJar.transform;
            Vector3 startScale = target.localScale;
            Vector3 ground = target.position;
            Color magic = Palette.Magic;
            Sfx.Play(Sound.Beam);
            Circle(ground, magic, radius * 1.9f, 1.1f);
            Feel.Kick(-5f);

            var beam = new GameObject("Beam").AddComponent<LineRenderer>();
            beam.sharedMaterial = GameManager.Instance.database.glowTrail;
            beam.positionCount = 14;
            beam.textureMode = LineTextureMode.Stretch;
            const float hold = 0.45f;
            for (float t = 0f; t < hold; t += Time.deltaTime)
            {
                float k = t / hold;
                Vector3 from = player.staffTip.position;
                for (int i = 0; i < 14; i++)
                {
                    float s = i / 13f;
                    float swing = Mathf.Sin(s * Mathf.PI);
                    beam.SetPosition(i, Vector3.Lerp(from, center, Mathf.Clamp01(s * (0.3f + k * 3f))) + new Vector3(Mathf.Sin(s * 11f + t * 34f), Mathf.Cos(s * 9f + t * 28f), 0f) * (0.22f * swing));
                }
                beam.startColor = magic;
                beam.endColor = Palette.Cream;
                beam.widthMultiplier = 0.55f * (1f - k * 0.4f);
                target.localScale = startScale * (1f + Mathf.Sin(t * 55f) * 0.05f * (1f + k));
                float a = t * 14f;
                Trail(center + new Vector3(Mathf.Cos(a), Mathf.Sin(a * 0.7f) * 0.7f, Mathf.Sin(a)) * radius * 1.3f, magic);
                yield return null;
            }
            Destroy(beam.gameObject);
            Flash(center, magic, radius * 5f, 0.25f);
            Burst(center, Palette.Magic, 34, 8f);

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
                Trail(path, magic, 0.45f);
                yield return null;
            }
            player.backJar.Pulse();
            Burst(jar.position + Vector3.up * 0.5f, Palette.Gold, 22, 5f);
            Flash(jar.position + Vector3.up * 0.4f, Palette.Gold, 2.2f, 0.25f);
            Sfx.Play(Sound.Capture, 1f, 0f);
            Destroy(target.gameObject);
            onDone?.Invoke();
        }
    }
}
