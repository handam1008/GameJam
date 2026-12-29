using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using static TinyWorld.TinyWorldAssets;
using M = TinyWorld.PlaceholderModels;
using Object = UnityEngine.Object;

namespace TinyWorld
{
    // 버섯마을에서 할 일이 있는 집: 팻말, 들어가는 문, 집 안
    static partial class BigMapBuilder
    {
        const float RoomR = 6.4f, RoomH = 3.55f;

        sealed class Home
        {
            public string prefab, title, tone, sheet = "VillageSigns";
            public int cell;
            public float size = 1f, plankX = -2.6f, plankZ = 4.8f;
            public (Vector3 at, float farScale, float width)[] signs;
            public Func<GameObject> room;
        }

        static Home[] MeadowHomes => new[]
        {
            new Home { prefab = "House Chief", title = "촌장 집", tone = "D9423A", cell = 0, size = 1.45f, plankX = -3.9f, plankZ = 6.5f, room = ChiefRoom, signs = new[] { (V(0, 8.5f, 5.3f), 1.4f, 4.6f), (V(0, 19.7f, 0), 2.2f, 6f) } },
            new Home { prefab = "House Net", title = "그물 공방", tone = "3F7FCB", cell = 1, plankZ = 4.9f, room = NetRoom, signs = new[] { (V(0, 7.6f, 0), 2f, 6f) } },
            new Home { prefab = "House Shop", title = "잡화점", tone = "E8923A", cell = 2, plankX = 2.6f, plankZ = 4.9f, room = ShopRoom, signs = new[] { (V(0, 7.6f, 0), 2f, 6f) } },
            new Home { prefab = "House Rest", title = "달팽이 쉼터", tone = "8A5CC4", cell = 3, size = 1.08f, plankZ = 5.1f, room = RestRoom, signs = new[] { (V(0, 8.2f, 0), 2f, 6f) } },
            new Home { prefab = "House Hatchery", title = "알 부화장", tone = "4FA35A", cell = 4, size = 1.04f, plankZ = 5f, room = HatcheryRoom, signs = new[] { (V(0, 7.9f, 0), 2f, 6f) } }
        };

        // 씬은 건드리지 않고 프리팹만 고친다. 이 프리팹을 쓰는 씬에는 저절로 나타난다
        [MenuItem("TinyWorld/버섯마을 집과 이슬방울 다시 꾸미기")]
        static void Homes() { Big.Begin(); DewDrops(); DressHomes(); AssetDatabase.SaveAssets(); }

        static void DressHomes() { foreach (var home in MeadowHomes) Dress(home); }

        static void Dress(Home home)
        {
            var room = home.room();
            string path = $"{Big.Assets}/Prefabs/{home.prefab}.prefab";
            var root = PrefabUtility.LoadPrefabContents(path);
            foreach (var old in root.transform.Cast<Transform>().Where(c => c.name == "Sign" || c.name == "Plank" || c.name == "Door").ToArray()) Object.DestroyImmediate(old.gameObject);
            Boards(home, root.transform);

            float r = 2.7f * home.size * 1.06f;
            var door = Group("Door", root.transform, V(0, 0, 0));
            var mark = door.gameObject.AddComponent<HouseDoor>();
            mark.kind = LandmarkKind.Door;
            mark.title = home.title;
            mark.point = Group("Step", door, V(0, 0.2f, r + 2.4f));
            mark.reach = 3.1f;
            mark.room = room.GetComponent<HouseRoom>();
            PrefabUtility.SaveAsPrefabAsset(root, path);
            PrefabUtility.UnloadPrefabContents(root);
        }

        // 지붕 위에서 도는 팻말과 문 옆 팻말
        static void Boards(Home home, Transform t, bool standing = true)
        {
            foreach (var (at, farScale, width) in home.signs)
            {
                var sign = Group("Sign", t, at);
                var post = new Kit();
                post.Use("wood").Tint("6E472D").Rod(V(0, -1.1f, 0), V(0, 1.45f, 0), 0.17f, 0.14f, 10);
                post.Use("paint").Tint("F2C14E").Ring(V(0, 1.36f, 0), 0.19f, 0.06f, default, 16, 6);
                post.Put("Roof Sign Post", sign);
                var board = Group("Board", sign, V(0, 1.42f, 0));
                SignBoard(home, board, width, true);
                board.gameObject.AddComponent<TurningSign>().farScale = farScale;
            }

            if (!standing) return;
            var plank = Group("Plank", t, V(home.plankX, 0, home.plankZ), V(0, home.plankX < 0 ? 12f : -12f, 0));
            var legs = new Kit();
            foreach (int s in new[] { -1, 1 }) legs.Use("wood").Tint("6E472D").Rod(V(1.16f * s, -0.7f, 0), V(1.16f * s, 1.78f, 0), 0.075f, 0.065f, 8);
            legs.Put("Sign Legs", plank);
            SignBoard(home, Group("Board", plank, V(0, 0.92f, 0)), 2.1f, false);
            Box(plank, V(0, 0.9f, 0), V(2.2f, 1.8f, 0.3f));
        }

        static Material SignPaint(string sheet) => Big.Material(sheet, "Toon", m =>
        {
            m.SetTexture("_BaseMap", Big.Map(sheet, true));
            m.SetColor("_BaseColor", Color.white);
            m.SetColor("_EmissionColor", new Color(0.3f, 0.3f, 0.3f, 1f));
        });

        // 앞뒤로 같은 그림이 있는 나무판. 아래 가운데가 기준점이다
        static void SignBoard(Home home, Transform t, float width, bool roof)
        {
            float h = width / 3f, k = width / 4.5f;
            var kit = new Kit();
            kit.Use("wood").Tint("6E472D").Box(V(0, h / 2f, 0), V(width, h, 0.1f * k), default, 0.01f);
            kit.Tint("8D6244");
            foreach (float y in new[] { 0f, h }) kit.Box(V(0, y, 0), V(width + 0.26f * k, 0.15f * k, 0.26f * k), default, 0.03f * k);
            foreach (int s in new[] { -1, 1 }) kit.Box(V(width / 2f * s, h / 2f, 0), V(0.15f * k, h, 0.24f * k), default, 0.03f * k);
            if (roof)
            {
                kit.Use("wood").Tint(home.tone, 0.92f);
                foreach (int s in new[] { -1, 1 }) kit.Slab(V(-width / 2f - 0.3f, h + 0.1f, 0.42f * s), V(width / 2f + 0.3f, h + 0.1f, 0.42f * s), V(width / 2f + 0.3f, h + 0.46f, 0f), V(-width / 2f - 0.3f, h + 0.46f, 0f), 0.09f);
                kit.Use("paint").Tint("F2C14E").Ball(V(0, h + 0.6f, 0), 0.17f, 12, 8);
                foreach (int s in new[] { -1, 1 }) kit.Ball(V((width / 2f + 0.3f) * s, h + 0.46f, 0), 0.1f, 10, 6);
            }
            string name = home.prefab + (!roof ? " Plank" : width < 6f ? " Front Board" : " Board");
            kit.Put(name, t);
            var face = Big.Mesh(name + " Face", () => SignFace(home.cell, 341f / Big.Map(home.sheet, true).height, width * 0.985f, h * 0.95f, h / 2f, 0.06f * k));
            var skin = Part(face, t, Vector3.zero, Vector3.one, SignPaint(home.sheet));
            skin.name = "Face";
            skin.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
        }

        static Mesh SignFace(int cell, float tall, float w, float h, float y, float z)
        {
            float u0 = cell % 2 * 0.5f + 0.001f, u1 = u0 + 0.498f, v1 = 1f - cell / 2 * tall - 0.002f, v0 = v1 - tall + 0.004f;
            var mesh = new Mesh();
            Vector3 P3(int s, int a, int b) => V(w / 2f * a * s, y + h / 2f * b, z * s);
            mesh.SetVertices(new[] { 1, -1 }.SelectMany(s => new[] { P3(s, 1, -1), P3(s, -1, -1), P3(s, -1, 1), P3(s, 1, 1) }).ToList());
            mesh.SetNormals(Enumerable.Range(0, 8).Select(i => i < 4 ? Vector3.forward : Vector3.back).ToList());
            // 앞에서 볼 때 +x가 왼쪽이다
            mesh.SetUVs(0, Enumerable.Range(0, 2).SelectMany(_ => new[] { new Vector2(u0, v0), new Vector2(u1, v0), new Vector2(u1, v1), new Vector2(u0, v1) }).ToList());
            mesh.SetColors(Enumerable.Repeat(Color.white, 8).ToList());
            mesh.SetTriangles(new[] { 0, 2, 1, 0, 3, 2, 4, 6, 5, 4, 7, 6 }.ToList(), 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        // ---------- 방 ----------

        static GameObject Room(string name, string tone, Action<Kit> build, Action<Transform> more, Action<Kit> own = null, string glow = "FFC98A") => Big.Prefab("Room " + name, t =>
        {
            var room = t.gameObject.AddComponent<HouseRoom>();
            room.arrive = Group("Arrive", t, V(0, 0.05f, RoomR - 3.8f));
            room.exit = Group("Exit", t, V(0, 0.2f, RoomR - 0.9f));

            var shell = new Kit();
            if (own != null) own(shell); else RoomShell(shell, tone);
            var walls = Group("Walls", t);
            shell.Put($"Room {name} Walls", walls, false, false);

            var kit = new Kit();
            build(kit);
            kit.Put("Room " + name, Group("Things", t));

            Box(t, V(0, -0.5f, 0), V(15f, 1f, 15f));
            for (int i = 0; i < 20; i++)
            {
                float a = i * 18f;
                var out_ = Quaternion.Euler(0, a, 0) * Vector3.forward;
                Box(t, out_ * (RoomR + 0.22f) + V(0, 2.4f, 0), V(2.3f, 4.8f, 0.6f), a);
                Group("Collider", t, out_ * (RoomR + 1f) / 2f + V(0, RoomH + 1.42f, 0), V(24f, a, 0)).gameObject.AddComponent<BoxCollider>().size = V(2.2f, 0.4f, 6.2f);
            }
            Box(t, V(0, 6.2f, 0), V(2.8f, 0.4f, 2.8f));
            Lamp(t, V(0, 3.3f, 0), Big.Hex(glow), 12f, 7f);
            more(t);
        });

        static void Arc(Kit kit, float y, float r, float thick, float gap)
        {
            var path = Enumerable.Range(0, 61).Select(i => Quaternion.Euler(0, Mathf.Lerp(gap, 360f - gap, i / 60f), 0) * V(0, 0, r) + V(0, y, 0)).ToArray();
            kit.Tube(path, _ => thick, 7);
        }

        static void Around(Kit kit, float degrees, float r, Action build) => kit.Within(Quaternion.Euler(0, degrees, 0) * V(0, 0, r), degrees + 180f, build);

        static void RoomShell(Kit kit, string tone)
        {
            string[] planks = { "B98A5E", "C79A68", "AD7F54", "C08F60" };
            for (int i = -10; i <= 10; i++)
            {
                float x = i * 0.62f, half = Mathf.Sqrt(Mathf.Max(0f, (RoomR + 0.1f) * (RoomR + 0.1f) - x * x));
                if (half < 0.5f) continue;
                float joint = half * (((i * 7 + 50) % 9) / 9f - 0.45f);
                kit.Use("wood").Tint(planks[(i + 20) % 4]).Box(V(x, -0.1f, (joint - half) / 2f), V(0.605f, 0.2f, joint + half - 0.02f), default, 0.012f);
                kit.Tint(planks[(i + 22) % 4]).Box(V(x, -0.1f, (joint + half) / 2f), V(0.605f, 0.2f, half - joint - 0.02f), default, 0.012f);
            }
            kit.Use("paint").Surface(60, 8, (u, v) => { float a = u * Mathf.PI * 2f, r = RoomR * (1f + 0.025f * Mathf.Sin(v * Mathf.PI)); return V(Mathf.Sin(a) * r, v * (RoomH + 0.1f), Mathf.Cos(a) * r); }, (u, v) => Color.Lerp(Kit.Hex("CDB48A"), Kit.Hex("FBEBCB"), v * 1.5f), true, false, 1);
            for (int i = 1; i < 44; i++)
            {
                float a = i * 360f / 44f;
                if (Mathf.Abs(Mathf.DeltaAngle(a, 0f)) < 10f) continue;
                kit.Use("wood").Tint(i % 2 == 0 ? "A5764C" : "946742").Within(Vector3.zero, a, () => kit.Box(V(0, 0.6f, RoomR - 0.06f), V(0.87f, 1.2f, 0.09f), default, 0.02f));
            }
            kit.Use("wood").Tint("6E472D"); Arc(kit, 1.24f, RoomR - 0.1f, 0.075f, 10f); Arc(kit, 0.07f, RoomR - 0.12f, 0.09f, 10f);
            kit.Tint("7A5238").Ring(V(0, RoomH, 0), RoomR - 0.05f, 0.17f, default, 60, 8);

            // 천장은 버섯 갓의 안쪽: 가운데로 모이는 주름
            kit.Use("paint").Surface(72, 6, (u, v) => { float a = u * Mathf.PI * 2f, r = Mathf.Lerp(RoomR, 0.9f, v); return V(Mathf.Sin(a) * r, RoomH + 2.42f * Kit.Pow(v, 0.9f), Mathf.Cos(a) * r); }, (u, v) => Kit.Hex("DDBF8A") * (0.86f + 0.1f * v), true, false, 1);
            for (int i = 0; i < 36; i++)
                kit.Within(Vector3.zero, i * 10f, () => kit.Tint(i % 2 == 0 ? "F6E6C2" : "EBD3A0").Beam(V(0, RoomH - 0.02f, RoomR - 0.1f), V(0, RoomH + 2.28f, 0.85f), 0.075f, 0.36f, 0.02f));
            kit.Use("wood").Tint("7A5238").Drum(V(0, RoomH + 2.02f, 0), 1.12f, 0.4f, 28, 0.08f);
            kit.Use("paint").Tint(tone).Drum(V(0, RoomH + 1.95f, 0), 0.72f, 0.2f, 24, 0.06f);
            // 매달린 등
            foreach (float a in new[] { 0f, 120f, 240f }) kit.Use("paint").Tint("4A3A34").Rod(V(0, RoomH + 2f, 0) + Quaternion.Euler(0, a, 0) * V(0, 0, 0.3f), V(0, 4.12f, 0) + Quaternion.Euler(0, a, 0) * V(0, 0, 0.92f), 0.025f, 0.025f, 5);
            kit.Use("wood").Tint("8D6244").Ring(V(0, 4.1f, 0), 0.95f, 0.085f, default, 32, 8);
            for (int i = 0; i < 6; i++) LampHead(kit, Quaternion.Euler(0, i * 60f + 30f, 0) * V(0, 0, 0.95f) + V(0, 3.84f, 0), "FFC03A", "5E3C26", 0.16f);

            foreach (float a in new[] { 64f, 118f, -64f, -118f }) Around(kit, a, RoomR - 0.02f, () => RoundWindow(kit, V(0, 2.42f, 0), 0.6f, 0f, "7A4E30", "FFE7A6"));
            kit.Within(V(0, 0, RoomR + 0.06f), 180f, () => Door(kit, Vector3.zero, 1.8f, 2.8f));
            kit.Use("paint").Tint(tone, 0.8f).Box(V(0, 0.02f, RoomR - 1.15f), V(1.9f, 0.05f, 1f), default, 0.02f).Tint("F6E6C2").Box(V(0, 0.03f, RoomR - 1.15f), V(1.6f, 0.05f, 0.7f), default, 0.02f).Tint(tone).Box(V(0, 0.04f, RoomR - 1.15f), V(1.4f, 0.05f, 0.5f), default, 0.02f);
        }

        static void Rug(Kit kit, Vector3 at, float r, string tone)
        {
            kit.Use("paint").Tint(tone, 0.82f).Drum(at, r, 0.04f, 40, 0.015f).Tint("F6E6C2").Drum(at, r * 0.9f, 0.05f, 40, 0.015f).Tint(tone).Drum(at, r * 0.82f, 0.06f, 40, 0.015f);
            for (int i = 0; i < 14; i++) kit.Tint("F6E6C2").Ball(at + Quaternion.Euler(0, i * 360f / 14f, 0) * V(0, 0, r * 0.67f) + V(0, 0.055f, 0), V(0.13f, 0.02f, 0.13f), default, 10, 4);
            kit.Within(at + V(0, 0.065f, 0), V(-90, 0, 0), Vector3.one, () => SpiralIcon(kit, "F6E6C2", r * 0.42f));
        }

        static void Stool(Kit kit, Vector3 at, string tone, int seed)
        {
            kit.Use("paint").Tint("FFF1D6").Lathe(at, 14, new[] { Kit.P(0, 0), Kit.P(0.24f, 0), Kit.P(0.17f, 0.2f), Kit.P(0.2f, 0.4f), Kit.P(0, 0.4f) });
            kit.Cap(at + V(0, 0.36f, 0), 0.46f, 0.28f, tone, "EFD9A9", "FFF8E6", 6, 0.17f, seed, 0.1f);
        }

        static void Desk(Kit kit, Vector3 at, float w, float h, float d, string top = "C08F60") => kit.Within(at, 0f, () =>
        {
            foreach (int s in new[] { -1, 1 }) foreach (int e in new[] { -1, 1 }) kit.Use("wood").Tint("7A5238").Box(V((w / 2f - 0.16f) * s, h / 2f, (d / 2f - 0.14f) * e), V(0.16f, h, 0.16f), default, 0.02f);
            kit.Tint("8D6244").Box(V(0, h * 0.8f, 0), V(w - 0.2f, h * 0.22f, d - 0.2f), default, 0.02f).Box(V(0, 0.22f, 0), V(w - 0.3f, 0.07f, d - 0.3f), default, 0.02f);
            kit.Tint(top).Box(V(0, h, 0), V(w, 0.12f, d), default, 0.03f);
        });

        static void RoundTable(Kit kit, Vector3 at, float r, float h)
        {
            kit.Use("wood").Tint("7A5238").Drum(at, r * 0.42f, 0.12f, 20, 0.04f).Lathe(at, 16, new[] { Kit.P(0, 0.1f), Kit.P(0.2f, 0.1f), Kit.P(0.12f, h * 0.5f), Kit.P(0.22f, h - 0.06f), Kit.P(0, h - 0.05f) });
            kit.Tint("C08F60").Drum(at + V(0, h - 0.08f, 0), r, 0.12f, 32, 0.035f).Tint("8D6244").Ring(at + V(0, h - 0.02f, 0), r, 0.045f, default, 36, 6);
        }

        static void Shelf(Kit kit, float degrees, float w, float h, int rows, Action<int, int, Vector3> fill, int per = 6) => Around(kit, degrees, RoomR - 0.5f, () =>
        {
            kit.Use("wood").Tint("7A5238").Box(V(0, h / 2f, -0.22f), V(w, h, 0.06f), default, 0.01f);
            foreach (int s in new[] { -1, 1 }) kit.Tint("8D6244").Box(V(w / 2f * s, h / 2f, 0), V(0.1f, h, 0.52f), default, 0.02f);
            for (int r = 0; r <= rows; r++) kit.Use("wood").Tint(r == rows ? "A5764C" : "9A6F48").Box(V(0, 0.06f + (h - 0.06f) * r / rows, 0.01f), V(w + (r == rows ? 0.24f : 0f), 0.08f, 0.56f), default, 0.02f);
            for (int r = 0; r < rows; r++) for (int c = 0; c < per; c++) fill(r, c, V((c + 0.5f) / per * (w - 0.2f) - (w - 0.2f) / 2f, 0.1f + (h - 0.06f) * r / rows, 0.02f));
        });

        static readonly string[] bright = { "D9423A", "3F7FCB", "E8923A", "8A5CC4", "4FA35A", "F2C14E", "D9709C", "58B5B0" };

        static void Books(Kit kit, int r, int c, Vector3 at, float step)
        {
            var random = new System.Random(r * 31 + c * 7 + 5);
            for (int i = 0; i < 3; i++)
            {
                float h = 0.34f + 0.16f * (float)random.NextDouble(), w = step / 3f;
                string tone = bright[random.Next(bright.Length)];
                kit.Use("paint").Tint(tone, 0.9f).Box(at + V((i - 1) * w, h / 2f, 0), V(w * 0.86f, h, 0.36f), V(0, 0, random.Next(9) == 0 ? 9f : 0f), 0.02f);
                kit.Tint("F2D78C").Box(at + V((i - 1) * w, h * 0.72f, 0.182f), V(w * 0.7f, 0.04f, 0.01f), default, 0f);
            }
        }

        static void Jar(Kit kit, Vector3 at, float s, string tone)
        {
            kit.Use("paint").Tint(tone).Lathe(at, 14, new[] { Kit.P(0, 0), Kit.P(0.15f * s, 0), Kit.P(0.19f * s, 0.05f * s), Kit.P(0.19f * s, 0.26f * s), Kit.P(0.12f * s, 0.34f * s), Kit.P(0.12f * s, 0.38f * s), Kit.P(0, 0.38f * s) });
            kit.Use("wood").Tint("C79A68").Drum(at + V(0, 0.37f * s, 0), 0.13f * s, 0.08f * s, 12, 0.02f);
            kit.Use("paint").Tint("FFF6E2").Box(at + V(0, 0.16f * s, 0.185f * s), V(0.2f * s, 0.13f * s, 0.02f), default, 0f);
        }

        static void Pot(Kit kit, Vector3 at, float s, int seed)
        {
            kit.Use("paint").Tint("C8693F").Lathe(at, 16, new[] { Kit.P(0, 0), Kit.P(0.26f * s, 0), Kit.P(0.36f * s, 0.44f * s), Kit.P(0.42f * s, 0.46f * s), Kit.P(0.42f * s, 0.56f * s), Kit.P(0.34f * s, 0.56f * s), Kit.P(0, 0.5f * s) });
            for (int i = 0; i < 9; i++)
            {
                float a = i * 40f + seed * 13f, tall = (0.8f + 0.45f * ((i * 5 + seed) % 4) / 3f) * s;
                kit.Within(at + V(0, 0.5f * s, 0), a, () => kit.Surface(6, 8, (u, v) => { float x = (u - 0.5f) * 2f; return V(x * 0.17f * s * Mathf.Sin(Mathf.PI * Mathf.Lerp(0.12f, 1f, v)), tall * Mathf.Sin(v * 1.9f), 0.62f * s * v * v + x * x * 0.03f); },
                    (u, v) => Color.Lerp(Kit.Hex("3E8A45"), Kit.Hex("9BD45A"), v) * (Mathf.Abs(u - 0.5f) < 0.1f ? 1.15f : 1f), false, false, 1));
            }
        }

        static void Banner(Kit kit, float degrees, float y, string tone, Action<Kit> icon) => Around(kit, degrees, RoomR - 0.16f, () =>
        {
            kit.Use("wood").Tint("8D6244").Rod(V(-0.95f, y, 0.06f), V(0.95f, y, 0.06f), 0.05f, 0.05f, 8);
            kit.Use("paint").Tint(tone).Box(V(0, y - 0.62f, 0.04f), V(1.6f, 1.2f, 0.04f), default, 0.01f).Extrude(V(0, y - 1.22f, 0.02f), new[] { new Vector2(-0.8f, 0.02f), new Vector2(0.8f, 0.02f), new Vector2(0f, -0.42f) }, 0.04f, default, 0.005f, true);
            kit.Tint("F2C14E").Box(V(0, y - 0.1f, 0.066f), V(1.6f, 0.07f, 0.02f), default, 0f);
            kit.Within(V(0, y - 0.68f, 0.075f), 0f, () => icon(kit));
        });

        static void Hearth(Kit kit, float degrees) => Around(kit, degrees, RoomR - 0.62f, () =>
        {
            for (int row = 0; row < 5; row++) for (int c = 0; c < 6; c++)
            {
                float x = (c - 2.5f) * 0.46f + (row % 2) * 0.1f - 0.05f, y = 0.2f + row * 0.38f;
                if (Mathf.Abs(x) < 0.62f && y < 1.2f) continue;
                kit.Use("stone").Tint(new[] { "A79FA8", "968D98", "B4ABB2" }[(row * 5 + c * 3) % 3]).Box(V(x, y, 0), V(0.45f, 0.37f, 0.86f), default, 0.06f);
            }
            kit.Tint("8A7F88").Box(V(0, 0.05f, 0.3f), V(2.9f, 0.14f, 1.4f), default, 0.04f).Box(V(0, 2.1f, 0.06f), V(3f, 0.16f, 1.06f), default, 0.05f);
            kit.Tint("958B96").Box(V(0, 2.95f, -0.12f), V(1.9f, 1.6f, 0.6f), default, 0.06f, 0.78f);
            kit.Use("paint").Tint("2A2026").Box(V(0, 0.7f, -0.3f), V(1.4f, 1.2f, 0.1f), default, 0f);
            kit.Use("wood").Tint("5A3B28").Rod(V(-0.4f, 0.2f, 0.12f), V(0.4f, 0.26f, -0.06f), 0.09f, 0.08f, 8).Rod(V(-0.38f, 0.22f, -0.1f), V(0.42f, 0.2f, 0.12f), 0.09f, 0.08f, 8);
            foreach (var (x, h, w) in new[] { (-0.22f, 0.55f, 0.17f), (0.04f, 0.82f, 0.22f), (0.27f, 0.48f, 0.15f) })
            {
                kit.Use("bright#FF7A2A").Lathe(V(x, 0.26f, 0), 10, new[] { Kit.P(0, 0), Kit.P(w, h * 0.22f), Kit.P(w * 0.6f, h * 0.6f), Kit.P(0, h) });
                kit.Use("bright#FFD04A").Lathe(V(x, 0.26f, 0.08f), 8, new[] { Kit.P(0, 0), Kit.P(w * 0.55f, h * 0.16f), Kit.P(w * 0.3f, h * 0.4f), Kit.P(0, h * 0.62f) });
            }
        });

        static Transform Guest(Transform t, string name, Vector3 at, float yaw, float scale)
        {
            var snail = Set(M.Friend(name), Group("Guest", t, at, V(0, yaw, 0)), Vector3.zero, scale);
            Wobble(snail, 1.6f, V(0, 0, 1.2f), default, V(-0.012f, 0.022f, -0.012f), default, at.x);
            return snail;
        }

        static void Solid(Transform t, float degrees, float r, float w, float h, float d) => Box(t, Quaternion.Euler(0, degrees, 0) * V(0, 0, r) + V(0, h / 2f, 0), V(w, h, d), degrees);

        static GameObject ChiefRoom() => Room("Chief", "D9423A", kit =>
        {
            Rug(kit, V(0, 0, 0.6f), 2.5f, "C73A33");
            RoundTable(kit, V(0, 0, -0.9f), 1.35f, 1f);
            // 탁자 위: 지도, 책, 촛불
            kit.Use("paint").Tint("F3DFB0").Box(V(-0.1f, 1.06f, -0.8f), V(1.25f, 0.02f, 0.8f), V(0, 8, 0), 0f);
            foreach (var (x, z, tone) in new[] { (-0.4f, -0.68f, "7DBB4B"), (0.05f, -0.92f, "E8923A"), (0.28f, -0.6f, "4FB7E0"), (-0.18f, -1.02f, "8A5CC4") }) kit.Tint(tone).Ball(V(x, 1.07f, z), V(0.15f, 0.012f, 0.11f), default, 10, 4);
            kit.Tint("D9423A").Box(V(0.12f, 1.085f, -0.75f), V(0.26f, 0.012f, 0.05f), V(0, 45, 0), 0f).Box(V(0.12f, 1.085f, -0.75f), V(0.26f, 0.012f, 0.05f), V(0, -45, 0), 0f);
            kit.Tint("3F7FCB").Box(V(0.88f, 1.1f, -1.2f), V(0.42f, 0.1f, 0.56f), V(0, 22, 0), 0.02f).Tint("4FA35A").Box(V(0.87f, 1.2f, -1.18f), V(0.38f, 0.1f, 0.5f), V(0, -6, 0), 0.02f);
            kit.Tint("FFF6E2").Drum(V(-0.92f, 1.04f, -1.1f), 0.07f, 0.26f, 10, 0.01f); kit.Use("bright#FFC03A").Ball(V(-0.92f, 1.4f, -1.1f), V(0.05f, 0.09f, 0.05f), default, 8, 6);
            Stool(kit, V(-1.75f, 0, 0.1f), "D9423A", 2); Stool(kit, V(1.75f, 0, 0.1f), "D9423A", 5); Stool(kit, V(0, 0, 1.15f), "D9423A", 9);
            // 촌장 의자
            kit.Within(V(0, 0, -4.5f), 0f, () =>
            {
                kit.Use("paint").Tint("FFF1D6").Drum(V(0, 0, 0), 0.92f, 0.5f, 24, 0.1f, 1.02f).Tint("C73A33").Drum(V(0, 0.48f, 0), 1f, 0.2f, 24, 0.08f);
                kit.Tint("FFF1D6").Box(V(0, 1.7f, -0.85f), V(1.35f, 2.2f, 0.3f), default, 0.12f);
                kit.Cap(V(0, 2.65f, -0.75f), 1.35f, 0.85f, "D9423A", "EFD9A9", "FFF8E6", 8, 0.16f, 4, 0.1f, V(10, 0, 0));
            });
            Banner(kit, 180f, 3.42f, "C73A33", _ => { });
            Hearth(kit, -90f);
            Shelf(kit, 142f, 2.4f, 2.7f, 4, (r, c, at) => Books(kit, r, c, at, 0.36f)); Shelf(kit, -142f, 2.4f, 2.7f, 4, (r, c, at) => { if (r == 2 && c > 1 && c < 5) Jar(kit, at, 1f, bright[c]); else Books(kit, r + 5, c, at, 0.36f); });
            Around(kit, 90f, RoomR - 0.9f, () => { Desk(kit, Vector3.zero, 2.2f, 0.95f, 0.9f); kit.Use("wood").Tint("8D6244").Drum(V(0.4f, 1.02f, 0), 0.24f, 0.08f, 16, 0.02f).Rod(V(0.4f, 1.05f, 0), V(0.4f, 1.3f, 0), 0.03f, 0.03f, 6); kit.Use("paint").Ball(V(0.4f, 1.62f, 0), Vector3.one * 0.34f, V(0, 0, 20), 18, 12, d => Mathf.Sin(d.x * 5f + d.y * 3f) + Mathf.Cos(d.z * 6f - d.y * 2f) > 0.35f ? Kit.Hex("7DBB4B") : Kit.Hex("4F9FD8")); kit.Tint("F2C14E").Ring(V(0.4f, 1.62f, 0), 0.4f, 0.025f, V(90, 25, 0), 24, 6); kit.Tint("F3DFB0"); for (int i = 0; i < 3; i++) kit.Rod(V(-0.75f + i * 0.17f, 1.12f, -0.25f), V(-0.72f + i * 0.17f, 1.12f, 0.3f), 0.06f, 0.06f, 8); });
            Pot(kit, V(-3.4f, 0, 4.1f), 1f, 3); Pot(kit, V(3.4f, 0, 4.1f), 1.05f, 8);
        }, t =>
        {
            Guest(t, "Nomal", V(0, 0.68f, -4.4f), 0f, 0.95f);
            Box(t, V(0, 0.5f, -0.9f), V(2.2f, 1.05f, 2.2f)); Box(t, V(0, 1.2f, -4.7f), V(2f, 2.4f, 2f));
            Solid(t, -90f, RoomR - 0.6f, 3f, 2.2f, 1.3f); Solid(t, 142f, RoomR - 0.5f, 2.5f, 2.7f, 0.7f); Solid(t, -142f, RoomR - 0.5f, 2.5f, 2.7f, 0.7f); Solid(t, 90f, RoomR - 0.9f, 2.3f, 1f, 1f);
            Lamp(t, V(-RoomR + 1.5f, 0.9f, 0), Big.Hex("FF8A3A"), 5.5f, 6f);
        });

        static void Mesh_(Kit kit, Func<float, float, Vector3> at, int across, int along, string tone, float thick = 0.018f)
        {
            kit.Use("paint").Tint(tone);
            for (int i = 0; i <= across; i++) kit.Tube(Enumerable.Range(0, along + 1).Select(k => at((float)i / across, (float)k / along)).ToArray(), _ => thick, 4, null, false);
            for (int k = 0; k <= along; k++) kit.Tube(Enumerable.Range(0, across + 1).Select(i => at((float)i / across, (float)k / along)).ToArray(), _ => thick, 4, null, false);
        }

        static void HandNet(Kit kit, Vector3 at, Vector3 lean, string tone) => kit.Within(at, lean, Vector3.one, () =>
        {
            kit.Use("wood").Tint("B98A5E").Rod(V(0, 0, 0), V(0, 1.7f, 0), 0.04f, 0.035f, 7);
            kit.Use("paint").Tint(tone).Ring(V(0, 2.06f, 0), 0.36f, 0.035f, V(90, 0, 0), 20, 6);
            Mesh_(kit, (u, v) => { float a = u * Mathf.PI * 2f, k = Kit.Pow(1f - v * 0.94f, 0.55f) * 0.35f; return V(Mathf.Cos(a) * k, 2.06f + Mathf.Sin(a) * k - v * 0.2f, v * 0.62f); }, 12, 5, "FFF6E2", 0.009f);
        });

        static void Spool(Kit kit, Vector3 at, float s, string tone)
        {
            kit.Use("wood").Tint("C79A68").Drum(at, 0.17f * s, 0.05f * s, 14, 0.01f).Drum(at + V(0, 0.33f * s, 0), 0.17f * s, 0.05f * s, 14, 0.01f);
            kit.Use("paint").Tint(tone).Drum(at + V(0, 0.05f * s, 0), 0.135f * s, 0.28f * s, 14, 0.03f);
            for (int i = 1; i < 5; i++) kit.Tint(tone, 0.8f).Ring(at + V(0, (0.05f + i * 0.056f) * s, 0), 0.136f * s, 0.008f * s, default, 14, 4);
        }

        static GameObject NetRoom() => Room("Net", "3F7FCB", kit =>
        {
            Rug(kit, V(0, 0, 0.9f), 2.3f, "2F6DB8");
            // 짜다 만 그물이 걸린 작업대
            kit.Within(V(0, 0, -2.6f), 0f, () =>
            {
                Desk(kit, Vector3.zero, 4.2f, 1f, 1.3f);
                foreach (int s in new[] { -1, 1 }) kit.Use("wood").Tint("7A5238").Rod(V(1.75f * s, 1f, -0.45f), V(1.75f * s, 2.75f, -0.45f), 0.07f, 0.06f, 8);
                kit.Tint("8D6244").Rod(V(-1.95f, 2.7f, -0.45f), V(1.95f, 2.7f, -0.45f), 0.06f, 0.06f, 8);
                Mesh_(kit, (u, v) => V(Mathf.Lerp(-1.65f, 1.65f, u), 2.66f - v * 1.55f - 0.1f * Mathf.Sin(u * Mathf.PI) * (1f - v), -0.45f + v * v * 0.95f + 0.04f * Mathf.Sin(u * 11f)), 16, 9, "FFF3D9");
                Spool(kit, V(-1.55f, 1.06f, 0.3f), 1.1f, "E8603C"); Spool(kit, V(1.2f, 1.06f, 0.35f), 1.1f, "F2C14E"); Spool(kit, V(1.62f, 1.06f, 0.2f), 0.9f, "4FA35A");
                kit.Use("paint").Tint("8D97A6").Box(V(0.3f, 1.09f, 0.42f), V(0.5f, 0.03f, 0.05f), V(0, 24, 0), 0.01f).Tint("D9423A").Ring(V(0.6f, 1.09f, 0.3f), 0.07f, 0.02f, default, 12, 5);
                kit.Use("wood").Tint("C79A68").Box(V(-0.6f, 1.1f, 0.42f), V(0.62f, 0.04f, 0.1f), V(0, -14, 0), 0.02f);
            });
            Stool(kit, V(-0.9f, 0, -1.2f), "3F7FCB", 3); Stool(kit, V(1f, 0, -1.1f), "3F7FCB", 6);
            Shelf(kit, 138f, 2.4f, 2.6f, 4, (r, c, at) => Spool(kit, at, 1.15f, bright[(r * 3 + c * 2) % bright.Length]), 5);
            // 벽에 걸어 말리는 그물과 찌
            foreach (float a in new[] { -90f, 90f }) Around(kit, a, RoomR - 0.25f, () =>
            {
                kit.Use("wood").Tint("8D6244").Rod(V(-1.5f, 3.1f, 0.1f), V(1.5f, 3.1f, 0.1f), 0.06f, 0.06f, 8);
                Mesh_(kit, (u, v) => V(Mathf.Lerp(-1.4f, 1.4f, u) * (1f - 0.08f * v), 3.06f - v * 1.5f - 0.34f * Mathf.Sin(u * Mathf.PI * 2f + 0.6f) * v * 0.5f, 0.14f + 0.05f * Mathf.Sin(u * 9f + v * 4f)), 14, 8, a < 0 ? "F1E3BE" : "BFE3F2");
                for (int i = 0; i < 6; i++) kit.Use("paint").Tint(i % 2 == 0 ? "E8603C" : "FFF6E2").Ball(V(-1.2f + i * 0.48f, 1.5f - 0.17f * Mathf.Sin((i + 0.5f) / 6f * Mathf.PI * 2f + 0.6f), 0.2f), 0.12f, 10, 7);
            });
            // 잡이 그물 꽂이
            Around(kit, -138f, RoomR - 1f, () => { Barrel(kit, Vector3.zero, 0.5f, 0.95f); HandNet(kit, V(-0.15f, 0.3f, 0), V(-6, 20, 10), "3F7FCB"); HandNet(kit, V(0.18f, 0.3f, 0.05f), V(4, -40, -11), "E8603C"); HandNet(kit, V(0, 0.3f, -0.15f), V(-10, 170, 2), "4FA35A"); });
            Crate(kit, V(-3.6f, 0, 3.6f), 0.9f, 28f); Crate(kit, V(-4.4f, 0, 2.6f), 0.75f, 5f, "A87A50");
            for (int i = 0; i < 8; i++) kit.Use("paint").Tint(bright[i % 8]).Ball(V(-3.6f + (i % 3 - 1) * 0.24f, 0.98f + (i / 6) * 0.15f, 3.6f + (i / 3 % 2 - 0.5f) * 0.3f), 0.15f, 10, 7);
            Pot(kit, V(3.5f, 0, 4f), 1f, 5);
        }, t =>
        {
            Guest(t, "Water", V(2.9f, 0.02f, -1.7f), -48f, 1.05f);
            Box(t, V(0, 0.5f, -2.6f), V(4.3f, 1.1f, 1.4f));
            Solid(t, 138f, RoomR - 0.5f, 2.5f, 2.6f, 0.7f); Solid(t, -138f, RoomR - 1f, 1.1f, 1.2f, 1.1f); Box(t, V(-3.9f, 0.5f, 3.2f), V(1.8f, 1f, 1.6f), 40f);
        });

        static GameObject ShopRoom() => Room("Shop", "E8923A", kit =>
        {
            Rug(kit, V(0, 0, 1.2f), 2.1f, "D97A25");
            // 차양을 단 계산대
            kit.Within(V(0, 0, -1.9f), 0f, () =>
            {
                kit.Use("wood").Tint("B98A5E").Box(V(0, 0.52f, 0), V(4.6f, 1.04f, 0.95f), default, 0.05f).Tint("8D6244").Box(V(0, 1.08f, 0.03f), V(4.9f, 0.12f, 1.2f), default, 0.04f);
                for (int i = 0; i < 8; i++) kit.Tint("8D6244").Box(V(-2f + i * 0.571f, 0.5f, 0.49f), V(0.08f, 0.94f, 0.05f), default, 0.01f);
                foreach (int s in new[] { -1, 1 }) kit.Rod(V(2.25f * s, 0, -0.35f), V(2.25f * s, 3.2f, -0.35f), 0.09f, 0.08f, 8);
                kit.Beam(V(-2.4f, 3.16f, -0.35f), V(2.4f, 3.16f, -0.35f), 0.14f, 0.14f);
                kit.Use("paint").Awning(V(0, 3.32f, -0.4f), 5f, 1.5f, 0.55f, "F27A3C", "FFF4E0", 9);
                // 저울
                kit.Tint("F2C14E").Drum(V(1.3f, 1.14f, 0), 0.2f, 0.07f, 14, 0.02f).Rod(V(1.3f, 1.2f, 0), V(1.3f, 1.78f, 0), 0.03f, 0.03f, 6).Beam(V(0.85f, 1.8f, 0), V(1.75f, 1.72f, 0), 0.04f, 0.04f, 0.01f);
                foreach (var (x, y) in new[] { (0.87f, 1.44f), (1.73f, 1.36f) }) { kit.Tint("F2C14E").Lathe(V(x, y, 0), 14, new[] { Kit.P(0, 0), Kit.P(0.14f, 0.02f), Kit.P(0.2f, 0.09f), Kit.P(0.17f, 0.09f), Kit.P(0, 0.04f) }); foreach (int s in new[] { -1, 1 }) kit.Rod(V(x + 0.17f * s, y + 0.08f, 0), V(x, y + 0.36f, 0), 0.008f, 0.008f, 4); }
                kit.Tint("B98CFF").Ball(V(0.87f, 1.53f, 0), 0.08f, 9, 6).Tint("7DBB4B").Ball(V(1.73f, 1.45f, 0.02f), 0.09f, 9, 6);
                Jar(kit, V(-1.7f, 1.14f, 0.1f), 1.2f, "F2B731"); Jar(kit, V(-1.25f, 1.14f, -0.05f), 1.2f, "E8603C"); Jar(kit, V(-0.85f, 1.14f, 0.12f), 1f, "58B5B0");
            });
            Shelf(kit, 180f, 3.4f, 2.8f, 4, (r, c, at) =>
            {
                if ((r + c) % 3 == 0) Jar(kit, at, 1.2f, bright[(r * 2 + c) % 8]);
                else if ((r + c) % 3 == 1) { kit.Use("wood").Tint("A87449").Box(at + V(0, 0.1f, 0), V(0.42f, 0.2f, 0.4f), default, 0.03f); for (int i = 0; i < 5; i++) kit.Use("paint").Tint(bright[(r + c * 3) % 8]).Ball(at + V((i % 3 - 1) * 0.12f, 0.23f + i / 3 * 0.09f, (i % 2 - 0.5f) * 0.16f), 0.08f, 8, 6); }
                else Spool(kit, at, 1.05f, bright[(r * 3 + c) % 8]);
            }, 7);
            Shelf(kit, 128f, 2.2f, 2.4f, 3, (r, c, at) => { if (c % 2 == 0) Jar(kit, at, 1.4f, bright[(r + c) % 8]); else kit.Use("paint").Tint(bright[(r * 2 + c + 3) % 8], 0.95f).Lathe(at, 12, new[] { Kit.P(0, 0), Kit.P(0.2f, 0), Kit.P(0.22f, 0.2f), Kit.P(0.09f, 0.36f), Kit.P(0.14f, 0.46f), Kit.P(0, 0.44f) }); }, 5);
            Shelf(kit, -128f, 2.2f, 2.4f, 3, (r, c, at) => { if (c % 2 == 1) Jar(kit, at, 1.4f, bright[(r + c + 2) % 8]); else Egg(kit, at, 0.42f, "FFF4DF", bright[(r + c) % 8], false, r * 5 + c); }, 5);
            // 과일 상자와 통
            foreach (var (x, z, yaw, tone) in new[] { (-4.2f, 1.6f, 80f, "E8483C"), (-3.9f, 2.9f, 62f, "F6C445"), (4.2f, 1.6f, -80f, "7DBB4B"), (3.9f, 2.9f, -62f, "F28A3A") })
                kit.Within(V(x, 0, z), yaw, () => { kit.Use("wood").Tint("A67C52").Box(V(0, 0.34f, 0), V(1.1f, 0.68f, 0.85f), default, 0.03f).Tint("8D6244").Box(V(0, 0.66f, 0.42f), V(1.16f, 0.1f, 0.05f), default, 0.01f); for (int i = 0; i < 12; i++) kit.Use("paint").Tint(tone).Ball(V(-0.38f + i % 4 * 0.25f, 0.72f + (i % 3 == 1 ? 0.08f : 0f), -0.24f + i / 4 * 0.24f), 0.15f, 10, 7); });
            Barrel(kit, V(-2.5f, 0, 4.6f), 0.46f, 1.05f); Barrel(kit, V(2.5f, 0, 4.6f), 0.46f, 1.05f, "9A6A42");
        }, t =>
        {
            Guest(t, "Cheating", V(-0.1f, 0.45f, -3.2f), 0f, 1.1f);
            Box(t, V(0, 0.55f, -1.9f), V(4.9f, 1.15f, 1.2f)); Solid(t, 180f, RoomR - 0.5f, 3.5f, 2.8f, 0.7f); Solid(t, 128f, RoomR - 0.5f, 2.3f, 2.4f, 0.7f); Solid(t, -128f, RoomR - 0.5f, 2.3f, 2.4f, 0.7f);
            foreach (int s in new[] { -1, 1 }) { Box(t, V(4.05f * s, 0.4f, 2.25f), V(1.1f, 0.8f, 2.5f), -12f * s); Box(t, V(2.5f * s, 0.5f, 4.6f), V(0.9f, 1.05f, 0.9f)); }
        });

        static void StrawBed(Kit kit, Vector3 at, float yaw, string blanket, int seed) => kit.Within(at, yaw, () =>
        {
            kit.Use("wood").Tint("A5764C").Lathe(Vector3.zero, 28, new[] { Kit.P(0, 0), Kit.P(1.3f, 0), Kit.P(1.42f, 0.32f), Kit.P(1.26f, 0.34f), Kit.P(1.2f, 0.16f), Kit.P(0, 0.14f) });
            kit.Use("paint").Tint("E6C56E").Ball(V(0, 0.16f, 0), V(1.2f, 0.24f, 1.2f), default, 22, 8);
            var random = new System.Random(seed);
            for (int i = 0; i < 26; i++) { float a = i * 137.5f, r = 0.35f + 0.8f * (float)random.NextDouble(); var c = Quaternion.Euler(0, a, 0) * V(0, 0.3f, r); var d = Quaternion.Euler(0, a + 60f + 50f * (float)random.NextDouble(), 0) * V(0, 0.03f, 0.3f); kit.Use("wood").Tint(i % 2 == 0 ? "F0D78C" : "D2A94E").Rod(c - d, c + d, 0.022f, 0.016f, 4); }
            kit.Use("paint").Surface(16, 10, (u, v) => { float x = (u - 0.5f) * 2.3f, z = -0.25f - v * 1.02f, k = Mathf.Clamp01(1.32f - Mathf.Sqrt(x * x + z * z)); return V(x * (1f - v * 0.25f), 0.2f + 0.24f * Kit.Pow(k, 0.5f) + 0.02f * Mathf.Sin(x * 9f), z); }, (u, v) => Kit.Hex(blanket) * (Mathf.FloorToInt(v * 5f) % 2 == 0 ? 1f : 0.86f), false, false, 1);
        });

        static GameObject RestRoom() => Room("Rest", "8A5CC4", kit =>
        {
            Rug(kit, V(0, 0, 0.8f), 2.2f, "7A4CB4");
            StrawBed(kit, V(-3.7f, 0, -1.5f), 65f, "8A5CC4", 2); StrawBed(kit, V(0, 0, -4.2f), 0f, "58B5B0", 5); StrawBed(kit, V(3.7f, 0, -1.5f), -65f, "D9709C", 8);
            // 침대 옆 등과 약 선반
            foreach (var (x, z) in new[] { (-2.2f, -3.7f), (2.2f, -3.7f) })
            {
                kit.Use("wood").Tint("8D6244").Drum(V(x, 0, z), 0.4f, 0.72f, 16, 0.05f).Tint("C08F60").Drum(V(x, 0.7f, z), 0.48f, 0.08f, 18, 0.02f);
                kit.Use("glow#D9B8FF").Cap(V(x, 1.02f, z), 0.28f, 0.24f, "D9B8FF", "F0E2FF", "FFFFFF", 5, 0.16f, 3, 0.1f);
                kit.Use("paint").Tint("FFF1D6").Drum(V(x, 0.78f, z), 0.08f, 0.28f, 10, 0.01f);
            }
            Shelf(kit, 90f, 2.2f, 2.3f, 3, (r, c, at) => Jar(kit, at, r == 1 ? 1.1f : 1.35f, new[] { "8A5CC4", "58B5B0", "D9709C", "F2C14E" }[(r + c) % 4]), 5);
            // 물그릇
            kit.Use("stone").Tint("A79FA8").Lathe(V(-4.3f, 0, 1.9f), 22, new[] { Kit.P(0, 0), Kit.P(0.78f, 0), Kit.P(0.9f, 0.42f), Kit.P(0.74f, 0.44f), Kit.P(0.66f, 0.24f), Kit.P(0, 0.24f) });
            kit.Use("water#4FB7E0").Drum(V(-4.3f, 0.26f, 1.9f), 0.7f, 0.08f, 20, 0.01f);
            Banner(kit, 180f, 3.42f, "7A4CB4", k => SpiralIcon(k, "F6E6C2", 0.4f));
            // 별과 달 모빌
            for (int i = 0; i < 9; i++)
            {
                var at = Quaternion.Euler(0, i * 40f + 12f, 0) * V(0, 0, 3f) + V(0, 3.55f - 0.28f * (i % 3), 0);
                kit.Use("paint").Tint("E9DDBF").Rod(at, V(at.x, 4.75f, at.z), 0.01f, 0.01f, 4);
                kit.Use("glow#FFE9A8").Extrude(at + V(0, -0.14f, -0.03f), Enumerable.Range(0, 10).Select(k => { float a = k * Mathf.PI / 5f + Mathf.PI / 2f, r = k % 2 == 0 ? 0.17f : 0.09f; return new Vector2(Mathf.Cos(a) * r, Mathf.Sin(a) * r); }).ToArray(), 0.05f, V(0, i * 53f, 0), 0.01f, true);
            }
            Pot(kit, V(3.5f, 0, 4f), 1f, 2); Pot(kit, V(-3.5f, 0, 4.1f), 0.9f, 7);
        }, t =>
        {
            Guest(t, "Moon", V(-3.6f, 0.36f, -1.4f), 65f, 0.8f); Guest(t, "Wind", V(3.6f, 0.36f, -1.4f), -65f, 0.8f);
            foreach (var (x, z) in new[] { (-3.7f, -1.5f), (0f, -4.2f), (3.7f, -1.5f) }) { var bed = Group("Bed", t, V(x, 0.2f, z)).gameObject.AddComponent<CapsuleCollider>(); bed.radius = 1.3f; bed.height = 0.5f; Object.DestroyImmediate(bed); Box(t, V(x, 0.17f, z), V(2.3f, 0.34f, 2.3f), 45f); }
            foreach (int s in new[] { -1, 1 }) Box(t, V(2.2f * s, 0.5f, -3.7f), V(0.7f, 1f, 0.7f));
            Box(t, V(-4.3f, 0.2f, 1.9f), V(1.5f, 0.42f, 1.5f)); Solid(t, 90f, RoomR - 0.5f, 2.3f, 2.3f, 0.7f);
            Lamp(t, V(0, 1.5f, -3.4f), Big.Hex("C79BFF"), 6f, 4f);
        });

        static GameObject HatcheryRoom() => Room("Hatchery", "4FA35A", kit =>
        {
            Rug(kit, V(0, 0, 1.4f), 1.9f, "3B8C48");
            // 가운데 큰 둥지: 따뜻한 등 아래 큰 알
            kit.Use("stone").Tint("B4A79B").Drum(V(0, 0, -1.9f), 1.75f, 0.34f, 32, 0.08f).Tint("C4B8AA").Drum(V(0, 0.32f, -1.9f), 1.5f, 0.14f, 32, 0.05f);
            Egg(kit, V(0, 0.46f, -1.9f), 1.75f, "FFF4DF", "FF9DB6", true, 4);
            // 둘레의 작은 둥지 탁자
            string[] shells = { "E9F6FF", "FFF7D6", "F1E4FF", "E6F7DC", "FFE9DC", "FFF4DF" }, spots = { "6FB7EE", "F2A93C", "A67BE0", "6CBB58", "E8603C", "D9709C" };
            for (int i = 0; i < 6; i++) Around(kit, 75f + i * 42f, RoomR - 1.05f, () =>
            {
                kit.Use("wood").Tint("8D6244").Drum(V(0, 0, 0), 0.42f, 0.08f, 16, 0.02f).Drum(V(0, 0.05f, 0), 0.16f, 0.6f, 12, 0.03f).Tint("C08F60").Drum(V(0, 0.62f, 0), 0.72f, 0.1f, 22, 0.03f);
                Egg(kit, V(0, 0.72f, 0), 0.82f, shells[i], spots[i], true, i + 11);
                // 벽에서 나온 따뜻한 등
                kit.Use("wood").Tint("6E472D").Rod(V(0, 2.75f, -0.95f), V(0, 2.85f, 0), 0.045f, 0.04f, 7);
                kit.Use("paint").Tint("4FA35A").Lathe(V(0, 2.42f, 0), 16, new[] { Kit.P(0.42f, 0), Kit.P(0.44f, 0.03f), Kit.P(0.14f, 0.32f), Kit.P(0.06f, 0.42f), Kit.P(0, 0.42f) });
                kit.Use("bright#FFB35A").Ball(V(0, 2.46f, 0), V(0.2f, 0.16f, 0.2f), default, 12, 8);
            });
            // 온도계와 알 바구니
            kit.Within(V(-1.95f, 0, -0.4f), 25f, () => { kit.Use("wood").Tint("C79A68").Box(V(0, 0.95f, 0), V(0.34f, 1.7f, 0.1f), default, 0.05f).Box(V(0, 0.05f, 0), V(0.6f, 0.1f, 0.5f), default, 0.03f); kit.Use("paint").Tint("FFF6E2").Box(V(0, 1.05f, 0.055f), V(0.18f, 1.2f, 0.02f), default, 0f).Tint("E8483C").Box(V(0, 0.85f, 0.07f), V(0.06f, 0.8f, 0.02f), default, 0f).Ball(V(0, 0.42f, 0.07f), V(0.09f, 0.09f, 0.03f), default, 12, 7); for (int i = 0; i < 6; i++) kit.Tint("5E3C26").Box(V(0.06f, 0.6f + i * 0.17f, 0.068f), V(0.05f, 0.014f, 0.01f), default, 0f); });
            foreach (int s in new[] { -1, 1 }) kit.Within(V(3.3f * s, 0, 3.9f), 0f, () =>
            {
                kit.Use("wood").Tint("B98A5E").Lathe(Vector3.zero, 20, new[] { Kit.P(0, 0), Kit.P(0.5f, 0), Kit.P(0.66f, 0.42f), Kit.P(0.58f, 0.44f), Kit.P(0.5f, 0.2f), Kit.P(0, 0.2f) }).Tint("8D6244").Ring(V(0, 0.42f, 0), 0.62f, 0.06f, default, 24, 6).Ring(V(0, 0.2f, 0), 0.58f, 0.035f, default, 24, 5);
                for (int i = 0; i < 5; i++) Egg(kit, Quaternion.Euler(0, i * 72f, 0) * V(0, 0.2f, 0.27f), 0.42f, shells[i], spots[(i + 2) % 6], false, i + 30);
            });
            Banner(kit, 180f, 3.42f, "3B8C48", k => k.Use("paint").Tint("FFF6E2").Ball(V(0, -0.02f, 0), V(0.3f, 0.4f, 0.03f), default, 18, 10).Tint("4FA35A").Ball(V(0.08f, 0.1f, 0.03f), V(0.08f, 0.08f, 0.01f), default, 9, 5).Ball(V(-0.1f, -0.12f, 0.03f), V(0.07f, 0.07f, 0.01f), default, 9, 5));
        }, t =>
        {
            Guest(t, "Flower", V(2.35f, 0.02f, -0.5f), -40f, 0.95f);
            Box(t, V(0, 0.6f, -1.9f), V(2.9f, 1.4f, 2.9f), 45f); Box(t, V(0, 0.2f, -1.9f), V(3f, 0.46f, 3f));
            for (int i = 0; i < 6; i++) Solid(t, 75f + i * 42f, RoomR - 1.05f, 1.2f, 1.3f, 1.2f);
            foreach (int s in new[] { -1, 1 }) Box(t, V(3.3f * s, 0.3f, 3.9f), V(1.1f, 0.6f, 1.1f));
            Box(t, V(-1.95f, 0.9f, -0.4f), V(0.6f, 1.8f, 0.4f), 25f);
            Lamp(t, V(0, 2.6f, -1.6f), Big.Hex("FFB35A"), 6f, 6f);
        });
    }
}
