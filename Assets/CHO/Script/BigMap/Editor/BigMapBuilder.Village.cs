using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using static TinyWorld.TinyWorldAssets;
using M = TinyWorld.PlaceholderModels;
using Object = UnityEngine.Object;

namespace TinyWorld
{
    // 버섯마을과 여러 마을이 함께 쓰는 물건
    static partial class BigMapBuilder
    {
        static Transform Set(GameObject prefab, Transform parent, Vector3 at, float scale = 1f, float yaw = 0f)
        {
            var t = ((GameObject)PrefabUtility.InstantiatePrefab(prefab, parent)).transform;
            t.localPosition = at;
            t.localRotation = Quaternion.Euler(0f, yaw, 0f);
            t.localScale = Vector3.one * scale;
            return t;
        }

        // 기획 좌표를 root 기준 자리로. reach 안에서 가장 낮은 땅에 맞춘다
        static Vector3 Spot(Transform root, float px, float py, float reach = 0.5f, float lift = 0f)
        {
            var p = P(px, py);
            return root.InverseTransformPoint(V(p.x, WorldLayout.Lowest(p, reach) + lift, p.y));
        }

        static float Toward(Vector3 from, Vector3 to) => Mathf.Atan2(to.x - from.x, to.z - from.z) * Mathf.Rad2Deg;

        static Transform Village(string name, float px, float py, float ground)
        {
            var p = P(px, py);
            return Group(name, places, V(p.x, ground, p.y));
        }

        // ---------- 함께 쓰는 물건 ----------

        static void Door(Kit kit, Vector3 at, float width, float height, string leaf = "8A5A36", string frame = "5E3C26", bool window = true)
        {
            kit.Use("wood").Tint(frame).Extrude(at + V(0, 0, -0.25f), Kit.ArchLine(width + 0.42f, height + 0.24f), 0.42f, default, 0.06f);
            kit.Tint(leaf).Extrude(at + V(0, 0.02f, 0.02f), Kit.ArchLine(width, height), 0.2f, default, 0.04f);
            kit.Use("paint").Tint(frame);
            foreach (float x in new[] { -0.25f, 0f, 0.25f }) kit.Box(at + V(x * width, height * 0.44f, 0.215f), V(0.035f, height * 0.84f, 0.02f), default, 0f);
            foreach (float y in new[] { 0.2f, 0.62f }) kit.Box(at + V(0, height * y, 0.225f), V(width * 0.9f, 0.1f, 0.03f), default, 0.01f);
            kit.Tint("F2C14E").Ball(at + V(width * 0.34f, height * 0.44f, 0.28f), 0.075f, 10, 6);
            if (!window) return;
            kit.Tint(frame).Ring(at + V(0, height * 0.76f, 0.23f), width * 0.17f, 0.045f, V(90, 0, 0), 16, 6);
            kit.Use("glow#FFC94A").Extrude(at + V(0, height * 0.76f, 0.18f), Kit.Disc(width * 0.17f, 14), 0.05f, default, 0.01f);
        }

        static void RoundWindow(Kit kit, Vector3 at, float radius, float yaw, string frame = "7A4E30", string glow = "FFC94A", bool flowers = false, int seed = 1) => kit.Within(at, yaw, () =>
        {
            kit.Use("wood").Tint(frame).Ring(V(0, 0, 0.02f), radius, radius * 0.17f, V(90, 0, 0), 20, 7);
            kit.Use("glow#" + glow).Extrude(V(0, 0, -0.12f), Kit.Disc(radius, 18), 0.12f, default, 0.01f);
            kit.Use("paint").Tint(frame);
            kit.Box(V(0, 0, 0.03f), V(radius * 0.13f, radius * 1.9f, 0.05f), default, 0.01f);
            kit.Box(V(0, 0, 0.03f), V(radius * 1.9f, radius * 0.13f, 0.05f), default, 0.01f);
            if (!flowers) return;
            kit.Use("wood").Tint("A87449").Box(V(0, -radius * 1.32f, 0.2f), V(radius * 2f, 0.26f, 0.34f));
            var random = new System.Random(seed);
            string[] petals = { "FF8FB0", "FFD35C", "FFFFFF", "C79BFF", "FF7A5C" };
            for (int i = 0; i < 6; i++)
            {
                float x = Mathf.Lerp(-radius * 0.84f, radius * 0.84f, i / 5f);
                kit.Use("paint").Tint("5FA24C").Ball(V(x, -radius * 1.12f, 0.22f), V(0.14f, 0.11f, 0.14f), default, 8, 5);
                kit.Tint(petals[random.Next(petals.Length)]).Ball(V(x + 0.02f, -radius * 1.0f + (i % 2) * 0.06f, 0.26f), 0.085f, 8, 5);
            }
        });

        static GameObject LampPost(string name = "Lamp Post", string post = "6E5A72", string glow = "FFC03A", float height = 3.1f) => Kit.Model(name, kit =>
        {
            kit.Use("stone").Tint("A79FA8").Drum(V(0, -0.35f, 0), 0.34f, 0.55f, 12, 0.06f, 0.26f);
            kit.Use("paint").Tint(post).Rod(V(0, 0.1f, 0), V(0, height, 0), 0.1f, 0.075f, 9);
            kit.Ring(V(0, height * 0.36f, 0), 0.09f, 0.045f, default, 12, 6).Ring(V(0, height, 0), 0.12f, 0.05f, default, 12, 6);
            kit.Use("glow#" + glow).Ball(V(0, height + 0.36f, 0), V(0.36f, 0.4f, 0.36f), default, 14, 9);
            kit.Use("paint").Tint(post).Lathe(V(0, height + 0.68f, 0), 12, new[] { Kit.P(0, 0), Kit.P(0.2f, 0), Kit.P(0.22f, 0.04f), Kit.P(0.07f, 0.14f), Kit.P(0.05f, 0.24f), Kit.P(0, 0.28f) });
        }, false, t => { var c = t.gameObject.AddComponent<CapsuleCollider>(); c.center = V(0, 1.6f, 0); c.radius = 0.16f; c.height = 3.6f; Lamp(t, V(0, height + 0.5f, 0), Big.Hex(glow), 11f, 5f); });

        static GameObject Stall(string name, string a, string b, string wood = "B98A5E", string[] goods = null) => Kit.Model(name, kit =>
        {
            goods = goods ?? new[] { "E8483C", "F6C445", "7DBB4B", "F28A3A" };
            kit.Use("wood").Tint(wood).Box(V(0, 0.5f, 0), V(3.4f, 1f, 1.3f), default, 0.05f);
            kit.Tint("8D6244").Box(V(0, 1.04f, 0.05f), V(3.7f, 0.12f, 1.6f), default, 0.04f);
            for (int i = 0; i < 6; i++) kit.Box(V(-1.42f + i * 0.57f, 0.5f, 0.66f), V(0.07f, 0.9f, 0.05f), default, 0.01f);
            foreach (int s in new[] { -1, 1 }) foreach (int e in new[] { -1, 1 }) kit.Rod(V(1.68f * s, 0, 0.62f * e), V(1.68f * s, e < 0 ? 3.1f : 2.6f, 0.62f * e), 0.085f, 0.075f, 8);
            kit.Beam(V(-1.8f, 3.06f, -0.62f), V(1.8f, 3.06f, -0.62f), 0.12f, 0.12f).Beam(V(-1.8f, 2.58f, 0.62f), V(1.8f, 2.58f, 0.62f), 0.12f, 0.12f);
            kit.Use("paint").Awning(V(0, 3.25f, -0.85f), 4f, 2.2f, 0.85f, a, b, 7);
            for (int c = 0; c < 4; c++)
            {
                float x = -1.26f + c * 0.84f;
                kit.Use("wood").Tint("A67C52").Box(V(x, 1.2f, 0.2f), V(0.74f, 0.22f, 0.9f), V(14, 0, 0), 0.03f);
                kit.Use("paint").Tint(goods[c % goods.Length]);
                for (int i = 0; i < 6; i++) kit.Ball(V(x - 0.2f + (i % 3) * 0.2f, 1.42f - (i / 3) * 0.09f, 0.02f + (i / 3) * 0.34f), 0.135f, 10, 7);
            }
        }, false, t => Box(t, V(0, 1f, 0), V(3.6f, 2f, 1.5f)));

        static GameObject Board(string name, string wood = "B98A5E", string dark = "7A5238") => Kit.Model(name, kit =>
        {
            foreach (int s in new[] { -1, 1 }) kit.Use("wood").Tint(dark).Rod(V(1.15f * s, -0.4f, 0), V(1.15f * s, 2.5f, 0), 0.11f, 0.095f, 9);
            kit.Tint(wood).Box(V(0, 1.6f, 0), V(2.7f, 1.5f, 0.14f), default, 0.04f);
            kit.Tint(dark);
            foreach (float y in new[] { 0.86f, 2.34f }) kit.Box(V(0, y, 0.02f), V(2.84f, 0.13f, 0.2f), default, 0.03f);
            kit.Tint("9C6B45").Slab(V(-1.65f, 2.5f, 0.62f), V(1.65f, 2.5f, 0.62f), V(1.65f, 2.98f, 0f), V(-1.65f, 2.98f, 0f), 0.1f).Slab(V(1.65f, 2.5f, -0.62f), V(-1.65f, 2.5f, -0.62f), V(-1.65f, 2.98f, 0f), V(1.65f, 2.98f, 0f), 0.1f);
            kit.Use("paint");
            var notes = new[] { (V(-0.72f, 1.75f, 0.085f), V(0.72f, 0.86f, 0.02f), "FFF7E2", 3f), (V(0.28f, 1.85f, 0.085f), V(0.7f, 0.6f, 0.02f), "FFE2A0", -4f), (V(0.95f, 1.55f, 0.085f), V(0.46f, 0.62f, 0.02f), "F6D3DA", 2f), (V(0.2f, 1.18f, 0.085f), V(0.6f, 0.4f, 0.02f), "D8ECF6", 1f) };
            foreach (var (at, size, tone, tilt) in notes)
            {
                kit.Tint(tone).Box(at, size, V(0, 0, tilt), 0.005f);
                kit.Tint("A79A86"); for (int i = 0; i < 3; i++) kit.Box(at + V(0, size.y * (0.18f - i * 0.18f), 0.012f), V(size.x * 0.66f, 0.03f, 0.01f), V(0, 0, tilt), 0f);
                kit.Tint("E8483C").Ball(at + V(0, size.y * 0.42f, 0.02f), 0.04f, 7, 5);
            }
        }, false, t => Box(t, V(0, 1.3f, 0), V(2.7f, 2.6f, 0.4f)));

        static void Crate(Kit kit, Vector3 at, float size, float yaw, string tone = "B98A5E") => kit.Within(at, yaw, () =>
        {
            kit.Use("wood").Tint(tone).Box(V(0, size / 2f, 0), Vector3.one * size, default, 0.03f);
            kit.Tint("8D6244");
            foreach (int s in new[] { -1, 1 }) foreach (float y in new[] { 0.08f, 0.92f }) { kit.Box(V(0, size * y, size * 0.5f * s), V(size * 1.04f, size * 0.13f, 0.06f), default, 0.015f); kit.Box(V(size * 0.5f * s, size * y, 0), V(0.06f, size * 0.13f, size * 1.04f), default, 0.015f); }
        });

        static void Barrel(Kit kit, Vector3 at, float r, float h, string tone = "A87449")
        {
            kit.Use("wood").Tint(tone).Lathe(at, 16, new[] { Kit.P(0, 0), Kit.P(r * 0.84f, 0), Kit.P(r * 0.97f, h * 0.25f), Kit.P(r, h * 0.5f), Kit.P(r * 0.97f, h * 0.75f), Kit.P(r * 0.84f, h), Kit.P(0, h) });
            kit.Use("paint").Tint("6E6470");
            foreach (float y in new[] { 0.18f, 0.82f }) kit.Ring(at + V(0, h * y, 0), r * 0.93f, 0.035f, default, 18, 5, 1.4f);
        }

        // 나무 울타리. open은 출입문을 둘 변(번호)과 폭
        static void Fence(string name, Transform root, Vector2[] corners, int gate = -1, float gateWidth = 3.4f, string post = "C79A68", string rail = "E0B883")
        {
            var kit = new Kit();
            for (int c = 0; c < corners.Length; c++)
            {
                Vector2 a = P(corners[c].x, corners[c].y), b = P(corners[(c + 1) % corners.Length].x, corners[(c + 1) % corners.Length].y);
                float length = (b - a).magnitude;
                int n = Mathf.Max(1, Mathf.RoundToInt(length / 2.3f));
                Vector3 At(int i) { var p = Vector2.Lerp(a, b, (float)i / n); return root.InverseTransformPoint(V(p.x, WorldLayout.Height(p.x, p.y), p.y)); }
                for (int i = 0; i < n; i++)
                {
                    Vector3 p = At(i), q = At(i + 1);
                    bool open = c == gate && Mathf.Abs((i + 0.5f) / n - 0.5f) * length < gateWidth / 2f;
                    kit.Use("wood").Tint(post).Rod(p + V(0, -0.5f, 0), p + V(0, 1.22f, 0), 0.125f, 0.105f, 8);
                    if (open) continue;
                    kit.Tint(rail);
                    foreach (float y in new[] { 0.48f, 0.95f }) kit.Beam(p + V(0, y, 0), q + V(0, y, 0), 0.075f, 0.15f, 0.025f);
                    var wall = Group("Wall", root, (p + q) / 2f + V(0, 0.6f, 0), V(0, Toward(p, q), 0));
                    wall.gameObject.AddComponent<BoxCollider>().size = V(0.16f, 1.3f, (q - p).magnitude);
                }
            }
            kit.Put(name, Group(name, root));
        }

        static GameObject Rowboat(string name, string hull, string trim, bool sail, string cloth = "FFF4DC") => Kit.Model(name, kit =>
        {
            Vector3 Hull(float u, float v, float shrink)
            {
                float z = Mathf.Lerp(-2.5f, 2.7f, v), w = Kit.Pow(Mathf.Sin(Mathf.PI * Mathf.Lerp(0.16f, 1f, v)), 0.62f) * 1.05f * shrink + 0.02f;
                float a = Mathf.Lerp(-Mathf.PI / 2f, Mathf.PI / 2f, u), lift = Mathf.Pow(Mathf.Abs(v - 0.42f) / 0.58f, 2.4f) * 0.62f;
                return V(Mathf.Sin(a) * w, Mathf.Lerp(0.62f, -0.42f * shrink, Kit.Pow(Mathf.Cos(a), 0.7f)) + lift * (0.4f + 0.6f * Mathf.Abs(Mathf.Sin(a))), z);
            }
            kit.Use("wood").Surface(14, 18, (u, v) => Hull(u, v, 1f), (u, v) => Kit.Hex(hull) * (Mathf.RoundToInt(u * 14) % 2 == 0 ? 1f : 0.88f), false, false, 0);
            kit.Tint("8D6244").Surface(14, 18, (u, v) => Hull(u, v, 0.92f) + V(0, 0.03f, 0), null, false, false, 1);
            foreach (int s in new[] { 0, 1 }) kit.Use("wood").Tint(trim).Tube(Enumerable.Range(0, 19).Select(i => Hull(s, i / 18f, 1f) + V(0, 0.03f, 0)).ToArray(), _ => 0.07f, 7);
            kit.Tint("C79A68").Box(V(0, 0.42f, -0.7f), V(1.75f, 0.09f, 0.4f)).Box(V(0, 0.42f, 0.8f), V(1.65f, 0.09f, 0.4f));
            if (!sail) { foreach (int s in new[] { -1, 1 }) { kit.Tint("B98A5E").Rod(V(0.5f * s, 0.55f, -1.2f), V(1.9f * s, 0.2f, 0.9f), 0.045f, 0.045f, 6); kit.Box(V(2.05f * s, 0.16f, 1.12f), V(0.22f, 0.05f, 0.7f), V(4, 33 * s, 0), 0.02f); } return; }
            kit.Tint("8D6244").Rod(V(0, 0.1f, 0.3f), V(0, 4.9f, 0.3f), 0.09f, 0.06f, 8).Rod(V(0, 1.15f, 0.3f), V(0, 1.05f, -2.1f), 0.06f, 0.05f, 7);
            kit.Use("paint").Tint(cloth).Surface(10, 12, (u, v) => { float w = (1f - v) * 2.15f; return V(Mathf.Sin(u * Mathf.PI) * 0.42f * (1f - v * 0.6f), 1.28f + v * 3.35f, 0.24f - u * w); }, (u, v) => Kit.Hex(cloth) * (v < 0.12f || Mathf.RoundToInt(v * 12) % 5 == 0 ? 0.88f : 1f), false, false, 1);
            kit.Tint("E8603C").Extrude(V(0, 4.72f, 0.3f), new[] { new Vector2(0, 0), new Vector2(0.9f, 0.16f), new Vector2(0, 0.34f) }, 0.03f, V(0, 90, 0), 0.005f, true);
        });

        // 받침돌 위에 놓인 거점 유리병
        static void BigJar(Transform root, Vector3 at, float size = 3.2f, string tone = "B7AEB6")
        {
            var t = Group("Village Jar", root, at);
            Kit.Model("Jar Stand " + tone, kit =>
            {
                kit.Use("stone").Tint(tone).Drum(V(0, -0.6f, 0), 2.25f, 0.95f, 28, 0.1f).Drum(V(0, 0.3f, 0), 1.9f, 0.36f, 28, 0.08f);
                kit.Use("paint").Tint("F2C14E").Ring(V(0, 0.68f, 0), 1.72f, 0.09f, default, 32, 8);
            }).name = "Jar Stand " + tone;
            Set(AssetDatabase.LoadAssetAtPath<GameObject>($"{Big.Assets}/Prefabs/Jar Stand {tone}.prefab"), t, Vector3.zero);
            var jar = Set(M.Jar(), t, V(0, 0.66f, 0), size, 0f);
            Set(M.BlossomTree, jar, V(0.06f, 0.09f, 0.05f), 0.19f, 30f);
            Set(M.Mushroom, jar, V(-0.26f, 0.09f, -0.12f), 0.17f, 80f);
            Box(t, V(0, 2f, 0), V(3.3f, 4f, 3.3f));
            Lamp(t, V(0, 3f, 0), Palette.Sun, 9f, 5f);
        }

        // ---------- 버섯집 ----------

        static GameObject MushroomHouse(string name, string cap, float size, int seed, Action<Kit> extra = null, bool upstairs = true, string dots = "FFF8E6") => Kit.Model(name, kit =>
        {
            float r = 2.7f * size, h = 3.75f * size, R = 5.1f * size, H = 4f * size, door = Mathf.Lerp(1.25f, 1.85f, Mathf.InverseLerp(0.7f, 1.35f, size));
            float Stem(float y) { y /= size; return r * (y < 1.1f ? Mathf.Lerp(1.05f, 0.96f, y / 1.1f) : y < 2.2f ? Mathf.Lerp(0.96f, 0.85f, (y - 1.1f) / 1.1f) : Mathf.Lerp(0.85f, 0.78f, (y - 2.2f) / 0.9f)); }
            kit.Use("stone").Tint("B4A79B").Drum(V(0, -1.3f, 0), r * 1.16f, 1.52f, 26, 0.12f);
            Color low = Kit.Hex("C9AF82"), high = Kit.Hex("FFF1D6");
            kit.Use("paint").Lathe(Vector3.zero, 32, new[] { Kit.P(r * 0.9f, 0), Kit.P(r * 1.06f, 0.02f), Kit.P(r * 1.05f, 0.3f * size), Kit.P(r * 0.96f, 1.1f * size), Kit.P(r * 0.85f, 2.2f * size), Kit.P(r * 0.78f, 3.1f * size), Kit.P(r * 0.82f, h + 0.3f), Kit.P(0, h + 0.5f) },
                (u, v) => Color.Lerp(low, high, v * 2.6f) * (1f - 0.045f * (Mathf.RoundToInt(u * 32f) % 4 == 0 ? 1f : 0f)));
            kit.Lathe(V(0, 2.55f * size, 0), 32, new[] { Kit.P(r * 0.84f, 0.1f * size), Kit.P(r * 1.2f, -0.16f * size), Kit.P(r * 1.24f, -0.1f * size), Kit.P(r * 1.02f, 0.2f * size), Kit.P(r * 0.8f, 0.42f * size) }, (u, v) => Kit.Hex("F7E3B8") * (Mathf.RoundToInt(u * 32f) % 2 == 0 ? 1f : 0.9f));
            kit.Cap(V(0, h - 0.12f, 0), R, H, cap, "EFD9A9", dots, 11, 0.145f, seed, 0.13f);
            // 문과 디딤돌, 문 위 작은 갓
            Door(kit, V(0, 0.12f, Stem(0.9f * size) + 0.02f), door, door * 1.62f);
            kit.Use("paint").Cap(V(0, door * 1.62f + 0.42f, Stem(1.6f * size) + 0.35f), door * 0.86f, door * 0.46f, cap, "EFD9A9", dots, 4, 0.13f, seed + 5, 0.1f, V(8, 0, 0));
            kit.Use("stone").Tint("C4B8AA").Drum(V(0, -0.5f, r * 1.06f + 0.35f), door * 0.86f, 0.64f, 18, 0.06f).Drum(V(0, -0.5f, r * 1.06f + 1.2f), door * 0.62f, 0.54f, 16, 0.05f);
            foreach (int s in new[] { -1, 1 })
            {
                float y = 1.75f * size, yaw = 58f * s;
                var side = Quaternion.Euler(0, yaw, 0) * Vector3.forward;
                RoundWindow(kit, side * (Stem(y) + 0.04f) + V(0, y, 0), 0.52f * Mathf.Sqrt(size), yaw, "7A4E30", "FFC94A", true, seed + s);
            }
            RoundWindow(kit, V(0, 1.85f * size, -Stem(1.85f * size) - 0.04f), 0.48f * Mathf.Sqrt(size), 180f);
            if (upstairs)
            {
                float y = h + H * 0.36f, z = R * 0.83f;
                kit.Use("paint").Tint("FFF1D6").Lathe(V(0, y, z - 1f), 18, new[] { Kit.P(0, 0), Kit.P(0.86f * size, 0), Kit.P(0.82f * size, 1.35f), Kit.P(0.7f * size, 1.42f), Kit.P(0, 1.42f) }, null, V(90, 0, 0));
                RoundWindow(kit, V(0, y, z + 0.42f), 0.56f * size, 0f);
                kit.Use("paint").Cap(V(0, y + 0.62f * size, z - 0.05f), 1.16f * size, 0.55f * size, cap, "EFD9A9", dots, 3, 0.12f, seed + 9, 0.12f, V(14, 0, 0));
            }
            // 굴뚝
            kit.Within(Vector3.zero, 142f, () =>
            {
                float y = h + H * 0.5f, z = R * 0.62f;
                kit.Use("stone").Tint("A3988F").Tube(new[] { V(0, y - 0.6f, z - 0.3f), V(0, y + 0.9f * size, z), V(0, y + 2f * size, z + 0.06f) }, t => 0.36f * size, 12);
                kit.Tint("8A7F7A").Ring(V(0, y + 2.05f * size, z + 0.06f), 0.36f * size, 0.11f * size, default, 16, 7);
                kit.Use("paint").Tint("3A3038").Drum(V(0, y + 2.02f * size, z + 0.06f), 0.3f * size, 0.08f, 12, 0.02f);
            });
            // 문 옆 등
            kit.Within(Vector3.zero, 27f, () =>
            {
                float y = door * 1.62f + 0.1f, z = Stem(y);
                kit.Use("paint").Tint("5E3C26").Rod(V(0, y, z - 0.1f), V(0, y + 0.1f, z + 0.5f), 0.05f, 0.045f, 6);
                LampHead(kit, V(0, y - 0.28f, z + 0.48f), "FFC03A", "5E3C26", 0.17f);
            });
            extra?.Invoke(kit);
        }, true);

        // 매달린 둥근 간판. icon은 앞(+z)을 보고 그린다
        static void Sign(Kit kit, Vector3 at, float yaw, string board, Action<Kit> icon, float height = 2.7f) => kit.Within(at, yaw, () =>
        {
            kit.Use("wood").Tint("6E472D").Rod(V(-0.95f, -0.5f, 0), V(-0.95f, height + 0.35f, 0), 0.1f, 0.085f, 8).Rod(V(-1.05f, height + 0.1f, 0), V(0.75f, height + 0.1f, 0), 0.07f, 0.06f, 7);
            kit.Use("paint").Tint("D9C08C");
            foreach (float x in new[] { -0.36f, 0.42f }) kit.Rod(V(x, height + 0.08f, 0), V(x, height - 0.2f, 0), 0.02f, 0.02f, 5);
            kit.Use("wood").Tint(board).Extrude(V(0.03f, height - 0.86f, -0.07f), Kit.Disc(0.72f, 22), 0.14f, default, 0.04f, true);
            kit.Tint("6E472D").Ring(V(0.03f, height - 0.86f, 0), 0.72f, 0.07f, V(90, 0, 0), 26, 7);
            kit.Within(V(0.03f, height - 0.86f, 0.09f), 0f, () => icon(kit));
        });

        static void SpiralIcon(Kit kit, string tone, float radius = 0.42f, float turns = 2.3f) => kit.Use("paint").Tint(tone).Tube(Enumerable.Range(0, 34).Select(i => { float t = i / 33f, a = t * turns * Mathf.PI * 2f; return V(Mathf.Cos(a) * radius * t, Mathf.Sin(a) * radius * t, 0.02f); }).ToArray(), t => 0.035f + 0.02f * t, 6);

        static void Egg(Kit kit, Vector3 at, float size, string tone, string dots, bool nest = true, int seed = 1)
        {
            if (nest)
            {
                var random = new System.Random(seed);
                kit.Use("wood");
                for (int i = 0; i < 16; i++) { float a = i * 22.5f; kit.Tint(i % 3 == 0 ? "D9B46A" : i % 3 == 1 ? "C79A50" : "E6C987"); var c = at + Quaternion.Euler(0, a, 0) * V(0, size * (0.1f + 0.09f * (i % 2)), size * 0.62f); var d = Quaternion.Euler((float)random.NextDouble() * 24f - 12f, a + 90f + (float)random.NextDouble() * 30f - 15f, 0) * Vector3.forward * size * 0.4f; kit.Rod(c - d, c + d, size * 0.07f, size * 0.06f, 6); }
            }
            kit.Use("paint").Tint(tone).Lathe(at + V(0, size * 0.05f, 0), 20, Enumerable.Range(0, 13).Select(i => { float b = i * Mathf.PI / 12f; return Kit.P(Mathf.Sin(b) * size * 0.46f * (1f - 0.16f * -Mathf.Cos(b)), (1f - Mathf.Cos(b)) * size * 0.6f); }).ToArray());
            kit.Tint(dots);
            for (int i = 0; i < 7; i++)
            {
                float a = i * 137.5f, b = Mathf.Lerp(0.3f, 0.78f, (i * 0.37f) % 1f) * Mathf.PI;
                var n = Quaternion.Euler(0, a, 0) * V(0, -Mathf.Cos(b), Mathf.Sin(b));
                kit.Ball(at + V(0, size * 0.65f, 0) + Vector3.Scale(n, V(0.455f, 0.6f, 0.455f) * size), V(0.09f, 0.02f, 0.09f) * size, Quaternion.FromToRotation(Vector3.up, n).eulerAngles, 9, 5);
            }
        }

        static GameObject Cabbage() => Kit.Model("Cabbage", kit =>
        {
            kit.Use("paint").Tint("C6E27A").Ball(V(0, 0.42f, 0), V(0.4f, 0.38f, 0.4f), default, 14, 9);
            for (int ring = 0; ring < 2; ring++)
                for (int i = 0; i < 6; i++)
                {
                    float yaw = i * 60f + ring * 30f, open = ring == 0 ? 0.62f : 1f;
                    kit.Within(Vector3.zero, yaw, () => kit.Surface(8, 7, (u, v) =>
                    {
                        float x = (u - 0.5f) * 2f, w = Mathf.Sin(Mathf.PI * Mathf.Lerp(0.12f, 0.93f, v)) * 0.46f;
                        float out_ = 0.12f + Mathf.Sin(v * 1.75f) * 0.5f * open + 0.06f * (v > 0.7f ? 1f : 0f), up = 0.05f + v * (ring == 0 ? 0.74f : 0.5f) - v * v * 0.14f * open;
                        return V(x * w, up + x * x * 0.1f + 0.025f * Mathf.Sin(x * 9f), out_ - x * x * 0.13f);
                    }, (u, v) => Color.Lerp(Kit.Hex("8FC457"), Kit.Hex(ring == 0 ? "C2E07C" : "6FAE48"), v) * (Mathf.Abs(u - 0.5f) < 0.07f ? 1.18f : 1f), false, false, 1));
                }
        });

        static void MushroomVillage()
        {
            float y = WorldLayout.Height(0f, 0f);
            var t = Village("버섯마을", 700, 825, y);
            var middle = Vector3.zero;

            void House(GameObject prefab, float px, float py, float turn = 0f)
            {
                var at = Spot(t, px, py, 2.4f);
                Set(prefab, t, at, 1f, Toward(at, middle) + turn);
            }

            House(MushroomHouse("House Chief", "D9423A", 1.45f, 3, kit =>
            {
                // 갓 위에 얹힌 둘째 층과 깃발
                float y = 9.6f;
                kit.Use("paint").Lathe(V(0, y, 0), 28, new[] { Kit.P(2.5f, 0), Kit.P(2.55f, 0.1f), Kit.P(2.2f, 1.6f), Kit.P(2f, 3.4f), Kit.P(0, 3.6f) }, (u, v) => Color.Lerp(Kit.Hex("D9C196"), Kit.Hex("FFF1D6"), v * 2.4f));
                kit.Cap(V(0, y + 3.1f, 0), 4.5f, 3.4f, "D9423A", "EFD9A9", "FFF8E6", 9, 0.16f, 8, 0.13f);
                foreach (float a in new[] { 0f, 90f, 180f, 270f }) RoundWindow(kit, Quaternion.Euler(0, a, 0) * V(0, 0, 2.2f) + V(0, y + 1.9f, 0), 0.62f, a);
                kit.Use("wood").Tint("B98A5E").Ring(V(0, y + 0.35f, 0), 3.35f, 0.16f, default, 36, 7, 0.6f);
                for (int i = 0; i < 18; i++) { var o = Quaternion.Euler(0, i * 20f, 0) * V(0, 0, 3.35f); kit.Rod(V(0, y + 0.2f, 0) + o, V(0, y + 1.2f, 0) + o, 0.07f, 0.06f, 6); }
                kit.Tint("8D6244").Ring(V(0, y + 1.22f, 0), 3.35f, 0.08f, default, 36, 6);
                kit.Tint("8D6244").Rod(V(0, y + 6.2f, 0), V(0, y + 10f, 0), 0.09f, 0.06f, 8);
                kit.Use("paint").Surface(12, 6, (u, v) => V(0.06f + u * 2.3f, y + 8.4f + v * 1.4f - u * 0.14f, Mathf.Sin(u * 7f) * 0.16f * u), (u, v) => Kit.Hex(v > 0.35f && v < 0.65f ? "FFF4DC" : "F6B73C"), false, false, 1);
                kit.Surface(12, 6, (u, v) => V(0.06f + u * 2.3f, y + 8.4f + v * 1.4f - u * 0.14f, Mathf.Sin(u * 7f) * 0.16f * u - 0.01f), (u, v) => Kit.Hex(v > 0.35f && v < 0.65f ? "FFF4DC" : "F6B73C"), false, false, -1);
                kit.Tint("F2C14E").Ball(V(0, y + 10.1f, 0), 0.16f, 10, 7);
                Sign(kit, V(3.9f, 0, 6.6f), -10f, "F1DDB4", k => k.Use("paint").Tint("D9423A").Extrude(V(0, -0.02f, 0.02f), Enumerable.Range(0, 11).Select(i => { float a = i * Mathf.PI / 10f; return new Vector2(Mathf.Cos(a) * 0.42f, Mathf.Sin(a) * 0.36f); }).ToArray(), 0.08f, default, 0.02f).Tint("FFF1D6").Box(V(0, -0.2f, 0.06f), V(0.26f, 0.36f, 0.07f)));
            }), 688f, 800f);

            House(MushroomHouse("House Net", "3F7FCB", 1f, 7, kit =>
            {
                // 말리는 그물과 잠자리채
                kit.Within(V(4.4f, 0, 1.2f), 62f, () =>
                {
                    kit.Use("wood").Tint("8D6244").Rod(V(-1.9f, -0.4f, 0), V(-1.9f, 2.7f, 0), 0.1f, 0.085f, 8).Rod(V(1.9f, -0.4f, 0), V(1.9f, 2.7f, 0), 0.1f, 0.085f, 8).Rod(V(-2.15f, 2.6f, 0), V(2.15f, 2.6f, 0), 0.075f, 0.075f, 8);
                    kit.Use("paint").Tint("F1E3BE");
                    for (int i = 0; i <= 8; i++) kit.Rope(V(-1.75f + i * 0.4375f, 2.55f, 0), V(-1.75f + i * 0.4375f + 0.05f, 0.5f + 0.25f * Mathf.Sin(i * 0.8f), 0.12f), 0f, 0.022f, 2);
                    for (int k = 1; k < 7; k++) kit.Rope(V(-1.8f, 2.6f - k * 0.3f, 0.02f * k), V(1.8f, 2.6f - k * 0.3f, 0.02f * k), 0.09f, 0.022f, 8);
                    kit.Tint("E8603C"); for (int i = 0; i < 5; i++) kit.Ball(V(-1.7f + i * 0.85f, 0.52f + 0.2f * Mathf.Sin(i * 1.7f), 0.14f), 0.11f, 8, 6);
                });
                foreach (float yaw in new[] { -30f, -39f })
                    kit.Within(Quaternion.Euler(0, yaw, 0) * V(0, 0, 3f), yaw, () =>
                    {
                        kit.Use("wood").Tint("B98A5E").Rod(V(0, 0f, 0.42f), V(0, 2.4f, -0.2f), 0.045f, 0.04f, 6);
                        kit.Use("paint").Tint("6E472D").Ring(V(0, 2.8f, -0.28f), 0.42f, 0.04f, V(74, 0, 0), 18, 6);
                        kit.Tint("EAF3E4").Surface(14, 6, (u, v) => { float a = u * Mathf.PI * 2f, k = Mathf.Pow(1f - v * 0.96f, 0.6f) * 0.4f; return V(Mathf.Cos(a) * k, 2.8f + Mathf.Sin(a) * k - v * 0.24f, -0.3f + v * 0.72f); }, (u, v) => Kit.Hex("EAF3E4") * (Mathf.RoundToInt(u * 14f) % 2 == 0 ? 1f : 0.86f));
                    });
                Sign(kit, V(2.7f, 0, 4.4f), 12f, "F1DDB4", k => { k.Use("paint").Tint("3F7FCB").Ring(V(0, 0.08f, 0.02f), 0.3f, 0.045f, V(90, 0, 0), 18, 6).Rod(V(0.02f, -0.2f, 0.02f), V(0.12f, -0.52f, 0.02f), 0.045f, 0.045f, 6); for (int i = -1; i <= 1; i++) k.Box(V(i * 0.14f, 0.08f, 0.02f), V(0.025f, 0.5f, 0.02f), default, 0f).Box(V(0, 0.08f + i * 0.14f, 0.02f), V(0.5f, 0.025f, 0.02f), default, 0f); });
            }), 727, 810);

            House(MushroomHouse("House Shop", "E8923A", 1f, 12, kit =>
            {
                Crate(kit, V(-2.9f, 0, 3.1f), 0.95f, 14f); Crate(kit, V(-3.7f, 0, 2.2f), 0.8f, 38f, "A87A50"); Crate(kit, V(-3.2f, 0.95f, 2.8f), 0.66f, -12f, "C79A68");
                Barrel(kit, V(3.1f, 0, 2.6f), 0.5f, 1.2f); Barrel(kit, V(3.9f, 0, 1.7f), 0.46f, 1.1f, "9A6A42");
                kit.Use("paint").Tint("E8483C"); for (int i = 0; i < 7; i++) kit.Ball(V(3.1f + Mathf.Cos(i * 1.05f) * (i == 6 ? 0f : 0.25f), 1.26f + (i == 6 ? 0.12f : 0f), 2.6f + Mathf.Sin(i * 1.05f) * (i == 6 ? 0f : 0.25f)), 0.15f, 9, 6);
                kit.Tint("7DBB4B"); for (int i = 0; i < 6; i++) kit.Ball(V(3.9f + Mathf.Cos(i * 1.05f) * 0.22f, 1.16f, 1.7f + Mathf.Sin(i * 1.05f) * 0.22f), 0.14f, 9, 6);
                Sign(kit, V(-2.4f, 0, 4.7f), -8f, "F1DDB4", k => k.Use("paint").Tint("E8923A").Lathe(V(0, -0.38f, 0.02f), 16, new[] { Kit.P(0, 0), Kit.P(0.3f, 0), Kit.P(0.36f, 0.22f), Kit.P(0.24f, 0.48f), Kit.P(0.1f, 0.56f), Kit.P(0.2f, 0.72f), Kit.P(0, 0.7f) }).Tint("6E472D").Ring(V(0, 0.17f, 0.02f), 0.12f, 0.035f, default, 12, 5));
            }), 752, 811);

            House(MushroomHouse("House Rest", "8A5CC4", 1.08f, 17, kit =>
            {
                // 달팽이가 눕는 짚자리와 물그릇
                kit.Within(V(-4.7f, 0, 0.6f), -78f, () =>
                {
                    kit.Use("wood").Tint("A87A50");
                    foreach (int s in new[] { -1, 1 }) foreach (float z in new[] { -1.1f, 1.5f }) kit.Rod(V(1.9f * s, -0.4f, z), V(1.9f * s, z < 0 ? 2.9f : 2.25f, z), 0.1f, 0.09f, 8);
                    kit.Tint("8A5CC4").Slab(V(-2.35f, 2.15f, 2f), V(2.35f, 2.15f, 2f), V(2.35f, 3.1f, -1.6f), V(-2.35f, 3.1f, -1.6f), 0.14f);
                    kit.Use("paint").Tint("E6C56E").Ball(V(-0.75f, 0.1f, 0.1f), V(0.95f, 0.34f, 0.95f), default, 16, 8).Tint("D9B45C").Ball(V(0.95f, 0.08f, -0.1f), V(0.8f, 0.28f, 0.85f), default, 16, 8);
                });
                kit.Use("stone").Tint("A79FA8").Lathe(V(3.6f, -0.2f, 3f), 18, new[] { Kit.P(0, 0), Kit.P(0.78f, 0), Kit.P(0.86f, 0.5f), Kit.P(0.7f, 0.52f), Kit.P(0.62f, 0.34f), Kit.P(0, 0.34f) });
                kit.Use("water#4FB7E0").Drum(V(3.6f, 0.12f, 3f), 0.66f, 0.12f, 16, 0.01f);
                Sign(kit, V(2.5f, 0, 5f), 10f, "F1DDB4", k => SpiralIcon(k, "8A5CC4"));
            }), 682, 860);

            House(MushroomHouse("House Hatchery", "4FA35A", 1.04f, 23, kit =>
            {
                Egg(kit, V(-4.4f, 0, 2.2f), 1.5f, "FFF4DF", "FF9DB6", true, 1); Egg(kit, V(-5.4f, 0, 0.2f), 1.25f, "E9F6FF", "6FB7EE", true, 2); Egg(kit, V(4.6f, 0, 1.6f), 1.4f, "FFF7D6", "F2A93C", true, 3);
                Sign(kit, V(2.6f, 0, 4.8f), 10f, "F1DDB4", k => { k.Use("paint").Tint("FFFDF2").Lathe(V(0, -0.4f, 0.03f), 16, Enumerable.Range(0, 11).Select(i => { float b = i * Mathf.PI / 10f; return Kit.P(Mathf.Sin(b) * 0.3f * (1f + 0.16f * Mathf.Cos(b)), (1f - Mathf.Cos(b)) * 0.4f); }).ToArray()); k.Tint("4FA35A").Ball(V(-0.08f, 0.02f, 0.3f), 0.07f, 8, 5).Ball(V(0.12f, -0.14f, 0.3f), 0.06f, 8, 5); });
            }), 667.5f, 846.5f);

            var small = new[] { ("House Small Red", "D9423A", 715.3f, 790f), ("House Small Pink", "D9709C", 680f, 813.5f), ("House Small Pink", "D9709C", 743f, 792f), ("House Small Red", "D9423A", 719.1f, 817.2f), ("House Small Pink", "D9709C", 671f, 873f) };
            for (int i = 0; i < small.Length; i++) House(MushroomHouse(small[i].Item1, small[i].Item2, 0.76f, 31 + i, null, false), small[i].Item3, small[i].Item4, i * 7f - 14f);

            // 우물, 노점, 게시판
            var well = Kit.Model("Well", kit =>
            {
                kit.Use("stone").Tint("B0A6AE").Lathe(V(0, -0.5f, 0), 22, new[] { Kit.P(1.2f, 0), Kit.P(1.24f, 1.3f), Kit.P(1.18f, 1.38f), Kit.P(0.92f, 1.38f), Kit.P(0.88f, 1.3f), Kit.P(0.88f, 0.7f) });
                for (int i = 0; i < 12; i++) kit.Tint(i % 3 == 0 ? "9B919C" : "C2B9BF").Box(Quaternion.Euler(0, i * 30f, 0) * V(0, 0.2f + (i % 2) * 0.36f, 1.23f), V(0.55f, 0.3f, 0.14f), V(0, i * 30f, 0), 0.04f);
                kit.Use("water#3E9BD6").Drum(V(0, 0.42f, 0), 0.9f, 0.06f, 20, 0.01f);
                foreach (int s in new[] { -1, 1 }) kit.Use("wood").Tint("7A5238").Rod(V(1.05f * s, 0.6f, 0), V(1.05f * s, 3f, 0), 0.1f, 0.09f, 8);
                kit.Tint("B98A5E").Rod(V(-1.25f, 2.35f, 0), V(1.35f, 2.35f, 0), 0.1f, 0.1f, 9);
                kit.Use("paint").Tint("D9C08C").Rod(V(0.2f, 2.35f, 0), V(0.2f, 1.45f, 0), 0.03f, 0.03f, 5);
                kit.Use("wood").Tint("A87449").Lathe(V(0.2f, 1.06f, 0), 12, new[] { Kit.P(0, 0), Kit.P(0.2f, 0), Kit.P(0.26f, 0.4f), Kit.P(0.21f, 0.4f), Kit.P(0.18f, 0.1f), Kit.P(0, 0.1f) });
                for (int i = 0; i < 3; i++) kit.Use("wood").Tint(i % 2 == 0 ? "D65B44" : "C44A38").Box(V(0, 3.02f + i * 0.34f, 0), V(3.3f, 0.4f, 2.6f) * (1f - i * 0.3f), default, 0.06f, 0.78f, 0.7f);
                kit.Use("paint").Tint("F2C14E").Ball(V(0, 4.12f, 0), 0.14f, 10, 7);
            }, true);
            var at_ = Spot(t, 724, 838, 1.2f); Set(well, t, at_, 1f, Toward(at_, middle));
            at_ = Spot(t, 739, 836, 1.6f); Set(Stall("Stall Red", "F27A5C", "FFF4E0"), t, at_, 1f, 8f);
            at_ = Spot(t, 713.5f, 842.5f, 1.2f); Set(Board("Notice Board"), t, at_, 1f, Toward(at_, middle));

            // 양배추 밭
            Fence("Field Fence", t, new[] { new Vector2(661.6f, 787), new Vector2(686, 787), new Vector2(686, 808.5f), new Vector2(661.6f, 808.5f) }, 2);
            var cabbage = Cabbage();
            for (int row = 0; row < 5; row++) for (int c = 0; c < 6; c++) Set(cabbage, t, Spot(t, 663.4f + c * 3.9f, 789.3f + row * 4.2f, 0.4f, 0.02f), Next(1.25f, 1.6f), Next(0, 360));

            // 달팽이 목장
            Fence("Ranch Fence", t, new[] { new Vector2(722, 847), new Vector2(758, 847), new Vector2(758, 869), new Vector2(722, 869) }, 3, 4.6f);
            var snails = new[] { (M.AppleSnail(), 731f, 853f, 60f), (M.Friend("Water"), 744f, 852f, 190f), (M.Friend("Wind"), 751f, 862f, 250f), (M.Friend("Ground"), 735f, 864f, 20f) };
            foreach (var (prefab, x, z, yaw) in snails) Set(prefab, t, Spot(t, x, z, 0.8f), 1.5f, yaw);
            var trough = Kit.Model("Trough", kit =>
            {
                kit.Use("wood").Tint("A87449").Box(V(0, 0.32f, 0), V(3f, 0.6f, 0.95f)).Tint("8D6244").Box(V(0, 0.62f, 0.42f), V(3.1f, 0.12f, 0.14f)).Box(V(0, 0.62f, -0.42f), V(3.1f, 0.12f, 0.14f)).Box(V(1.48f, 0.62f, 0), V(0.14f, 0.12f, 0.95f)).Box(V(-1.48f, 0.62f, 0), V(0.14f, 0.12f, 0.95f));
                kit.Use("water#4FB7E0").Box(V(0, 0.62f, 0), V(2.8f, 0.06f, 0.75f), default, 0f);
                for (int i = 0; i < 3; i++) kit.Use("wood").Tint(i == 1 ? "E2BD62" : "D2A94E").Lathe(V(3.2f + (i % 2) * 1.5f, 0.62f + (i == 2 ? 1.1f : 0f), 0.2f + (i == 2 ? 0f : i * 0.4f)), 16, new[] { Kit.P(0, -0.75f), Kit.P(0.56f, -0.75f), Kit.P(0.62f, -0.66f), Kit.P(0.62f, 0.66f), Kit.P(0.56f, 0.75f), Kit.P(0, 0.75f) }, null, V(90, 24f + i * 40f, 0));
            }, true);
            Set(trough, t, Spot(t, 727, 849.4f, 1f), 1f, 0f);

            // 등불
            var post = LampPost();
            foreach (var (lx, ly) in new[] { (164, 122), (236, 122), (166, 178), (238, 178), (69.3f, 139.8f), (372, 128), (178, 268), (228, 268), (178, 22), (226, 22), (300, 160) }) Set(post, t, Spot(t, 700 + (lx - 200) * 0.34f, 825 + (ly - 150) * 0.34f, 0.3f), 1f, 0f);

            MeadowFill(t);
            DressHomes();

            // 강가 나루와 돛단배
            var boat = Group("Sailboat", t, t.InverseTransformPoint(V(P(645, 858).x, WorldLayout.WaterLevel, P(645, 858).y)));
            Set(Rowboat("Boat Sail", "B9713F", "8D5530", true), boat, V(0, 0.1f, 0), 1.05f, 200f);
            Wobble(boat, 0.7f, V(1.6f, 0, 2.4f), V(0, 0.05f, 0));
        }

        // 거점: 유리병을 광장 가운데에 두고, 마을 집이 대신하는 소라 집은 뺀다
        static void HomeBase()
        {
            var home = field.Find("Base");
            home.position = V(0f, WorldLayout.Height(0f, 0f), 0f);
            foreach (var old in home.Cast<Transform>().Where(c => c.name.StartsWith("MushroomHouse") || c.name.StartsWith("Crystal") || c.name.StartsWith("ShellHouse") || c.name.StartsWith("Shells") || c.name.StartsWith("Lantern") || c.name == "Lamp" || c.name == "Stump").ToArray()) Object.DestroyImmediate(old.gameObject);
            home.Find("Monument").localPosition = V(0f, 0f, 3.4f);
            home.Find("Table").localPosition = V(-10.4f, 0f, 1.2f);
            home.Find("Table").localRotation = Quaternion.Euler(0f, 90f, 0f);
            var tree = home.Cast<Transform>().FirstOrDefault(c => c.name.StartsWith("BlossomTree"));
            if (tree != null) tree.localPosition = V(-18f, 0f, 8.6f);
        }
    }
}
