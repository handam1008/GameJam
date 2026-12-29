using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;

namespace TinyWorld
{
    public partial class Fx : MonoBehaviour
    {
        enum Row { PuffRound, PuffWide, Impact, Flame, Swoosh, Splash, Streak, Bit }

        const int SheetSize = 8;
        const float BiggestFlash = 7f;

        static Fx instance;
        Material area;
        ParticleSystem puffs, clouds, impacts, flames, swooshes, splashes, streaks, chips, leaves, rings, circles, crystals, drops, rocks, blobs;

        void Awake()
        {
            instance = this;
            var db = GameManager.Instance.database;
            puffs = Sheet("Puffs", Row.PuffRound, ParticleSystemRenderMode.Billboard, -0.04f, 3f);
            clouds = Sheet("Clouds", Row.PuffWide, ParticleSystemRenderMode.Billboard, -0.04f, 3f);
            impacts = Sheet("Impacts", Row.Impact, ParticleSystemRenderMode.Billboard, 0f, 0f);
            flames = Sheet("Flames", Row.Flame, ParticleSystemRenderMode.Billboard, -0.12f, 1.2f);
            swooshes = Sheet("Swooshes", Row.Swoosh, ParticleSystemRenderMode.HorizontalBillboard, 0f, 0f);
            splashes = Sheet("Splashes", Row.Splash, ParticleSystemRenderMode.VerticalBillboard, 0f, 0f);
            splashes.GetComponent<ParticleSystemRenderer>().pivot = new Vector3(0f, 0.42f, 0f);
            streaks = Sheet("Streaks", Row.Streak, ParticleSystemRenderMode.Stretch, 0.5f, 3.5f);
            var stretch = streaks.GetComponent<ParticleSystemRenderer>();
            stretch.velocityScale = 0.05f;
            stretch.lengthScale = 2f;
            chips = Pieces("Chips", 0f);
            leaves = Pieces("Leaves", 0.5f);
            rings = Aged("Rings", db.fxShock, Grow());
            circles = Aged("Circles", db.fxSnail, null);
            area = new Material(db.fxSnail);
            area.SetFloat("_Shape", 4f);
            crystals = Make("Crystals", db.solidPiece, ParticleSystemRenderMode.Mesh, Pop(), 0f, 0f, db.crystalMesh);
            drops = Make("Drops", db.solidPiece, ParticleSystemRenderMode.Mesh, Shrink(), 2.2f, 0f, db.dropMesh);
            rocks = Make("Rocks", db.solidPiece, ParticleSystemRenderMode.Mesh, Shrink(), 2.6f, 0f, db.rockMesh);
            blobs = Make("Blobs", db.solidPiece, ParticleSystemRenderMode.Mesh, Pop(), 0f, 0f, db.blobMesh);
        }

        ParticleSystem Sheet(string name, Row row, ParticleSystemRenderMode mode, float gravity, float drag, AnimationCurve size = null)
        {
            var ps = Make(name, GameManager.Instance.database.fxSheet, mode, size, gravity, drag);
            var sheet = ps.textureSheetAnimation;
            sheet.enabled = true;
            sheet.numTilesX = sheet.numTilesY = SheetSize;
            sheet.animation = ParticleSystemAnimationType.SingleRow;
            sheet.rowMode = ParticleSystemAnimationRowMode.Custom;
            sheet.rowIndex = (int)row;
            sheet.frameOverTime = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0f, 1f, 0.999f));
            return ps;
        }

        ParticleSystem Pieces(string name, float from)
        {
            var ps = Sheet(name, Row.Bit, ParticleSystemRenderMode.Billboard, 1.5f, 1.4f, Shrink());
            var sheet = ps.textureSheetAnimation;
            sheet.frameOverTime = 0f;
            sheet.startFrame = new ParticleSystem.MinMaxCurve(from, from + 0.499f);
            var spin = ps.rotationOverLifetime;
            spin.enabled = true;
            spin.z = new ParticleSystem.MinMaxCurve(-7f, 7f);
            return ps;
        }

        ParticleSystem Aged(string name, Material material, AnimationCurve size)
        {
            var ps = Make(name, material, ParticleSystemRenderMode.HorizontalBillboard, size, 0f, 0f);
            ps.GetComponent<ParticleSystemRenderer>().SetActiveVertexStreams(new List<ParticleSystemVertexStream>
            {
                ParticleSystemVertexStream.Position, ParticleSystemVertexStream.Color, ParticleSystemVertexStream.UV,
                ParticleSystemVertexStream.AgePercent, ParticleSystemVertexStream.StableRandomX
            });
            return ps;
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
            if (size != null)
            {
                var sizeOver = ps.sizeOverLifetime;
                sizeOver.enabled = true;
                sizeOver.size = new ParticleSystem.MinMaxCurve(1f, size);
            }
            if (drag > 0f)
            {
                var limit = ps.limitVelocityOverLifetime;
                limit.enabled = true;
                limit.drag = drag;
                limit.limit = 100f;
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

        static void Emit(ParticleSystem ps, Vector3 position, Vector3 velocity, Color color, float size, float life, float turn = 0f) =>
            ps.Emit(new ParticleSystem.EmitParams { position = position, velocity = velocity, startColor = color, startSize = size, startLifetime = life, rotation = turn }, 1);

        static bool IsHot(Color c) => c.r > 0.8f && c.g < 0.6f && c.b < 0.3f;
        static bool IsWet(Color c) => c.b > 0.8f && c.b > c.g + 0.05f && c.r < 0.7f && c.g > 0.6f;
        static bool IsLeafy(Color c) => c.g > c.r + 0.05f && c.g > c.b + 0.05f;

        static void Puff(Vector3 position, Vector3 velocity, Color color, float size, float life) =>
            Emit(Random.value < 0.5f ? instance.puffs : instance.clouds, position, velocity, color, size, life, Random.Range(-20f, 20f));

        static void Bit(Vector3 position, Vector3 velocity, Color color, float size, float life)
        {
            if (IsWet(color)) Piece(instance.drops, position, velocity, color, size, life, Vector3.zero);
            else Emit(IsLeafy(color) ? instance.leaves : instance.chips, position, velocity, color, size, life, Random.value * 360f);
        }

        public static void Burst(Vector3 position, Color color, int count, float speed = 6f)
        {
            for (int i = 0; i < count; i++)
            {
                var way = Random.onUnitSphere;
                way.y = Mathf.Abs(way.y) * 0.8f + 0.1f;
                var shade = Color.Lerp(color, Palette.Cream, Random.value * 0.3f);
                if (i % 3 == 2 && speed > 3f) Emit(instance.streaks, position + way * 0.2f, way * Random.Range(speed * 0.9f, speed * 1.9f), shade, Random.Range(0.13f, 0.26f), Random.Range(0.18f, 0.34f));
                else Bit(position, way * Random.Range(speed * 0.35f, speed), shade, Random.Range(0.14f, 0.36f), Random.Range(0.4f, 0.8f));
            }
            var smoke = IsHot(color) ? Palette.Path : Color.Lerp(color, Palette.Cream, 0.55f);
            for (int i = 0; i < Mathf.Min(count / 8, 8); i++)
            {
                var way = Random.onUnitSphere;
                Puff(position + way * 0.3f, way * speed * 0.35f, smoke, Random.Range(0.4f, 0.75f) + speed * 0.04f, Random.Range(0.4f, 0.65f));
            }
        }

        public static void Ring(Vector3 position, Color color, float radius, float life = 0.5f) =>
            Emit(instance.rings, position + Vector3.up * 0.12f, Vector3.zero, color, radius * 2f, life);

        public static void Circle(Vector3 position, Color color, float radius, float life) =>
            Emit(instance.circles, position + Vector3.up * 0.1f, Vector3.zero, color, radius * 2f, life);

        public static void Flash(Vector3 position, Color color, float size, float life = 0.22f) =>
            Emit(instance.impacts, position, Vector3.zero, color, Mathf.Min(size, BiggestFlash), Mathf.Max(life, 0.18f) * 1.25f, Random.value * 360f);

        public static void Impact(Vector3 position, Color color, bool strong)
        {
            var toCamera = (Camera.main.transform.position - position).normalized;
            Flash(position + toCamera * 0.8f, color, strong ? 3.4f : 2f, 0.2f);
            Burst(position, color, strong ? 18 : 8, strong ? 9f : 6f);
            if (strong) Ring(position + Vector3.down * 0.5f, Palette.Cream, 2.2f, 0.35f);
        }

        public static void Slash(Vector3 center, Vector3 forward, float reach) => Slash(center, forward, reach, Palette.Cream);

        public static void Slash(Vector3 center, Vector3 forward, float reach, Color color) =>
            Emit(instance.swooshes, center + forward * 0.4f, Vector3.zero, color, reach * 2f, 0.26f, Mathf.Atan2(forward.x, forward.z) * Mathf.Rad2Deg);

        static bool IsGrassy(Vector3 at)
        {
            if (WorldLayout.SurfaceAt(at.x, at.z) != Surface.Ground || Mathf.Abs(at.y - WorldLayout.Height(at.x, at.z)) > 2f) return false;
            string region = WorldLayout.RegionAt(at.x, at.z).key;
            return region == "plain" || region == "wind" || region == "earth" || region == "lake";
        }

        public static void Dust(Vector3 position, int count)
        {
            bool grassy = IsGrassy(position);
            for (int i = 0; i < count; i++)
            {
                Vector2 side = Random.insideUnitCircle.normalized * Random.Range(1f, 3f);
                Puff(position + Vector3.up * 0.2f, new Vector3(side.x, Random.Range(0.4f, 1.2f), side.y), Color.Lerp(Palette.Path, Palette.Cream, Random.value * 0.7f), Random.Range(0.35f, 0.75f), Random.Range(0.35f, 0.6f));
                if (grassy && i % 4 == 3) Bit(position + Vector3.up * 0.2f, new Vector3(side.x, Random.Range(2f, 4f), side.y), Color.Lerp(Palette.Grass, Palette.GrassTip, Random.value), Random.Range(0.12f, 0.22f), 0.6f);
            }
        }

        public static void Confetti(Vector3 position, int count)
        {
            Color[] colors = { Palette.Gold, Palette.Magic, Palette.Heal, Palette.Water, Palette.Fire };
            for (int i = 0; i < count; i++)
                instance.rocks.Emit(new ParticleSystem.EmitParams
                {
                    position = position, velocity = new Vector3(Random.Range(-3.5f, 3.5f), Random.Range(6f, 13f), Random.Range(-3.5f, 3.5f)), startColor = colors[i % colors.Length],
                    startSize3D = new Vector3(Random.Range(0.14f, 0.24f), 0.025f, Random.Range(0.1f, 0.16f)), startLifetime = Random.Range(1f, 1.6f),
                    rotation3D = Random.insideUnitSphere * 360f, angularVelocity3D = Random.insideUnitSphere * 720f
                }, 1);
        }

        public static void Trail(Vector3 position, Color color, float size = 0.35f)
        {
            var at = position + Random.insideUnitSphere * 0.15f;
            if (IsHot(color)) Emit(instance.flames, at, Random.insideUnitSphere * 0.4f, color, size * 1.7f, 0.4f, Random.Range(-15f, 15f));
            else Puff(at, Random.insideUnitSphere * 0.5f, color, size * 1.3f, 0.45f);
        }

        public static void Skill(Element element, Vector3 center, float radius)
        {
            Color color = ElementChart.Color(element);
            Color shade = element == Element.Ice ? Palette.Cream : Palette.StoneDark;
            Circle(center, color, radius, 1f);
            Ring(center, color, radius * 1.5f, 0.55f);
            Flash(center + Vector3.up, color, radius * 1.6f, 0.3f);
            Feel.Shake(0.75f, center);
            Feel.Kick(5f);
            Sfx.Play(Sfx.Of(element));
            switch (element)
            {
                case Element.Fire:
                    for (int i = 0; i < 20; i++)
                    {
                        Vector2 p = Random.insideUnitCircle * radius * 0.85f;
                        float height = Mathf.Lerp(3.2f, 1.3f, p.magnitude / radius);
                        Emit(instance.flames, center + new Vector3(p.x, height * 0.4f, p.y), new Vector3(p.x * 0.4f, Random.Range(1f, 3f), p.y * 0.4f),
                            Color.Lerp(Palette.Fire, Palette.Gold, Random.value * 0.6f), height * Random.Range(0.8f, 1.2f), Random.Range(0.45f, 0.85f), Random.Range(-8f, 8f));
                    }
                    for (int i = 0; i < 9; i++)
                    {
                        Vector2 p = Random.insideUnitCircle * radius * 0.6f;
                        Puff(center + new Vector3(p.x, Random.Range(1.8f, 3f), p.y), new Vector3(p.x * 0.3f, Random.Range(3f, 5f), p.y * 0.3f), Palette.StoneDark, Random.Range(1.4f, 2.3f), Random.Range(0.8f, 1.2f));
                    }
                    Burst(center + Vector3.up, Palette.Fire, 26, 11f);
                    break;
                case Element.Water:
                    Emit(instance.splashes, center, Vector3.zero, Palette.Water, radius * 1.5f, 0.6f);
                    for (int i = 0; i < 7; i++)
                    {
                        float angle = i * Mathf.PI * 2f / 7f;
                        Emit(instance.splashes, center + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * radius * 0.75f, Vector3.zero, Color.Lerp(Palette.Water, Palette.Ice, Random.value), radius * Random.Range(0.45f, 0.7f), Random.Range(0.45f, 0.7f));
                    }
                    for (int i = 0; i < 28; i++)
                    {
                        Vector2 p = Random.insideUnitCircle * 4f;
                        Piece(instance.drops, center + Vector3.up * 0.3f, new Vector3(p.x, Random.Range(7f, 15f), p.y), Color.Lerp(Palette.Water, Palette.Cream, Random.value * 0.5f), Random.Range(0.25f, 0.65f), Random.Range(0.8f, 1.2f), Vector3.zero);
                    }
                    for (int i = 0; i < 8; i++)
                    {
                        Vector2 p = Random.insideUnitCircle.normalized * radius * 0.6f;
                        Puff(center + new Vector3(p.x, 0.4f, p.y), new Vector3(p.x, 1.2f, p.y), Color.Lerp(Palette.Ice, Palette.Cream, 0.7f), Random.Range(0.9f, 1.6f), Random.Range(0.5f, 0.8f));
                    }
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
                if (Random.value < 26f * Time.deltaTime)
                {
                    float h = Random.value;
                    Emit(instance.swooshes, center + Vector3.up * (h * 6f + 0.2f), Vector3.up * 1.5f, Color.Lerp(Palette.Wind, Palette.Cream, Random.value * 0.7f), Mathf.Lerp(1.6f, radius * 1.8f, h), 0.32f, Random.value * 360f);
                }
                if (Random.value < 34f * Time.deltaTime)
                {
                    float angle = Random.value * Mathf.PI * 2f, r = Random.Range(0.4f, 0.8f) * radius;
                    var side = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                    Emit(instance.leaves, center + side * r + Vector3.up * Random.Range(0.3f, 3f), new Vector3(-side.z, 0.8f, side.x) * 7f, Color.Lerp(Palette.Leaf, Palette.GrassTip, Random.value), Random.Range(0.2f, 0.4f), 0.8f, Random.value * 360f);
                }
                if (Random.value < 14f * Time.deltaTime) Dust(center + Random.insideUnitSphere.normalized * radius * 0.5f, 1);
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
            float height01 = Random.value;
            if (Random.value < 11f * Time.deltaTime)
                Emit(instance.swooshes, center + Vector3.up * (height01 * height + 0.2f), Vector3.up * 0.6f, Color.Lerp(color, Palette.Cream, Random.value * 0.4f), radius * Random.Range(1.2f, 2f), 0.45f, turn * Mathf.Rad2Deg);
            if (Random.value < 20f * Time.deltaTime)
            {
                float angle = Random.value * Mathf.PI * 2f;
                var side = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                Bit(center + side * (radius * Random.Range(0.55f, 1f)) + Vector3.up * (height01 * height + 0.2f), new Vector3(-side.z, 0.5f, side.x) * 6f - (inward ? side * 7f : Vector3.zero), color, Random.Range(0.16f, 0.34f), 0.6f);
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
            Float(text, color);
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
            Ring(ground, Palette.Gold, radius * 1.8f, 0.6f);
            Circle(ground, Palette.Gold, radius, 1.1f);
            for (int i = 0; i < 26; i++)
            {
                float a = i * 0.7f;
                var side = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                var from = ground + side * (radius * Random.Range(0.6f, 0.9f)) + Vector3.up * 0.1f;
                var shade = Color.Lerp(Palette.Gold, Palette.Cream, Random.value * 0.6f);
                if (i % 2 == 0) Emit(instance.streaks, from, Vector3.up * Random.Range(6f, 15f), shade, Random.Range(0.14f, 0.26f), Random.Range(0.4f, 0.8f));
                else Bit(from, Vector3.up * Random.Range(4f, 9f) + side, shade, Random.Range(0.16f, 0.32f), Random.Range(0.7f, 1.1f));
                if (i % 3 == 0) Puff(from, side * 3f, Color.Lerp(Palette.Gold, Palette.Cream, 0.7f), Random.Range(0.6f, 1f), 0.5f);
            }
        }

        public static void Orbs(Vector3 from, int count, System.Action onArrive) => instance.StartCoroutine(OrbRoutine(from, count, onArrive));

        static IEnumerator OrbRoutine(Vector3 from, int count, System.Action onArrive)
        {
            var player = GameManager.Instance.player;
            var burst = new Vector3[count];
            for (int i = 0; i < count; i++) burst[i] = Vector3.Scale(Random.onUnitSphere, new Vector3(2f, 1f, 2f)) + Vector3.up * 1.4f;
            const float duration = 0.75f;
            var last = new Vector3[count];
            for (int i = 0; i < count; i++) last[i] = from;
            for (float t = 0f; t < duration; t += Time.deltaTime)
            {
                float k = t / duration;
                for (int i = 0; i < count; i++)
                {
                    var p = Vector3.Lerp(from + burst[i] * Ease.OutCubic(Mathf.Min(1f, k * 2f)), player.Center, k * k * k);
                    if (Time.deltaTime > 0f) Emit(instance.streaks, p, (p - last[i]) / Time.deltaTime * 0.6f, Palette.Gold, 0.24f, 0.1f);
                    last[i] = p;
                }
                yield return null;
            }
            Flash(player.Center, Palette.Gold, 1.6f, 0.16f);
            Sfx.Play(Sound.Orb, 0.5f);
            onArrive();
        }

        static void Float(TextMesh text, Color color)
        {
            var t = text.transform;
            var side = Camera.main.transform.right * Random.Range(-0.7f, 0.7f);
            DOTween.Sequence().SetLink(text.gameObject)
                .Append(t.DOScale(1f, 0.24f).SetEase(DG.Tweening.Ease.OutBack, 3.2f))
                .Join(t.DOBlendableMoveBy(Vector3.up * 1.3f, 0.45f).SetEase(DG.Tweening.Ease.OutCubic))
                .Join(t.DOBlendableMoveBy(side, 0.8f).SetEase(DG.Tweening.Ease.OutQuad))
                .Insert(0.52f, t.DOScale(0.4f, 0.28f).SetEase(DG.Tweening.Ease.InBack))
                .Insert(0.52f, DOVirtual.Float(1f, 0f, 0.28f, a => text.color = color.Alpha(a)))
                .OnUpdate(() => t.rotation = Camera.main.transform.rotation)
                .OnComplete(() => texts.Give(0, text));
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
