using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using static TinyWorld.TinyWorldAssets;

namespace TinyWorld
{
    // 껍데기 사막에서 할 일: 모래폭풍, 모래시계, 모래 신전, 거대 껍데기 결투장, 잠든 사막달팽이
    static partial class BigMapBuilder
    {
        static readonly Vector2 StormWay = new Vector2(-0.52f, -0.854f).normalized;

        static void DesertPlay(Transform desert)
        {
            Storm(desert);
            Hourglasses(desert);
            BuriedTemple(desert);
            ShellDungeon(desert);
            Sleepers(desert);
        }

        // ---------- 모래폭풍 ----------

        // 이미 있으면 속만 바꾼다. 다른 곳에서 가리키던 것이 끊기지 않는다
        static T Keep<T>(string file, T fresh) where T : UnityEngine.Object
        {
            string path = $"{Big.Assets}/Textures/{file}.asset";
            var old = AssetDatabase.LoadAssetAtPath<T>(path);
            fresh.name = file;
            if (old == null) { AssetDatabase.CreateAsset(fresh, path); return fresh; }
            EditorUtility.CopySerialized(fresh, old);
            EditorUtility.SetDirty(old);
            UnityEngine.Object.DestroyImmediate(fresh);
            return old;
        }

        static void Storm(Transform desert)
        {
            var temple = P(785.5f, 186.5f);
            var storm = Group("모래폭풍", desert).gameObject.AddComponent<SandStorm>();
            storm.way = StormWay;
            storm.temple = temple;
            storm.area = new Rect(-430f, 60f, 900f, 1040f);
            storm.map = StormMap(storm.area, temple);

            var veil = Group("막", storm.transform);
            var sheet = Big.Mesh("Storm Veil", () => new Mesh { vertices = new[] { V(-1, -1, 0), V(3, -1, 0), V(-1, 3, 0) }, triangles = new[] { 0, 1, 2 }, bounds = new Bounds(Vector3.zero, Vector3.one * 9000f) });
            sheet.bounds = new Bounds(Vector3.zero, Vector3.one * 9000f);
            veil.gameObject.AddComponent<MeshFilter>().sharedMesh = sheet;
            var renderer = veil.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = Big.Material("SandStorm", "SandStorm", m => m.SetTexture("_Noise", StormNoise()));
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.enabled = false;
            storm.veil = renderer;

            ParticleSystem Blow(string name, int most, float life, float size, float wide, Color tone, Vector3 room, float speed, Material skin)
            {
                var ps = Group(name, storm.transform).gameObject.AddComponent<ParticleSystem>();
                ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                var main = ps.main;
                main.startLifetime = life;
                main.startSpeed = 0f;
                main.startSize = new ParticleSystem.MinMaxCurve(size, size * wide);
                main.startColor = tone;
                main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                main.maxParticles = most;
                var area = ps.shape;
                area.shapeType = ParticleSystemShapeType.Box;
                area.rotation = V(0, Mathf.Atan2(StormWay.x, StormWay.y) * Mathf.Rad2Deg, 0);
                area.scale = room;
                var way = ps.velocityOverLifetime;
                way.enabled = true;
                way.space = ParticleSystemSimulationSpace.World;
                way.x = StormWay.x * speed;
                way.y = 0.4f;
                way.z = StormWay.y * speed;
                var noise = ps.noise;
                noise.enabled = true;
                noise.strength = speed * 0.06f;
                noise.frequency = 0.25f;
                var fade = ps.colorOverLifetime;
                fade.enabled = true;
                var gone = new Gradient();
                gone.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) }, new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.25f), new GradientAlphaKey(1f, 0.7f), new GradientAlphaKey(0f, 1f) });
                fade.color = gone;
                var look = ps.GetComponent<ParticleSystemRenderer>();
                look.sharedMaterial = skin;
                look.shadowCastingMode = ShadowCastingMode.Off;
                look.receiveShadows = false;
                return ps;
            }
            storm.grains = Blow("모래알", 700, 1.1f, 0.035f, 2.2f, Kit.Hex("F6D9A4").Alpha(0.8f), V(26f, 9f, 16f), 22f, Big.Glow("Dot", 5, 1.3f, Color.white));
            var thin = storm.grains.GetComponent<ParticleSystemRenderer>();
            thin.renderMode = ParticleSystemRenderMode.Stretch;
            thin.velocityScale = 0.035f;
            thin.lengthScale = 1f;
            storm.puffs = Blow("모래 뭉치", 40, 2.4f, 5f, 2f, Kit.Hex("D9A766").Alpha(0.16f), V(30f, 7f, 10f), 14f, Big.Glow("Smoke", 4, 1f, Color.white, 0.5f));
        }

        // 네 방향으로 이어 붙는 뭉게뭉게한 무늬
        static Texture3D StormNoise()
        {
            const int n = 48;
            var values = new float[n * n * n];
            foreach (var (cells, share, seed) in new[] { (4, 0.55f, 3), (8, 0.29f, 17), (16, 0.16f, 41) })
            {
                var dice = new System.Random(seed);
                var grid = Enumerable.Range(0, cells * cells * cells).Select(_ => (float)dice.NextDouble()).ToArray();
                float Cell(int x, int y, int z) => grid[(z % cells * cells + y % cells) * cells + x % cells];
                for (int z = 0; z < n; z++)
                    for (int y = 0; y < n; y++)
                        for (int x = 0; x < n; x++)
                        {
                            float fx = (float)x / n * cells, fy = (float)y / n * cells, fz = (float)z / n * cells;
                            int ix = (int)fx, iy = (int)fy, iz = (int)fz;
                            float Ease(float t) => t * t * (3f - 2f * t);
                            float a = Ease(fx - ix), b = Ease(fy - iy), c = Ease(fz - iz);
                            float Row(int dy, int dz) => Mathf.Lerp(Cell(ix, iy + dy, iz + dz), Cell(ix + 1, iy + dy, iz + dz), a);
                            values[(z * n + y) * n + x] += share * Mathf.Lerp(Mathf.Lerp(Row(0, 0), Row(1, 0), b), Mathf.Lerp(Row(0, 1), Row(1, 1), b), c);
                        }
            }
            float low = values.Min(), high = values.Max();
            var picture = new Texture3D(n, n, n, TextureFormat.R8, false) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear };
            picture.SetPixelData(values.Select(v => (byte)(255f * (v - low) / (high - low))).ToArray(), 0);
            picture.Apply();
            return Keep("StormNoise", picture);
        }

        // r: 폭풍이 부는 곳(사막과 그 앞바다), g: 바위 탁상 위, b: 협곡 바닥
        static Texture2D StormMap(Rect area, Vector2 temple)
        {
            const float cell = 4f;
            int w = Mathf.RoundToInt(area.width / cell), h = Mathf.RoundToInt(area.height / cell);
            var blow = new float[w * h]; var top = new float[w * h]; var deep = new float[w * h];
            var side = new Vector2(-StormWay.y, StormWay.x);
            Vector2 At(int i) => new Vector2(area.x + (i % w + 0.5f) * cell, area.y + (i / w + 0.5f) * cell);
            float left = float.MaxValue, right = float.MinValue, last = float.MinValue;
            bool Land(Vector2 p) => WorldLayout.RegionAt(p.x, p.y).key == "desert" && WorldLayout.Height(p.x, p.y) > 0.3f;
            for (int i = 0; i < blow.Length; i++)
            {
                var p = At(i);
                if (!Land(p)) continue;
                float l = Vector2.Dot(p, side), s = Vector2.Dot(p, StormWay);
                left = Mathf.Min(left, l); right = Mathf.Max(right, l); last = Mathf.Max(last, s);
            }
            var around = Enumerable.Range(0, 8).Select(k => (Vector2)(Quaternion.Euler(0, 0, k * 22.5f) * Vector3.right)).ToArray();
            for (int i = 0; i < blow.Length; i++)
            {
                var p = At(i);
                float high = WorldLayout.Height(p.x, p.y), l = Vector2.Dot(p, side), s = Vector2.Dot(p, StormWay);
                bool desert = WorldLayout.RegionAt(p.x, p.y).key == "desert", sea = high < -0.4f;
                float edge = Mathf.Min(p.x - area.xMin, area.xMax - p.x, p.y - area.yMin, area.yMax - p.y);
                if (desert || sea) blow[i] = Mathf.Clamp01((l - left + 50f) / 60f) * Mathf.Clamp01((right + 50f - l) / 60f) * Mathf.Clamp01((last + 20f - s) / 50f) * Mathf.Clamp01(edge / 30f);
                if (!desert || sea || (p - temple).magnitude < 62f) continue;
                if (high > 16.9f) { top[i] = 1f; continue; }
                float Rise(Vector2 way) { float up = high; for (float r = 6f; r <= 28f; r += 4f) up = Mathf.Max(up, WorldLayout.Height(p.x + way.x * r, p.y + way.y * r)); return up - high; }
                if (around.Any(a => Rise(a) > 6.5f && Rise(-a) > 6.5f)) deep[i] = 1f;
            }
            float[] Soft(float[] from, int times)
            {
                for (int k = 0; k < times; k++)
                {
                    var to = new float[from.Length];
                    for (int y = 0; y < h; y++)
                        for (int x = 0; x < w; x++)
                        {
                            float sum = 0f;
                            for (int dy = -1; dy <= 1; dy++) for (int dx = -1; dx <= 1; dx++) sum += from[Mathf.Clamp(y + dy, 0, h - 1) * w + Mathf.Clamp(x + dx, 0, w - 1)];
                            to[y * w + x] = sum / 9f;
                        }
                    from = to;
                }
                return from;
            }
            blow = Soft(blow, 4); top = Soft(top, 1); deep = Soft(deep, 1);
            var picture = new Texture2D(w, h, TextureFormat.RGBA32, false, true) { wrapMode = TextureWrapMode.Clamp };
            picture.SetPixels(Enumerable.Range(0, w * h).Select(i => new Color(blow[i], top[i], deep[i], 1f)).ToArray());
            picture.Apply();
            return Keep("StormMap", picture);
        }

        // ---------- 모래시계 ----------

        static void Hourglasses(Transform desert)
        {
            const float neck = 3.2f, bulb = 1.75f, wide = 1.15f;
            Vector2[] Bulb(float grow) => Enumerable.Range(0, 15).Select(i => { float t = i / 14f; return Kit.P((0.1f + (wide - 0.1f) * Mathf.Sin(Mathf.Pow(t, 0.72f) * Mathf.PI * 0.62f) / Mathf.Sin(Mathf.PI * 0.5f)) * grow, t * bulb * (grow < 1f ? 0.94f : 1f)); }).ToArray();
            var stone = Kit.Model("Hourglass Base", kit =>
            {
                kit.Use("stone").Tint("C79B66").Drum(V(0, -1.2f, 0), 2.5f, 1.5f, 8, 0.1f).Tint("D9AE78").Drum(V(0, 0.28f, 0), 2.05f, 0.34f, 8, 0.07f);
                foreach (int s in new[] { -1, 1 })
                {
                    // 틀을 양쪽에서 받치는 소라 기둥
                    kit.Use("stone").Tint("D3A873").Box(V(2.05f * s, 1.9f, 0), V(0.62f, 3.2f, 0.95f), default, 0.12f, 0.8f).Tint("E3BC88").Box(V(2.05f * s, 3.35f, 0), V(0.8f, 0.7f, 1.1f), default, 0.12f);
                    kit.Use("paint").Conch(V(2.05f * s, 3.75f, 0), 0.44f, 0.85f, 2.5f, "3FA7A0", "FFF1D2", default, 0.25f, 0.85f, 20, 22);
                    kit.Within(V(2.05f * s, 1.9f, 0.52f), 0f, () => SpiralIcon(kit, "8A5A38", 0.3f, 2.2f));
                }
                for (int i = 0; i < 7; i++) { float a = i * 51f + 14f; kit.Use("paint").Ball(Quaternion.Euler(0, a, 0) * V(0, -0.02f, 2.5f + 0.2f * (i % 3)), V(0.9f, 0.34f, 0.7f), V(0, a, 0), 12, 6, _ => Kit.Hex(i % 2 == 0 ? "E5BE84" : "DDB276")); }
            }, true);
            var frame = Kit.Model("Hourglass Frame", kit =>
            {
                foreach (int s in new[] { -1, 1 })
                {
                    kit.Use("wood").Tint("9A6238").Drum(V(0, s > 0 ? bulb : -bulb - 0.24f, 0), 1.42f, 0.24f, 28, 0.07f).Tint("C08A52").Drum(V(0, s > 0 ? bulb + 0.22f : -bulb - 0.38f, 0), 1.12f, 0.16f, 28, 0.05f);
                    kit.Use("paint").Tint("E2B04A").Ring(V(0, (bulb + 0.12f) * s, 0), 1.42f, 0.07f, default, 32, 7);
                    kit.Use("wood").Tint("8A5630").Rod(V(1.3f * s, 0, 0), V(2f * s, 0, 0), 0.17f, 0.17f, 10);
                }
                for (int i = 0; i < 4; i++) { var o = Quaternion.Euler(0, 45f + i * 90f, 0) * V(0, 0, 1.24f); kit.Use("wood").Tint("A86E40").Rod(o + V(0, -bulb, 0), o + V(0, bulb, 0), 0.085f, 0.085f, 8).Tint("E2B04A").Ball(o, 0.14f, 10, 7); }
                kit.Use("paint").Tint("E2B04A").Ring(Vector3.zero, 0.2f, 0.07f, default, 20, 7).Use("wood").Tint("8A5630").Ring(Vector3.zero, 1.27f, 0.07f, default, 32, 7);
                kit.Use("glass").Lathe(Vector3.zero, 30, Bulb(1f)).Lathe(Vector3.zero, 30, Bulb(1f), null, V(180f, 0, 0));
            }, false);
            Color Grain(float u, float v) => Color.Lerp(Kit.Hex("F2B24C"), Kit.Hex("FFD98A"), v);
            var top = Kit.Model("Hourglass Upper Sand", kit => kit.Use("lit#FFC25E").Lathe(Vector3.zero, 26, Bulb(0.9f).Append(Kit.P(0, bulb * 0.9f)).ToArray(), Grain), false);
            var pile = Kit.Model("Hourglass Lower Sand", kit => kit.Use("lit#FFC25E").Lathe(Vector3.zero, 26, new[] { Kit.P(0, 0), Kit.P(wide * 0.86f, 0), Kit.P(wide * 0.93f, 0.28f), Kit.P(wide * 0.86f, 0.55f), Kit.P(wide * 0.4f, 1.05f), Kit.P(0, 1.38f) }, Grain), false);
            var fall = Kit.Model("Hourglass Stream", kit => kit.Use("lit#FFC25E").Rod(V(0, 0.1f, 0), V(0, -bulb + 0.1f, 0), 0.045f, 0.07f, 7), false);
            foreach (var (name, x, z, face) in new[] { ("신전 모래시계", 0f, 0f, 0f), ("협곡 모래시계", -158f, 341f, 200f), ("야영지 모래시계", -64f, 231f, 260f) })
            {
                bool holy = face == 0f;
                var p = new Vector2(x, z);
                // 신전의 것은 기둥 사이 바닥에, 나머지는 모래밭에 선다
                var t = holy ? Group(name, Beside("신전 앞", desert, 785.5f, 186.5f, 266f, 3f, 1.9f), V(6.3f, 1.2f, 3.3f)) : Group(name, desert, V(x, WorldLayout.Lowest(p, 2f) + 0.45f, z), V(0, face, 0));
                if (holy) t.localScale = Vector3.one * 0.7f;
                Set(stone, t, Vector3.zero);
                var glass = Spot<Hourglass>(t, name, V(0, 0.6f, 2.4f), holy ? 2.8f : 3.4f);
                glass.before = Group("Edge", t).gameObject; // 파란 테두리를 두르지 않는다
                glass.frame = Group("Frame", t, V(0, neck, 0));
                Set(frame, glass.frame, Vector3.zero);
                glass.upper = Set(top, Group("Upper", glass.frame), Vector3.zero).parent;
                glass.lower = Set(pile, Group("Lower", glass.frame, V(0, -bulb + 0.02f, 0)), Vector3.zero).parent;
                glass.stream = Set(fall, glass.frame, Vector3.zero);
                Lamp(t, V(0, neck, 1.6f), Big.Hex("FFC25E"), 9f, 5f);
                Box(t, V(0, 2.6f, 0), V(3.6f, 5f, 2.4f));
            }
        }

        // ---------- 모래 신전 ----------

        static void BuriedTemple(Transform desert)
        {
            var t = Beside("모래 신전 문", desert, 785.5f, 186.5f, 266f, 3f, 1.9f);
            var gate = Spot<SandGate>(Group("묻힌 문", t), "묻힌 문", V(0, 1.4f, 4.6f), 4.4f, false);

            // 문을 비스듬히 덮은 모래 언덕. 바람 물결이 나 있다
            float Heap(float x, float z, float tall) { float r = Mathf.Sqrt(x * x + z * z); return tall * Mathf.Pow(Mathf.Max(0f, 1f - r), 0.72f) * (1f + 0.035f * Mathf.Sin(z * 26f + x * 5f)); }
            gate.mound = Group("Mound", t, V(0, 1.1f, 0.9f));
            Set(Kit.Model("Temple Mound", kit => kit.Use("paint").Surface(40, 22, (u, v) =>
            {
                float a = u * Mathf.PI * 2f, x = Mathf.Cos(a) * v, z = Mathf.Sin(a) * v;
                return V(x * 5.6f, Heap(x, z, 7.6f) - 0.05f, z * (z > 0 ? 5f : 1.2f));
            }, (u, v) => Color.Lerp(Kit.Hex("F0CB82"), Kit.Hex("DDB062"), Mathf.Clamp01(v * 0.8f + 0.12f * Mathf.Sin(v * 40f))), true, false, 1), false), gate.mound, Vector3.zero);
            gate.plug = Group("Plug", t, V(0, 3.4f, 1.6f)).gameObject.AddComponent<BoxCollider>();
            ((BoxCollider)gate.plug).size = V(7f, 6f, 4f);

            var dust = Group("Dust", t, V(0, 3f, 2f)).gameObject.AddComponent<ParticleSystem>();
            dust.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = dust.main;
            main.playOnAwake = false;
            main.startLifetime = 1.6f;
            main.startSpeed = 0.8f;
            main.startSize = new ParticleSystem.MinMaxCurve(1.2f, 3f);
            main.startColor = Kit.Hex("E5BE84").Alpha(0.45f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var none = dust.emission; none.enabled = false;
            var room = dust.shape; room.shapeType = ParticleSystemShapeType.Box; room.scale = V(8f, 5f, 5f);
            var way = dust.velocityOverLifetime; way.enabled = true; way.space = ParticleSystemSimulationSpace.World; way.x = StormWay.x * 9f; way.y = 1.2f; way.z = StormWay.y * 9f;
            var grow = dust.sizeOverLifetime; grow.enabled = true; grow.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.4f, 1f, 1f));
            var fade = dust.colorOverLifetime; fade.enabled = true;
            var gone = new Gradient(); gone.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) }, new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.2f), new GradientAlphaKey(0f, 1f) }); fade.color = gone;
            dust.GetComponent<ParticleSystemRenderer>().sharedMaterial = Big.Glow("Smoke", 4, 1f, Color.white, 0.5f);
            gate.dust = dust;

            // 드러나면 빛나는 문
            var door = Set(Kit.Model("Temple Gate Open", kit =>
            {
                kit.Use("glow#FFB24A").Extrude(V(0, 0, 0), Kit.ArchLine(3.5f, 5.3f), 0.06f, default, 0.01f);
                kit.Use("glow#FFF0C4").Tube(Enumerable.Range(0, 60).Select(i => { float q = i / 59f, w = q * Mathf.PI * 5f; return V(Mathf.Cos(w) * q * 1.35f, 2.7f + Mathf.Sin(w) * q * 1.35f, 0.12f); }).ToArray(), q => 0.03f + 0.06f * q, 6);
                foreach (int s in new[] { -1, 1 }) for (int i = 0; i < 3; i++) kit.Use("bright#FFD27A").Ball(V(2.1f * s, 1f + i * 1.5f, 0.3f), 0.13f, 10, 7);
            }, false, q => Lamp(q, V(0, 2.4f, 2f), Big.Hex("FFC060"), 14f, 11f)), t, V(0, 1.22f, 0.3f));
            gate.door = Spot<HouseDoor>(door, "모래 신전 안쪽 방", V(0, 0.4f, 3.6f), 3.6f);
            gate.door.before = Group("Edge", door).gameObject;
            gate.door.room = TempleRoom().GetComponent<HouseRoom>();
        }

        static GameObject TempleRoom()
        {
            var made = Room("Temple", "C79B66", kit =>
            {
                // 가운데 단과 뒤쪽 벽의 큰 달팽이 부조
                kit.Use("paint").Tint("B98B56").Drum(V(0, 0, -2.4f), 2.3f, 0.26f, 8, 0.05f).Tint("D9AE78").Drum(V(0, 0.24f, -2.4f), 1.8f, 0.24f, 8, 0.05f).Tint("E3BC88").Drum(V(0, 0.46f, -2.4f), 1.35f, 0.2f, 8, 0.05f);
                Around(kit, 180f, RoomR - 0.34f, () =>
                {
                    kit.Use("paint").Tint("B58A58").Extrude(V(0, 0.5f, -0.05f), Kit.ArchLine(4.2f, 3.9f), 0.2f, default, 0.06f);
                    kit.Within(V(0.25f, 2.75f, 0.2f), 0f, () => SpiralIcon(kit, "F6C566", 1f, 2.8f));
                    kit.Use("paint").Tint("F6C566").Tube(new[] { V(1.25f, 1.78f, 0.2f), V(0f, 1.62f, 0.2f), V(-1.2f, 1.7f, 0.2f), V(-1.62f, 2.2f, 0.2f), V(-1.5f, 2.75f, 0.2f) }, q => 0.1f, 7).Rod(V(-1.5f, 2.7f, 0.2f), V(-1.75f, 3.15f, 0.2f), 0.05f, 0.05f, 6).Rod(V(-1.5f, 2.7f, 0.2f), V(-1.3f, 3.15f, 0.2f), 0.05f, 0.05f, 6);
                });
                foreach (int s in new[] { -1, 1 })
                {
                    Brazier(kit, V(3.3f * s, 0, -2.9f), 1.1f);
                    // 벽의 사자코에서 흘러내리는 모래와 쌓인 더미
                    kit.Within(Quaternion.Euler(0, 98f * s, 0) * V(0, 0, RoomR - 0.5f), 98f * s + 180f, () =>
                    {
                        kit.Use("paint").Tint("B98B56").Box(V(0, 3.3f, 0.1f), V(1.1f, 0.8f, 0.9f), default, 0.1f).Use("paint").Tint("6B4726").Ball(V(0, 3.2f, 0.56f), V(0.3f, 0.22f, 0.12f), default, 12, 7);
                        kit.Use("lit#F2C27A").Tube(new[] { V(0, 3.2f, 0.5f), V(0, 3f, 0.85f), V(0, 2f, 0.98f), V(0, 0.8f, 1f) }, q => Mathf.Lerp(0.13f, 0.2f, q), 9);
                        kit.Use("paint").Lathe(V(0, 0, 0.95f), 26, new[] { Kit.P(1.55f, -0.02f), Kit.P(1.1f, 0.24f), Kit.P(0.55f, 0.68f), Kit.P(0.18f, 0.98f), Kit.P(0, 1.03f) }, (u, v) => Color.Lerp(Kit.Hex("C99A5E"), Kit.Hex("F2D29A"), v));
                    });
                    // 줄지어 선 항아리
                    for (int i = 0; i < 2; i++) kit.Use("paint").Tint(i == 0 ? "C0673C" : "D98F4E").Lathe(Quaternion.Euler(0, (52f + i * 13f) * s, 0) * V(0, 0, RoomR - 1f), 20, new[] { Kit.P(0, 0), Kit.P(0.26f, 0), Kit.P(0.46f, 0.36f), Kit.P(0.42f, 0.74f), Kit.P(0.2f, 0.92f), Kit.P(0.27f, 1.06f), Kit.P(0.2f, 1.04f), Kit.P(0, 0.8f) });
                }
            }, t =>
            {
                var chest = Group("모래 신전 보물", t, V(0, 0.66f, -2.4f));
                var gift = chest.gameObject.AddComponent<CharmChest>();
                gift.kind = LandmarkKind.Chest;
                gift.title = gift.key = "모래 신전 안쪽 방 보물";
                gift.point = Group("Step", chest, V(0, 0, 1.8f));
                gift.reach = 2.5f;
                gift.onMap = false;
                gift.gifts = Costs((Mat.Glow, 10), (Mat.Stone, 10));
                gift.strongNets = 3;
                gift.before = Set(ChestModel("ChestClosed"), chest, Vector3.zero).gameObject;
                gift.after = Set(ChestModel("ChestOpen"), chest, Vector3.zero).gameObject;
                gift.after.SetActive(false);
                Box(t, V(0, 0.8f, -2.4f), V(1.8f, 1.5f, 1.4f));
                Box(t, V(0, 0.15f, -2.4f), V(3.5f, 0.9f, 3.5f), 45f);
                foreach (int s in new[] { -1, 1 })
                {
                    Box(t, V(3.3f * s, 0.9f, -2.9f), V(1f, 1.8f, 1f));
                    Solid(t, 98f * s, RoomR - 1.3f, 1.6f, 1f, 1.4f);
                    Lamp(t, V(3f * s, 2f, -2.2f), Big.Hex("FF9E4A"), 7f, 7f);
                }
                Sparks(t, V(0, 2.4f, 0), V(9, 4f, 9), Kit.Hex("FFDFA0"), 12f, 0.09f, 0.12f, 6f);
            }, TempleShell, "FFD9A8");
            var room = made.GetComponent<HouseRoom>();
            room.light_ = new Color(1f, 0.9f, 0.76f);
            room.brightness = 0.75f;
            room.above = new Color(0.4f, 0.35f, 0.32f);
            room.around = new Color(0.36f, 0.29f, 0.25f);
            room.below = new Color(0.24f, 0.18f, 0.14f);
            EditorUtility.SetDirty(made);
            return made;
        }

        // 큰 돌을 쌓은 둥근 방
        static void TempleShell(Kit kit)
        {
            string[] tones = { "D3A873", "C99F68", "DDB57F" };
            kit.Use("paint").Tint("B98B56").Drum(V(0, -0.34f, 0), RoomR + 0.2f, 0.34f, 60, 0.02f);
            for (int i = 0; i < 26; i++) { float a = i * 2.4f, r = 5.4f * Mathf.Sqrt((i + 0.5f) / 26f); kit.Tint(tones[i % 3]).Drum(V(Mathf.Sin(a) * r, -0.04f, Mathf.Cos(a) * r), 0.62f, 0.06f, 6, 0.02f); }
            for (int row = 0; row < 6; row++)
                for (int i = 0; i < 20; i++)
                {
                    float a = i * 18f + (row % 2) * 9f;
                    if (row < 4 && Mathf.Abs(Mathf.DeltaAngle(a, 0f)) < 12f) continue;
                    kit.Within(Quaternion.Euler(0, a, 0) * V(0, 0, RoomR + 0.28f), a, () => kit.Use("paint").Tint(tones[(i * 5 + row * 7) % 3], 0.8f + 0.05f * row).Box(V(0, (row + 0.5f) * (RoomH + 0.1f) / 6f, 0), V(2.12f, (RoomH + 0.1f) / 6f - 0.03f, 0.7f), default, 0.06f));
                }
            kit.Use("paint").Tint("8A6238").Surface(60, 2, (u, v) => { float a = u * Mathf.PI * 2f; return V(Mathf.Sin(a) * (RoomR + 0.12f), v * (RoomH + 0.1f), Mathf.Cos(a) * (RoomR + 0.12f)); }, (u, v) => Kit.Hex("7A5632"), true, false, 1);
            for (int i = 0; i < 8; i++) kit.Within(Vector3.zero, 22.5f + i * 45f, () => kit.Use("paint").Tint("E3BC88").Drum(V(0, 0, RoomR - 0.3f), 0.42f, RoomH, 14, 0.06f, 0.36f).Tint("B98B56").Box(V(0, 0.22f, RoomR - 0.3f), V(1.1f, 0.44f, 1.1f), default, 0.07f).Box(V(0, RoomH - 0.2f, RoomR - 0.3f), V(1.1f, 0.4f, 1.1f), default, 0.07f));
            kit.Use("paint").Tint("C0673C").Ring(V(0, RoomH - 0.62f, 0), RoomR - 0.02f, 0.09f, default, 60, 6).Tint("3F8F8A").Ring(V(0, RoomH - 0.86f, 0), RoomR - 0.02f, 0.06f, default, 60, 6);
            kit.Use("paint").Tint("B98B56").Ring(V(0, RoomH, 0), RoomR - 0.05f, 0.24f, default, 60, 8);
            kit.Surface(72, 8, (u, v) => { float a = u * Mathf.PI * 2f, r = RoomR * Mathf.Cos(v * Mathf.PI / 2f); return V(Mathf.Sin(a) * r, RoomH + 2.6f * Mathf.Sin(v * Mathf.PI / 2f), Mathf.Cos(a) * r); }, (u, v) => Color.Lerp(Kit.Hex("C99F68"), Kit.Hex("5E4026"), v), true, false, 1);
            kit.Within(V(0, 0, RoomR + 0.02f), 180f, () =>
            {
                kit.Use("paint").Tint("E3BC88").Extrude(V(0, 0, 0f), Kit.ArchLine(2.8f, 3.3f), 0.36f, default, 0.07f);
                kit.Use("glow#FFB24A").Extrude(V(0, 0.02f, 0.32f), Kit.ArchLine(2f, 2.8f), 0.08f, default, 0.02f);
            });
        }

        // ---------- 거대 껍데기 결투장 ----------

        static void ShellDungeon(Transform desert)
        {
            var p = P(692, 458);
            var t = Group("거대 껍데기 안쪽", desert, V(p.x, WorldLayout.Height(p.x, p.y), p.y), V(0, Yaw(692, 458, 660, 447), 0));
            // 껍데기 굴 끝에 이미 있는 나선 바로 앞
            var at = Group("나선 봉인", t, V(0, 5.2f, 12.1f));
            var spiral = Group("Spiral", at);
            Set(Kit.Model("Shell Seal", kit =>
            {
                kit.Use("paint").Tint("160B18").Drum(V(0, 0, 0), 0.01f, 0.01f, 6, 0f);
                kit.Extrude(V(0, 0, -0.1f), Kit.Disc(9.6f, 48), 0.12f, default, 0.01f);
                for (int arm = 0; arm < 3; arm++) kit.Use("bright#B06CFF").Tube(Enumerable.Range(0, 60).Select(i => { float q = i / 59f, a = arm * 2.094f + q * 1.5f * Mathf.PI * 2f; return V(Mathf.Cos(a), Mathf.Sin(a), 0) * Mathf.Lerp(0.4f, 7f, q) + V(0, 0, 0.12f); }).ToArray(), q => 0.07f + 0.24f * Mathf.Sin(q * Mathf.PI), 7);
                kit.Use("bright#E6CCFF").Ball(V(0, 0, 0.1f), V(0.55f, 0.55f, 0.2f), default, 18, 10).Ring(V(0, 0, 0.1f), 7.3f, 0.14f, V(90, 0, 0), 56, 7);
                for (int i = 0; i < 9; i++) { float a = i * 40f * Mathf.Deg2Rad; kit.Ball(V(Mathf.Cos(a), Mathf.Sin(a), 0.02f) * 7.3f + V(0, 0, 0.12f), V(0.3f, 0.3f, 0.14f), default, 12, 7); }
            }, false), spiral, Vector3.zero);
            var seal = Spot<ShellSeal>(at, "거대 껍데기 결투장", V(0, -4.6f, 3f), 4.4f);
            seal.before = Group("Edge", at).gameObject;
            seal.spiral = spiral;
            seal.room = ArenaRoom().GetComponent<HouseRoom>();
            Box(at, V(0, 0, -0.6f), V(19f, 14f, 0.6f));
        }

        static GameObject ArenaRoom() => Big.Prefab("Room Shell Arena", t =>
        {
            const float R = 17f, H = 7.5f;
            var room = t.gameObject.AddComponent<HouseRoom>();
            room.arrive = Group("Arrive", t, V(0, 0.05f, R - 9.5f)); // 뒤에 카메라가 설 자리를 둔다
            room.exit = Group("Exit", t, V(0, 0.2f, R - 2.4f));
            room.cameraDistance = 8f;
            room.light_ = new Color(1f, 0.86f, 0.78f);
            room.brightness = 0.85f;
            room.above = new Color(0.46f, 0.36f, 0.42f);
            room.around = new Color(0.42f, 0.29f, 0.32f);
            room.below = new Color(0.27f, 0.17f, 0.19f);

            float[] turns = { 60f, 108f, 180f, 252f, 300f };
            var walls = new Kit();
            // 껍데기 안쪽처럼 결이 나며 위로 감겨 올라가는 벽과 지붕
            Vector3 Skin(float u, float v)
            {
                float a = u * Mathf.PI * 2f, up = v < 0.45f ? v / 0.45f : 1f, dome = v < 0.45f ? 0f : (v - 0.45f) / 0.55f;
                float r = Mathf.Lerp(R, 1.5f, 1f - Mathf.Sqrt(Mathf.Max(0f, 1f - dome * dome))) * (1f + 0.03f * Mathf.Sin(up * Mathf.PI));
                float rib = Mathf.Pow(Mathf.Abs(Mathf.Sin(u * Mathf.PI * 34f + dome * 9f)), 0.6f);
                return V(Mathf.Sin(a) * (r - 0.35f * rib), up * H + dome * 7f, Mathf.Cos(a) * (r - 0.35f * rib));
            }
            walls.Use("shell").Surface(200, 30, Skin, (u, v) =>
            {
                float band = Mathf.Repeat(u * 2f + v * 2.6f, 1f);
                var tone = Color.Lerp(Kit.Hex("FFE9D8"), Kit.Hex("F2AE94"), Mathf.Clamp01(v * 1.2f));
                tone = Color.Lerp(tone, Kit.Hex("B4583F"), Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((0.16f - Mathf.Abs(band - 0.5f)) * 14f)) * 0.75f);
                return tone * Mathf.Lerp(0.86f, 1.04f, Mathf.Pow(Mathf.Abs(Mathf.Sin(u * Mathf.PI * 34f)), 0.6f));
            }, true, false, 1);
            walls.Put("Shell Arena Walls", Group("Walls", t), false, false);

            var kit = new Kit();
            // 모래 바닥에 새긴 큰 나선
            kit.Use("paint").Surface(72, 20, (u, v) => { float a = u * Mathf.PI * 2f; return V(Mathf.Sin(a) * v * (R + 0.3f), 0.02f * Mathf.Sin(v * 60f + u * 12f) * (v > 0.02f ? 1f : 0f), Mathf.Cos(a) * v * (R + 0.3f)); }, (u, v) => Color.Lerp(Kit.Hex("F0D3A2"), Kit.Hex("D3A56E"), v) * (0.97f + 0.03f * Mathf.Sin(v * 60f + u * 12f)), true, false, 1);
            kit.Use("stone").Tint("B06A52").Tube(Enumerable.Range(0, 150).Select(i => { float q = i / 149f, a = q * 3f * Mathf.PI * 2f; return V(Mathf.Cos(a) * Mathf.Lerp(1.6f, 12.5f, q), 0f, Mathf.Sin(a) * Mathf.Lerp(1.6f, 12.5f, q)); }).ToArray(), q => Mathf.Lerp(0.1f, 0.2f, q), 7);
            kit.Use("paint").Lathe(Vector3.zero, 60, new[] { Kit.P(R + 0.3f, 0.95f), Kit.P(R - 0.7f, 0.42f), Kit.P(R - 1.7f, 0.1f), Kit.P(R - 2.6f, 0f) }, (u, v) => Color.Lerp(Kit.Hex("F0CB82"), Kit.Hex("DDB276"), v));
            foreach (float a in turns)
                kit.Within(Quaternion.Euler(0, a, 0) * V(0, 0, R - 0.55f), a + 180f, () =>
                {
                    kit.Use("shell").Tint("FFF1E2").Ring(V(0, 1.7f, 0), 2.1f, 0.42f, V(90f, 0, 0), 32, 9).Use("paint").Tint("2A1426").Extrude(V(0, 1.7f, -0.12f), Kit.Disc(2f, 32), 0.1f, default, 0.01f);
                    foreach (int s in new[] { -1, 1 }) kit.Use("paint").Conch(V(2.75f * s, 0.05f, 0.5f), 0.6f, 1.5f, 2.6f, "7CC7C0", "FFF1E2", V(0, 0, -10f * s), 0.25f, 0.85f, 22, 26);
                });
            for (int i = 0; i < 4; i++)
            {
                // 몸을 숨길 수 있는 껍데기 기둥
                var o = Quaternion.Euler(0, 45f + i * 90f, 0) * V(0, 0, 9f);
                kit.Use("paint").Conch(o + V(0, -0.4f, 0), 1.25f, 3.1f, 3f, i % 2 == 0 ? "3FA7A0" : "8E6BC8", "FFF1E2", V(0, i * 70f, (i % 2 * 2 - 1) * 6f), 0.22f, 0.86f, 30, 40);
            }
            kit.Within(V(0, 0, R - 0.5f), 180f, () =>
            {
                kit.Use("shell").Tint("FFF1E2").Extrude(V(0, 0, 0f), Kit.ArchLine(3.6f, 4.2f), 0.6f, default, 0.1f);
                kit.Use("glow#FFD27B").Extrude(V(0, 0.02f, 0.56f), Kit.ArchLine(2.6f, 3.6f), 0.08f, default, 0.02f);
            });
            // 꼭대기로 들어오는 빛
            kit.Use("glow#FFF3D6").Drum(V(0, H + 6.95f, 0), 1.7f, 0.05f, 30, 0f);
            for (int i = 0; i < 10; i++) { float a = i * 36f + 18f; kit.Use("bright#FFB86A").Ball(Quaternion.Euler(0, a, 0) * V(0, 5.6f, R - 1f), 0.24f, 12, 8); }
            kit.Put("Shell Arena", Group("Things", t));

            Box(t, V(0, -0.5f, 0), V(R * 2f + 4f, 1f, R * 2f + 4f));
            for (int i = 0; i < 32; i++) { float a = i * 11.25f; var o = Quaternion.Euler(0, a, 0) * V(0, 0, R - 0.8f); Box(t, o + V(0, 5f, 0), V(3.6f, 10f, 1f), a); Box(t, Quaternion.Euler(0, a, 0) * V(0, 0, R - 3f) + V(0, H + 4.2f, 0), V(3.4f, 0.6f, 8f), a); }
            for (int i = 0; i < 4; i++) Box(t, Quaternion.Euler(0, 45f + i * 90f, 0) * V(0, 0, 9f) + V(0, 1.4f, 0), V(1.9f, 2.8f, 1.9f), 45f);
            Lamp(t, V(0, 7f, 0), Big.Hex("FFE2C0"), 26f, 14f);
            foreach (float a in new[] { 90f, 210f, 330f }) Lamp(t, Quaternion.Euler(0, a, 0) * V(0, 4.5f, 12f), Big.Hex("FFB07A"), 15f, 9f);
            Sparks(t, V(0, 4f, 0), V(24, 7f, 24), Kit.Hex("FFE6C2"), 14f, 0.11f, 0.14f, 7f);

            var arena = t.gameObject.AddComponent<ShellArena>();
            var glow = Kit.Model("Shell Hole Glow", q => q.Use("bright#FF7A4A").Extrude(V(0, 0, 0), Kit.Disc(1.85f, 30), 0.05f, default, 0.01f).Use("bright#FFE0A0").Ring(V(0, 0, 0.05f), 1.35f, 0.09f, V(90f, 0, 0), 28, 7), false, q => Lamp(q, V(0, 0, 1.6f), Big.Hex("FF8A50"), 8f, 9f));
            arena.holes = turns.Select((a, i) => Group("Hole " + (i + 1), t, Quaternion.Euler(0, a, 0) * V(0, 0.05f, R - 4.4f))).ToArray();
            arena.glows = turns.Select(a => { var g = Group("Glow", t, Quaternion.Euler(0, a, 0) * V(0, 0, R - 0.62f) + V(0, 1.7f, 0), V(0, a + 180f, 0)); Set(glow, g, Vector3.zero); return g.gameObject; }).ToArray();
            arena.waves = new[]
            {
                new ShellArena.Wave { species = new[] { Species("Ground"), Species("Jam") }, count = 3, level = 45 },
                new ShellArena.Wave { species = new[] { Species("Fire"), Species("Fossil") }, count = 4, level = 47 },
                new ShellArena.Wave { species = new[] { Species("Fossil") }, count = 2, level = 49, chief = Species("Sun"), chiefName = "껍데기 지킴이", chiefLevel = 52 }
            };
            arena.again = Costs((Mat.Glow, 3), (Mat.Stone, 6), (Mat.Honey, 3));

            var chest = Group("껍데기 결투장 보물", t);
            var gift = chest.gameObject.AddComponent<Treasure>();
            gift.kind = LandmarkKind.Chest;
            gift.title = gift.key = "껍데기 결투장 보물";
            gift.point = Group("Step", chest, V(0, 0, 0.4f));
            gift.reach = 2.8f;
            gift.onMap = false;
            gift.gifts = Costs((Mat.Glow, 12), (Mat.Pearl, 8), (Mat.Honey, 8));
            gift.strongNets = 5;
            gift.before = Set(ChestModel("ChestClosed"), chest, Vector3.zero, 1.3f).gameObject;
            gift.after = Set(ChestModel("ChestOpen"), chest, Vector3.zero, 1.3f).gameObject;
            gift.after.SetActive(false);
            Lamp(chest, V(0, 2.4f, 0), Big.Hex("FFE08A"), 9f, 9f);
            arena.chest = gift;
        });

        // ---------- 잠든 사막달팽이 ----------

        static void Sleepers(Transform desert)
        {
            var body = Kit.Model("Desert Elder", kit =>
            {
                Color skin = Kit.Hex("E9C48E"), belly = Kit.Hex("FBE6C2");
                Color Hide(Vector3 n) => Color.Lerp(belly, skin, Mathf.Clamp01(n.y * 1.4f + 0.5f));
                // 넓은 발과 뒤로 뾰족한 꼬리
                kit.Use("paint").Surface(30, 26, (u, v) =>
                {
                    float a = u * Mathf.PI * 2f, along = v * 2f - 1f, fat = Mathf.Pow(Mathf.Max(0f, 1f - along * along), 0.55f) * (along < 0f ? Mathf.Lerp(1f, 0.55f, -along) : 1f);
                    float wave = 1f + 0.05f * Mathf.Sin(along * 16f) * Mathf.Clamp01(-Mathf.Sin(a) + 0.4f);
                    return V(Mathf.Cos(a) * 2.15f * fat * wave, 0.62f + Mathf.Sin(a) * (Mathf.Sin(a) > 0f ? 0.95f : 0.62f) * fat, along * 4.7f - 0.2f);
                }, (u, v) => Hide(V(0, Mathf.Sin(u * Mathf.PI * 2f), 0)), true, false, 1);
                kit.Tube(Smooth(new[] { V(0, 0.9f, 2.6f), V(0, 1.6f, 3.9f), V(0, 2.7f, 4.7f), V(0, 3.5f, 5.1f) }, 0.4f).ToArray(), q => Mathf.Lerp(1.25f, 0.95f, q), 20, (u, v) => Color.Lerp(skin, belly, 0.15f + 0.1f * Mathf.Sin(v * 30f)));
                kit.Ball(V(0, 3.7f, 5.35f), V(1.12f, 1f, 1.2f), default, 24, 15, Hide);
                foreach (int s in new[] { -1, 1 })
                {
                    kit.Tint("E9C48E").Tube(Smooth(new[] { V(0.5f * s, 4.3f, 5.3f), V(0.78f * s, 5f, 5.55f), V(0.95f * s, 5.7f, 5.6f) }, 0.25f).ToArray(), q => Mathf.Lerp(0.26f, 0.2f, q), 11);
                    kit.Tint("F2A07A").Ball(V(0.78f * s, 3.35f, 6.15f), V(0.26f, 0.17f, 0.12f), V(0, 32f * s, 0), 12, 7);
                    kit.Tint("E9C48E").Rod(V(0.42f * s, 3.1f, 6.2f), V(0.62f * s, 2.72f, 6.75f), 0.13f, 0.08f, 9);
                }
                kit.Tint("8A5A3A").Tube(Enumerable.Range(0, 9).Select(i => { float a = Mathf.PI * (1.2f + 0.6f * i / 8f); return V(Mathf.Cos(a) * 0.42f, 3.62f + Mathf.Sin(a) * 0.32f, 6.5f - 0.1f * Mathf.Abs(i - 4) / 4f); }).ToArray(), q => 0.045f, 6);
                // 옆으로 말린 청록빛 껍데기
                const float R0 = 2.5f, grow = 1.95f, fat = 0.44f, turns = 2.7f;
                var hub = V(0, 3.35f, -0.7f);
                Vector3 Skin(float u, float v)
                {
                    float a = v * turns * Mathf.PI * 2f, far = R0 * Mathf.Pow(grow, -a / (Mathf.PI * 2f)), b = u * Mathf.PI * 2f;
                    var out_ = V(0, -Mathf.Cos(a), -Mathf.Sin(a));
                    float r = far * fat * (1f + 0.035f * Mathf.Pow(Mathf.Abs(Mathf.Sin(a * 11f)), 0.7f)), wide = Mathf.Lerp(1.3f, 2.1f, Mathf.Clamp01(a / 11f));
                    return hub + out_ * (far + Mathf.Sin(b) * r) + V(Mathf.Cos(b) * r * wide, 0, 0);
                }
                kit.Use("paint").Surface(36, 190, Skin, (u, v) =>
                {
                    float k = Mathf.Sin(u * Mathf.PI * 2f), band = Mathf.Abs(Mathf.Repeat(v * turns * 7f, 1f) - 0.5f) * 2f;
                    var tone = Color.Lerp(Kit.Hex("2F8F92"), Kit.Hex("56C2B4"), Mathf.Clamp01(k * 0.6f + 0.4f));
                    tone = Color.Lerp(tone, Kit.Hex("FFF3D6"), Mathf.Clamp01((band - 0.62f) * 7f) * 0.92f);
                    return Color.Lerp(tone, Kit.Hex("1D4F5E"), Mathf.Clamp01((-0.5f - k) * 4f) * 0.8f);
                }, true, false, 1);
                kit.Tint("FFF3D6").Ring(Vector3.Lerp(Skin(0.25f, 0f), Skin(0.75f, 0f), 0.5f), R0 * fat * 1.12f, 0.17f, V(90f, 0, 0), 36, 8, 1f);
                // 등에 자란 선인장과 꽃
                foreach (var (v, r) in new[] { (0.135f, 0.42f), (0.18f, 0.5f), (0.222f, 0.36f) })
                {
                    var root = Skin(0.25f, v); var up = (root - hub).normalized;
                    kit.Within(root - up * 0.1f, V(Mathf.Atan2(up.z, up.y) * Mathf.Rad2Deg, 0, 0), Vector3.one, () =>
                    {
                        kit.Use("paint").Ball(V(0, r * 0.9f, 0), V(r, r * 1.3f, r), default, 14, 10, n => Color.Lerp(Kit.Hex("4C8048"), Kit.Hex("9CCB74"), Mathf.Pow(Mathf.Abs(Mathf.Sin(Mathf.Atan2(n.x, n.z) * 5f)), 0.7f)));
                        for (int i = 0; i < 5; i++) kit.Tint("FF7FA0").Ball(V(0, r * 2.2f, 0) + Quaternion.Euler(0, i * 72f, 0) * V(0, 0, r * 0.32f), V(r * 0.24f, r * 0.12f, r * 0.32f), V(-20f, i * 72f, 0), 9, 5);
                        kit.Tint("FFE08A").Ball(V(0, r * 2.3f, 0), r * 0.18f, 9, 6);
                    });
                }
            }, false);
            var shut = Kit.Model("Desert Elder Asleep", kit => { foreach (int s in new[] { -1, 1 }) kit.Use("paint").Tint("E9C48E").Ball(V(0.97f * s, 5.85f, 5.62f), 0.36f, 14, 9).Tint("7A4E34").Tube(Enumerable.Range(0, 7).Select(i => { float a = Mathf.PI * (1.15f + 0.7f * i / 6f); return V(0.97f * s + Mathf.Cos(a) * 0.24f, 5.95f + Mathf.Sin(a) * 0.16f, 5.95f); }).ToArray(), q => 0.04f, 6); }, false);
            var awake = Kit.Model("Desert Elder Awake", kit => { foreach (int s in new[] { -1, 1 }) kit.Use("paint").Tint("FFFFFF").Ball(V(0.97f * s, 5.88f, 5.62f), 0.4f, 16, 10).Tint("2A1C22").Ball(V(0.97f * s, 5.88f, 5.88f), V(0.24f, 0.28f, 0.17f), default, 14, 9).Tint("FFFFFF").Ball(V(1.05f * s - 0.02f, 6f, 6.03f), 0.075f, 8, 6); }, false);
            var heap = Kit.Model("Desert Elder Sand", kit =>
            {
                float Tall(float r) => 1.5f * Mathf.Exp(-Mathf.Pow((r - 2.6f) / 1.5f, 2f)) + (r < 2.6f ? 0.4f : 0f) * (1f - r / 2.6f);
                kit.Use("paint").Surface(54, 20, (u, v) => { float a = u * Mathf.PI * 2f, r = v * 6.6f; return V(Mathf.Cos(a) * r, Tall(r) * (0.85f + 0.25f * Mathf.Sin(a * 2f + 1f)) + 0.03f * Mathf.Sin(r * 9f) - (v > 0.98f ? 0.5f : 0f), Mathf.Sin(a) * r); }, (u, v) => Color.Lerp(Kit.Hex("F0CB82"), Kit.Hex("DDB062"), v), true, false, 1);
            }, false);

            var spots = new[] { ("서쪽 모래밭 껍데기", -137f, 354f, 30f), ("협곡 길목 껍데기", -47f, 409f, 160f), ("북쪽 모래밭 껍데기", 92f, 519f, 250f) };
            var gifts = new[] { Costs((Mat.Water, 8), (Mat.Honey, 6)), Costs((Mat.Pearl, 6), (Mat.Stone, 10)), Costs((Mat.Glow, 8), (Mat.Fiber, 10)) };
            for (int i = 0; i < spots.Length; i++)
            {
                var (title, x, z, yaw) = spots[i];
                var t = Group(title, desert, WorldLayout.OnGround(new Vector2(x, z)));
                var sleeper = Spot<DesertSleeper>(t, title, V(0, 0.6f, 0), 5.4f);
                sleeper.before = Group("Edge", t).gameObject;
                sleeper.body = Group("Body", t, Vector3.zero, V(0, yaw, 0));
                Set(body, sleeper.body, Vector3.zero);
                sleeper.closedEyes = Set(shut, sleeper.body, Vector3.zero).gameObject;
                sleeper.openEyes = Set(awake, sleeper.body, Vector3.zero).gameObject;
                sleeper.openEyes.SetActive(false);
                sleeper.sand = Set(heap, t, V(0, -0.15f, 0));
                sleeper.gifts = gifts[i];
                sleeper.egg = Species("Sun");
                var hard = sleeper.body.gameObject.AddComponent<SphereCollider>(); hard.center = V(0, 2.4f, -0.6f); hard.radius = 2.8f;
                var front = sleeper.body.gameObject.AddComponent<CapsuleCollider>(); front.center = V(0, 1.6f, 3.6f); front.radius = 1.2f; front.height = 4.6f;
                var firm = sleeper.body.gameObject.AddComponent<Rigidbody>(); firm.isKinematic = true;

                var puff = Group("Puff", t, V(0, 1.7f, 0)).gameObject.AddComponent<ParticleSystem>();
                puff.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                var main = puff.main; main.playOnAwake = false; main.startLifetime = 1.5f; main.startSpeed = 1.6f; main.startSize = new ParticleSystem.MinMaxCurve(0.7f, 1.7f); main.startColor = Kit.Hex("E8C48C").Alpha(0.5f); main.gravityModifier = 0.12f;
                var none = puff.emission; none.enabled = false;
                var ring = puff.shape; ring.shapeType = ParticleSystemShapeType.Circle; ring.radius = 2.6f; ring.rotation = V(-90f, 0, 0);
                var fade = puff.colorOverLifetime; fade.enabled = true; var gone = new Gradient(); gone.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) }, new[] { new GradientAlphaKey(0.9f, 0f), new GradientAlphaKey(0f, 1f) }); fade.color = gone;
                var grow = puff.sizeOverLifetime; grow.enabled = true; grow.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.4f, 1f, 1.2f));
                puff.GetComponent<ParticleSystemRenderer>().sharedMaterial = Big.Glow("Smoke", 4, 1f, Color.white, 0.5f);
                sleeper.puff = puff;
            }
        }
    }
}
