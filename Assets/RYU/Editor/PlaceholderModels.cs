using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
using static TinyWorld.TinyWorldAssets;

namespace TinyWorld
{
    static class PlaceholderModels
    {
        public static Material Of(Element e) => Toon("Element_" + e, ElementChart.Color(e), null, 0f, 0.08f);
        public static Material Bright(Element e) => Toon("Bright_" + e, Color.Lerp(ElementChart.Color(e), Palette.Gold, e == Element.Fire ? 0.35f : 0.08f), null, 0f, 0.4f);
        public static Material White => Toon("White", Palette.Cream);
        public static Material Black => Toon("Black", Palette.Ink);
        public static Material Flame => Toon("Flame", Palette.Gold, null, 0f, 0.7f, 0f);
        public static Material Wood => Toon("Wood", Palette.Wood);
        public static Material WoodDark => Toon("WoodDark", Palette.WoodDark);
        public static Material Stone => Toon("Stone", Palette.Stone);
        public static Material MossStone => Toon("MossStone", Palette.Stone, Palette.Leaf, 0.95f);
        public static Material DarkStone => Toon("DarkStone", Palette.StoneDark);
        public static Material Leaf => Toon("Leaf", Palette.Leaf);
        public static Material Foliage => Toon("Foliage", Color.Lerp(Palette.Leaf, Palette.GrassDark, 0.4f), Palette.GrassTip, 0.7f);
        public static Material Blossom => Toon("Blossom", Color.Lerp(Palette.Wind, Palette.GrassDark, 0.25f), Palette.Cream, 0.75f);
        public static Material Gold => Toon("Gold", Palette.Gold, null, 0f, 0.25f);
        public static Material Magic => Toon("MagicCrystal", Palette.Magic, Palette.Cream, 0.5f, 0.6f, 0f, new Vector2(0.3f, 1.1f));
        public static Material Glint => Toon("Glint", Palette.Cream, null, 0f, 1f, 0f);
        public static Material Blush => Toon("Blush", Color.Lerp(Palette.Danger, Palette.Cream, 0.35f), null, 0f, 0.1f, 0f);
        public static Material Lava => Material("Lava", "Water", m => { m.SetColor("_BaseColor", Palette.Fire); m.SetColor("_LineColor", Palette.Gold); m.SetColor("_EmissionColor", Palette.Fire.Bright(0.25f)); m.SetFloat("_Scale", 0.7f); m.SetFloat("_Speed", 0.3f); });
        public static Material Water => Material("Water", "Water", m => { m.SetColor("_BaseColor", Palette.Water); m.SetColor("_LineColor", Palette.Cream); m.SetFloat("_Scale", 0.9f); });
        public static Material Glass => Material("Glass", "Glass", m => { m.SetColor("_BaseColor", Color.Lerp(Palette.SkyMid, Palette.Cream, 0.5f).Alpha(0.07f)); m.SetColor("_RimColor", Palette.Cream.Alpha(0.6f)); m.SetFloat("_RimPower", 2.2f); });

        // 이슬 초원 마을과 같은 재질로 만든 모델. 이미 있는 프리팹은 속만 갈아 끼워 씬에 놓인 자리가 남는다
        static GameObject Meadow(string path, Action<Transform> build)
        {
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            return Keep(path, existing) ? existing : Big.PrefabAt(path, build);
        }

        static GameObject Model(string name, Action<Transform> build) => Prefab($"{Root}/Models/{name}.prefab", build);

        static void Eyes(Transform t, float x, float y, float z, float size, float turn = 14f)
        {
            foreach (int side in new[] { -1, 1 })
            {
                var eye = Group("Eye", t, V(x * side, y, z), V(0, turn * side, 0));
                Part("Ball", eye, Vector3.zero, V(size * 0.82f, size, size * 0.5f), Black);
                Part("Ball", eye, V(-0.16f * size, 0.2f * size, 0.21f * size), V(0.32f, 0.36f, 0.16f) * size, Glint);
                Part("Ball", eye, V(0.16f * size, -0.2f * size, 0.21f * size), V(0.16f, 0.18f, 0.1f) * size, Glint);
            }
        }

        static void Cheeks(Transform t, float x, float y, float z, float size, float turn)
        {
            foreach (int side in new[] { -1, 1 })
                Part("Ball", t, V(x * side, y, z), V(size, size * 0.6f, size * 0.25f), Blush, V(0, turn * side, 0));
        }

        /// folderPath를 주면 그 폴더의 FBX를 쓰고, height를 주면 모델 높이를 그 값에 맞춘다. turn은 앞을 +Z로 돌리는 각도.
        static GameObject Sculpted(string name, string source, float lift = 0f, string folderPath = null, float height = 0f, float turn = 180f) => Model(name, t =>
        {
            var folder = new[] { folderPath ?? "Assets/SDG/Fbx/" + source };
            T Find<T>(string filter) where T : UnityEngine.Object => AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(AssetDatabase.FindAssets(filter, folder)[0]));
            var parts = Find<GameObject>("t:Model").GetComponentsInChildren<MeshFilter>().ToLookup(f => f.name.Contains("Wings"));
            var bounds = parts[false].First().GetComponent<Renderer>().bounds;
            foreach (var part in parts[false]) bounds.Encapsulate(part.GetComponent<Renderer>().bounds);
            float scale = height > 0f ? height / Mathf.Max(bounds.size.y, 0.001f) : 1.15f;
            var place = Matrix4x4.Scale(Vector3.one * scale) * Matrix4x4.Rotate(Quaternion.Euler(0, turn, 0)) * Matrix4x4.Translate(-V(bounds.center.x, bounds.min.y, bounds.center.z));
            var paint = Toon(name + "Paint", Color.white);
            paint.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"{Root}/Materials/{name}Paint.png") ?? Find<Texture2D>("BaseMap t:Texture2D"));
            var body = Group("Body", t, V(0, lift, 0));
            if (lift > 0f) Wobble(body, 2.4f, V(3, 0, 0), V(0, 0.06f, 0));
            Part(Mesh(name, () => MeshFactory.Merged(parts[false], place)), body, Vector3.zero, Vector3.one, paint);
            if (!parts[true].Any()) return;
            foreach (int s in new[] { -1, 1 })
            {
                var hinge = V(0.3f * s, 0.3f, 0);
                var wing = Group("Wing", body, hinge);
                Wobble(wing, 5f, V(0, 0, 24 * s));
                Part(Mesh(name + (s < 0 ? "WingL" : "WingR"), () => MeshFactory.Merged(parts[true], Matrix4x4.Translate(-hinge) * place, s)), wing, Vector3.zero, Vector3.one, paint);
            }
        });

        public static GameObject VolcanoSnail() => Sculpted("VolcanoSnail", "Volcano");

        public static GameObject AppleSnail() => Sculpted("AppleSnail", "Nomal");

        public static GameObject SeaButterfly() => Sculpted("SeaButterfly", "Butterfly", 0.45f);

        public static GameObject TurbanSnail() => Sculpted("TurbanSnail", "Tire");

        /// 산호 왕달팽이: LMY 폴더의 FBX(SanHooKing)를 한 덩어리로 합쳐 발밑 원점, 높이 1.6으로 맞춘다.
        public static GameObject CoralKingSnail() => Sculpted("CoralKingSnail", null, 0f, "Assets/LMY/Snails/SanHooKing", 1.6f);

        /// 잊혀진 왕 왕팽이: SDG의 ForgotKingBoss FBX, 높이 1.6.
        public static GameObject ForgotKingSnail() => Sculpted("ForgotKingSnail", "ForGotKingBoss", 0f, null, 1.6f);

        public static GameObject Friend(string name) => AssetDatabase.LoadAssetAtPath<GameObject>($"{Root}/Models/Friends/{name}Snail.prefab");

        public static GameObject Crown() => Prefab($"{Root}/Prefabs/Crown.prefab", t =>
        {
            Wobble(t, 1f, default, V(0, 0.03f, 0), default, V(0, 40, 0));
            Part("Torus", t, V(0, 0.16f, 0), V(0.62f, 1.5f, 0.62f), Gold);
            for (int i = 0; i < 5; i++)
            {
                var turn = Quaternion.Euler(0, i * 72, 0);
                Part("Cone", t, turn * V(0, 0.18f, 0.27f), V(0.17f, 0.3f, 0.12f), Gold, (turn * Quaternion.Euler(12, 0, 0)).eulerAngles);
                Part("Ball", t, turn * V(0, 0.5f, 0.34f), 0.1f, Bright(Element.Fire));
            }
        });

        public static GameObject Saddle() => Prefab($"{Root}/Prefabs/Saddle.prefab", t =>
        {
            var cloth = Toon("SaddleCloth", Color.Lerp(Palette.Danger, Palette.Fire, 0.3f));
            Part("Ball", t, V(0, -0.06f, 0), V(0.86f, 0.22f, 0.78f), cloth);
            Part("Ball", t, V(0, 0.04f, 0), V(0.56f, 0.2f, 0.56f), Wood);
            Part("Ball", t, V(0, 0.16f, -0.27f), V(0.46f, 0.3f, 0.14f), WoodDark, V(-18, 0, 0));
            Part("Ball", t, V(0, 0.2f, 0.28f), V(0.12f, 0.26f, 0.12f), Gold);
            foreach (int s in new[] { -1, 1 })
            {
                Part("Rod", t, V(0.42f * s, -0.24f, 0.06f), V(0.05f, 0.34f, 0.05f), WoodDark, V(0, 0, 10 * s));
                Part("Torus", t, V(0.45f * s, -0.44f, 0.06f), V(0.18f, 0.5f, 0.18f), Gold, V(90, 0, 0));
            }
        });

        public static GameObject Egg() => Meadow($"{Root}/Prefabs/Egg.prefab", MeadowProps.Egg);

        public static GameObject Berry() => Prefab($"{Root}/Prefabs/Berry.prefab", t =>
        {
            Part("Ball", t, V(0, 0.3f, 0), V(1f, 0.66f, 0.95f), LeafDark);
            Part("Ball", t, V(0.26f, 0.36f, 0.1f), V(0.6f, 0.5f, 0.6f), Leaf);
            var fruit = Toon("BerryFruit", Palette.Danger, null, 0f, 0.25f);
            for (int i = 0; i < 8; i++)
            {
                var turn = Quaternion.Euler(-18 - i % 3 * 22, i * 45, 0);
                Part("Ball", t, V(0, 0.32f, 0) + Vector3.Scale(turn * Vector3.forward, V(0.54f, 0.4f, 0.52f)), 0.2f, fruit);
            }
        });

        public static GameObject Cake() => Prefab($"{Root}/Prefabs/Cake.prefab", t =>
        {
            Part("Rod", t, V(0, 0.04f, 0), V(1.2f, 0.05f, 1.2f), Leaf);
            for (int i = 0; i < 3; i++) Part("Ball", t, Quaternion.Euler(0, i * 120, 0) * V(0, 0.26f, 0.27f), V(0.5f, 0.42f, 0.5f), White);
            Part("Ball", t, V(0, 0.56f, 0), V(0.52f, 0.44f, 0.52f), White);
            Part("Ball", t, V(0, 0.7f, 0), V(0.44f, 0.24f, 0.44f), Gold);
            foreach (float a in new[] { 20f, 150f, 260f }) Part("Ball", t, Quaternion.Euler(0, a, 0) * V(0, 0.54f, 0.23f), V(0.12f, 0.3f, 0.1f), Gold);
        });

        public static GameObject Chest(bool open) => Meadow($"{Root}/Prefabs/{(open ? "ChestOpen" : "ChestClosed")}.prefab", t => MeadowProps.Chest(t, open));

        public static GameObject Prop(Element e) =>
            Meadow($"{Root}/Models/{(e == Element.Fire ? "LavaRock" : e == Element.Water ? "Spring" : e == Element.Wind ? "PinwheelTree" : "GreatTree")}.prefab", t => MeadowProps.Prop(e, t));

        static Material Bark => Toon("Bark", Color.Lerp(Palette.Wood, Palette.WoodDark, 0.3f));
        static Material LeafDark => Toon("LeafDark", Color.Lerp(Palette.Leaf, Palette.GrassDark, 0.6f));
        static Material LeafLight => Toon("LeafLight", Color.Lerp(Palette.Leaf, Palette.GrassTip, 0.6f));
        static Material Pink => Toon("Pink", Color.Lerp(Palette.Danger, Palette.Cream, 0.55f));
        static Material Coral => Toon("Coral", Color.Lerp(Palette.Fire, Palette.Danger, 0.5f));
        static Material Quartz => Toon("Quartz", Color.Lerp(Palette.Horizon, Palette.Cream, 0.55f), Palette.Cream, 0.5f, 0.15f, 0f, new Vector2(0.3f, 1.1f));
        static Material Pearl => Toon("Pearl", Color.Lerp(Palette.Water, Palette.Cream, 0.65f), null, 0f, 0.35f);
        static Material GlowOrb => Toon("GlowOrb", Color.Lerp(Palette.Gold, Palette.Cream, 0.25f), null, 0f, 0.8f);

        public static GameObject Nature(string name) => Meadow($"{Root}/Models/Nature{name}.prefab", t => MeadowProps.Nature(name, t));

        public static GameObject BlossomTree => Model("BlossomTree", t => FloraBuilder.Plant("Cherry_1/Pink", t, 0.55f));

        public static GameObject Mushroom => Meadow($"{Root}/Models/Mushroom.prefab", MeadowProps.Mushroom);

        public static Material Timber => WorldMapBuilder.Textured("Wood", Wood, 6f, 0.4f);
        public static Material DarkTimber => WorldMapBuilder.Textured("WoodDark", WoodDark, 6f, 0.4f);

        public static GameObject ShellHouse => Model("ShellHouse", t =>
        {
            Part("Rod", t, V(0, 1.1f, 0), V(4.5f, 2.9f, 4.5f), White);
            Part("Rod", t, V(0, 0.12f, 0), V(4.9f, 0.4f, 4.9f), WorldMapBuilder.Textured("Stone", Stone, 7f, 0.3f, 0.6f));
            Part("Whorl", t, V(0, 1.55f, 0), V(7.4f, 7.4f, 7.4f), Toon("HouseShell", Color.Lerp(Palette.Horizon, Palette.Earth, 0.4f)), V(0, 210, 0));
            Part("Arch", t, V(0, 0.28f, 2.18f), V(1.62f, 2.02f, 0.3f), DarkTimber);
            Part("Arch", t, V(0, 0.28f, 2.24f), V(1.28f, 1.82f, 0.3f), Timber);
            foreach (float x in new[] { -0.22f, 0.22f }) Part("Box", t, V(x, 1.12f, 2.4f), V(0.035f, 1.62f, 0.02f), DarkTimber);
            Part("Ball", t, V(0.42f, 1.02f, 2.44f), 0.14f, Gold);
            Part("Box", t, V(0, 0.12f, 2.75f), V(1.7f, 0.24f, 0.9f), WorldMapBuilder.Textured("Stone", Stone, 7f, 0.3f, 0.6f));
            foreach (int s in new[] { -1, 1 })
            {
                var window = Group("Window", t, V(0, 1.42f, 0), V(0, 52 * s, 0));
                Part("Rod", window, V(0, 0, 2.2f), V(0.96f, 0.22f, 0.96f), DarkTimber, V(90, 0, 0));
                Part("Rod", window, V(0, 0, 2.25f), V(0.74f, 0.2f, 0.74f), Flame, V(90, 0, 0));
                Part("Box", window, V(0, 0, 2.36f), V(0.06f, 0.74f, 0.04f), DarkTimber);
                Part("Box", window, V(0, 0, 2.36f), V(0.74f, 0.06f, 0.04f), DarkTimber);
            }
        });

        public static GameObject Lantern => Meadow($"{Root}/Models/Lantern.prefab", MeadowProps.Lantern);

        public static GameObject EmptyShells(Element e) => Meadow($"{Root}/Models/Shells{e}.prefab", t =>
            MeadowProps.EmptyShells(t, "Shells " + e, e == Element.None ? Color.Lerp(Palette.Horizon, Palette.Cream, 0.5f) : Color.Lerp(ElementChart.Color(e), Palette.Cream, 0.5f)));

        public static GameObject Boss() => Model("GiantSeaHare", t =>
        {
            var skin = Toon("SeaHareSkin", Color.Lerp(Color.Lerp(Palette.Wood, Palette.Shadow, 0.45f), Palette.Danger, 0.12f), Color.Lerp(Palette.Earth, Palette.Magic, 0.3f), 0.55f, 0f, 0f, new Vector2(0.15f, 0.7f));
            var flap = Toon("SeaHareFlap", Color.Lerp(Palette.Shadow, Palette.Magic, 0.35f));
            var rim = Toon("SeaHareRim", Color.Lerp(Palette.Magic, Palette.Cream, 0.35f), null, 0f, 0.15f);
            var spot = Toon("SeaHareSpot", Color.Lerp(Palette.Earth, Palette.Cream, 0.55f), null, 0f, 0.1f, 0f);
            Part("SnailBody", t, V(0, 0, 0), V(6.6f, 5.4f, 5.2f), skin);
            Part("Ball", t, V(0, 2.7f, -0.9f), V(3.7f, 3.4f, 5.2f), skin);
            var ink = Part("Ball", t, V(0, 4.25f, -1f), V(1.5f, 1.1f, 2f), Magic);
            Wobble(ink, 2.5f, default, default, V(0.07f, 0.1f, 0.07f));
            foreach (int s in new[] { -1, 1 })
            {
                var wing = Group(s < 0 ? "FlapL" : "FlapR", t, V(1.25f * s, 2.9f, -0.9f), V(0, 0, -20 * s));
                Part("Ball", wing, V(0.25f * s, 1.05f, 0), V(0.55f, 3f, 5f), rim);
                Part("Ball", wing, V(0.32f * s, 1f, 0), V(0.62f, 2.7f, 4.6f), flap);

                var ear = Group("Ear", t, V(0.75f * s, 3.3f, 2.5f), V(-6, 0, -20 * s));
                Wobble(ear, 1.7f, V(6, 0, 5), default, default, default, s);
                Part("Ball", ear, V(0, 1f, 0), V(0.85f, 2.6f, 0.65f), skin);
                Part("Ball", ear, V(0, 1.15f, 0.16f), V(0.48f, 1.9f, 0.42f), rim);
                var lip = Group("Lip", t, V(1f * s, 1.5f, 4.3f), V(70, 40 * s, 0));
                Wobble(lip, 2.3f, V(8, 0, 6), default, default, default, s);
                Part("Ball", lip, V(0, 0.5f, 0), V(1f, 1.7f, 0.5f), skin);

                Part("Ball", t, V(1.5f * s, 2.4f, 4.42f), V(0.62f, 0.7f, 0.42f), Black, V(0, 40 * s, 0));
                Part("Ball", t, V(1.58f * s, 2.55f, 4.62f), 0.17f, Glint);
                foreach (var at in new[] { V(2.45f, 1.4f, 2.3f), V(2.35f, 2.2f, 1.1f), V(2.42f, 1.1f, 0.2f), V(2.05f, 1f, -1.5f) }) Part("Ball", t, V(at.x * s, at.y, at.z), V(0.3f, 0.5f, 0.55f), spot);
            }
            Part("Ball", t, V(0, 1.35f, 4.93f), V(1.3f, 0.09f, 0.2f), Black);
        });

        public static GameObject Collector() => Model("Collector", t =>
        {
            var shirt = Toon("CollectorShirt", Palette.Cream);
            var vest = Toon("CollectorVest", Color.Lerp(Palette.Leaf, Palette.GrassDark, 0.5f));
            var trim = Toon("CollectorTrim", Color.Lerp(Palette.GrassDark, Palette.Ink, 0.35f));
            var shorts = Toon("CollectorShorts", Color.Lerp(Palette.Wood, Palette.Path, 0.25f));
            var straw = Toon("Straw", Color.Lerp(Palette.Gold, Palette.Path, 0.55f));
            var weave = Toon("StrawDark", Color.Lerp(Palette.Earth, Palette.Gold, 0.3f));
            var ribbon = Toon("HatRibbon", Color.Lerp(Palette.Danger, Palette.Fire, 0.4f));
            var skin = Toon("Skin", Color.Lerp(Palette.Horizon, Palette.Cream, 0.45f));
            var hair = Toon("Hair", Color.Lerp(Palette.Wood, Palette.Horizon, 0.25f));
            var iris = Toon("Iris", Color.Lerp(Palette.Leaf, Palette.Wind, 0.35f), null, 0f, 0.25f, 0f);
            var lip = Toon("Lip", Color.Lerp(Palette.Danger, Palette.WoodDark, 0.45f), null, 0f, 0f, 0f);
            foreach (int s in new[] { -1, 1 })
            {
                Part("Rod", t, V(0.16f * s, 0.035f, 0.06f), V(0.28f, 0.07f, 0.45f), trim);
                Part("Ball", t, V(0.16f * s, 0.11f, 0.06f), V(0.26f, 0.22f, 0.42f), WoodDark);
                Part("Rod", t, V(0.155f * s, 0.19f, -0.01f), V(0.21f, 0.14f, 0.23f), WoodDark);
                Part("Torus", t, V(0.155f * s, 0.26f, -0.01f), V(0.25f, 0.6f, 0.27f), Wood);
                for (int i = 0; i < 2; i++) Part("Rod", t, V(0.16f * s, 0.2f - i * 0.045f, 0.14f + i * 0.055f), V(0.03f, 0.13f, 0.03f), shirt, V(0, 0, 90));
                Part("Rod", t, V(0.15f * s, 0.3f, 0), V(0.17f, 0.08f, 0.17f), shirt);
                Part("Rod", t, V(0.15f * s, 0.33f, 0), V(0.15f, 0.16f, 0.15f), skin);
                Part("Rod", t, V(0.15f * s, 0.47f, 0), V(0.29f, 0.22f, 0.31f), shorts);
                Part("Rod", t, V(0.15f * s, 0.385f, 0), V(0.32f, 0.07f, 0.34f), Wood);
            }
            Part("Robe", t, V(0, 0.48f, 0), V(0.78f, 0.7f, 0.66f), shirt);
            Part("Robe", t, V(0, 0.52f, 0), V(0.86f, 0.62f, 0.78f), vest);
            Part("Torus", t, V(0, 0.56f, 0), V(0.88f, 0.5f, 0.8f), trim);
            Part("Torus", t, V(0, 0.76f, 0), V(0.7f, 0.9f, 0.64f), WoodDark);
            Part("Box", t, V(0, 0.76f, 0.32f), V(0.13f, 0.1f, 0.04f), Gold);
            Part("Box", t, V(0, 0.76f, 0.335f), V(0.07f, 0.045f, 0.03f), WoodDark);
            Part("Rod", t, V(0, 0.65f, 0.352f), V(0.05f, 0.16f, 0.03f), trim, V(-20, 0, 0));
            foreach (float y in new[] { 0.62f, 0.69f, 0.84f }) Part("Ball", t, V(0, y, y < 0.8f ? 0.62f - y * 0.4f : 0.27f), V(0.05f, 0.05f, 0.03f), Gold);
            foreach (int s in new[] { -1, 1 })
            {
                Part("Box", t, V(0.21f * s, 0.65f, 0.295f), V(0.15f, 0.12f, 0.05f), vest, V(-20, 34 * s, 0));
                Part("Box", t, V(0.21f * s, 0.7f, 0.29f), V(0.17f, 0.05f, 0.06f), trim, V(-20, 34 * s, 0));
                Part("Rod", t, V(0.165f * s, 0.95f, 0.205f), V(0.07f, 0.36f, 0.04f), Wood, V(-6, 30 * s, 0));
                Part("Box", t, V(0.168f * s, 0.9f, 0.225f), V(0.09f, 0.06f, 0.04f), Gold, V(-6, 30 * s, 0));
            }
            Part("Torus", t, V(0, 1.1f, 0.01f), V(0.44f, 1.4f, 0.44f), ribbon);
            Part("Drop", t, V(0.03f, 1.09f, 0.23f), V(0.11f, 0.24f, 0.05f), ribbon, V(168, 0, 16));
            Part("Drop", t, V(-0.03f, 1.09f, 0.23f), V(0.11f, 0.2f, 0.05f), ribbon, V(168, 0, -22));
            Part("Ball", t, V(0, 1.08f, 0.235f), V(0.1f, 0.09f, 0.08f), ribbon);
            foreach (int s in new[] { -1, 1 })
            {
                Vector3 shoulder = V(0.2f * s, 1.02f, 0), hand = s > 0 ? V(0.48f, 0.82f, 0.32f) : V(-0.44f, 0.64f, 0.1f);
                var arm = hand - shoulder;
                var along = Quaternion.FromToRotation(Vector3.up, arm).eulerAngles;
                Part("Rod", t, shoulder + arm * 0.45f, V(0.2f, arm.magnitude, 0.2f), shirt, along);
                Part("Rod", t, shoulder + arm * 0.84f, V(0.225f, 0.08f, 0.225f), vest, along);
                Part("Ball", t, hand, V(0.18f, 0.18f, 0.18f), skin);
                Part("Ball", t, hand + V(-0.07f * s, 0.05f, 0.04f), V(0.08f, 0.1f, 0.08f), skin);
            }
            var head = Group("Head", t, V(0, 1.35f, 0.03f));
            Wobble(head, 1.9f, V(2, 0, 2));
            Part("Ball", head, V(0, 0.02f, -0.05f), V(0.7f, 0.66f, 0.62f), hair);
            Part("Ball", head, V(0, 0, 0.03f), V(0.6f, 0.56f, 0.56f), skin);
            foreach (int s in new[] { -1, 1 })
            {
                var eye = Group("Eye", head, V(0.128f * s, -0.02f, 0.273f), V(0, 21 * s, 0));
                Part("Ball", eye, Vector3.zero, V(0.166f, 0.208f, 0.08f), Black);
                Part("Ball", eye, V(0, -0.034f, 0.016f), V(0.13f, 0.12f, 0.06f), iris);
                Part("Ball", eye, V(0, -0.004f, 0.026f), V(0.084f, 0.112f, 0.05f), Black);
                Part("Ball", eye, V(-0.03f, 0.048f, 0.036f), V(0.064f, 0.072f, 0.026f), Glint);
                Part("Ball", eye, V(0.034f, -0.046f, 0.038f), V(0.032f, 0.036f, 0.02f), Glint);
                Part("Drop", eye, V(0.06f * s, 0.052f, 0.005f), V(0.034f, 0.058f, 0.026f), Black, V(0, 0, -62 * s));
                Part("Drop", eye, V(0.048f * s, 0.08f, 0.005f), V(0.03f, 0.05f, 0.026f), Black, V(0, 0, -38 * s));
                Part("Ball", head, V(0.215f * s, -0.125f, 0.225f), V(0.11f, 0.066f, 0.03f), Blush, V(12, 42 * s, 0));
                Part("Drop", head, V(0.305f * s, 0.16f, 0.09f), V(0.13f, 0.4f, 0.17f), hair, V(180, 0, 7 * s));
            }
            Part("Ball", head, V(0, -0.075f, 0.304f), V(0.03f, 0.02f, 0.02f), Blush);
            Part("Dome", head, V(0, -0.118f, 0.287f), V(0.092f, 0.11f, 0.05f), lip, V(170, 0, 0));
            Part("Ball", head, V(0, -0.156f, 0.283f), V(0.05f, 0.026f, 0.04f), Blush);
            for (int i = 0; i < 5; i++)
            {
                float turn = -44f + i * 22f;
                Part("Drop", head, Quaternion.Euler(0, turn, 0) * V(0, 0.25f, 0.265f), V(0.15f, i % 2 == 0 ? 0.15f : 0.19f, 0.07f), hair, V(172, turn, 0));
            }
            for (int i = 0; i < 5; i++)
            {
                float turn = 116f + i * 32f;
                Part("Drop", head, Quaternion.Euler(0, turn, 0) * V(0, 0.02f, 0.24f) + V(0, 0, -0.05f), V(0.24f, 0.42f, 0.16f), hair, V(188, turn, 0));
            }
            var hat = Group("Hat", head, V(0, 0.2f, -0.03f), V(-9, 0, 0));
            Part("Rod", hat, Vector3.zero, V(1.22f, 0.06f, 1.22f), straw);
            Part("Torus", hat, Vector3.zero, V(1.26f, 0.8f, 1.26f), weave);
            Part("Torus", hat, V(0, 0.022f, 0), V(1.02f, 0.3f, 1.02f), weave);
            Part("Dome", hat, V(0, 0.01f, 0), V(0.72f, 0.78f, 0.72f), straw);
            Part("Torus", hat, V(0, 0.07f, 0), V(0.76f, 1.3f, 0.76f), ribbon);
            var flower = Group("Flower", hat, V(-0.24f, 0.11f, 0.3f), V(74, -38, 0));
            for (int i = 0; i < 5; i++) Part("Ball", flower, Quaternion.Euler(0, i * 72, 0) * V(0, 0, 0.058f), V(0.075f, 0.035f, 0.09f), shirt, V(0, i * 72, 0));
            Part("Ball", flower, V(0, 0.018f, 0), V(0.065f, 0.045f, 0.065f), Gold);
            foreach (int s in new[] { -1, 1 }) Part("Drop", flower, V(0.05f * s, -0.015f, -0.03f), V(0.07f, 0.16f, 0.03f), vest, V(90, 118 * s, 0));

            var net = Group("Net", t, V(0.5f, 0.82f, 0.34f), V(14, 0, -10));
            Part("Rod", net, V(0, 0.45f, 0), V(0.07f, 1.7f, 0.07f), Wood);
            for (int i = 0; i < 4; i++) Part("Rod", net, V(0, 0.13f + i * 0.045f, 0), V(0.088f, 0.036f, 0.088f), ribbon);
            Part("Ball", net, V(0, -0.41f, 0), V(0.1f, 0.08f, 0.1f), Gold);
            Part("Rod", net, V(0, 1.2f, 0), V(0.095f, 0.12f, 0.095f), Gold);
            Part("Torus", net, V(0, 1.63f, 0), V(0.8f, 0.8f, 0.8f), Gold, V(90, 0, 0));
            Part("Cone", net, V(0, 1.63f, 0), V(0.74f, 0.85f, 0.74f), NetCloth, V(-100, 0, 0));
        });

        public static Material NetCloth => Material("NetCloth", "Glass", m => { m.SetColor("_BaseColor", Palette.Cream.Alpha(0.28f)); m.SetColor("_RimColor", Palette.Cream.Alpha(0.85f)); m.SetFloat("_RimPower", 1.6f); m.SetFloat("_Hex", 1f); m.SetFloat("_Streak", 0f); });

        public static GameObject NetCover() => Prefab($"{Root}/Prefabs/NetCover.prefab", t =>
        {
            Part("Dome", t, Vector3.zero, V(2.7f, 4.4f, 2.7f), NetCloth);
            Part("Torus", t, V(0, 0.06f, 0), V(2.8f, 2f, 2.8f), Gold);
            Part("Rod", t, V(0, 0.1f, -2.1f), V(0.1f, 1.7f, 0.1f), Wood, V(90, 0, 0));
        });

        public static GameObject Jar() => Meadow($"{Root}/Prefabs/Jar.prefab", t => MeadowProps.Jar(t, Glass));

        public static GameObject Projectile() => Prefab($"{Root}/Prefabs/Projectile.prefab", t =>
        {
            Part("Ball", t, Vector3.zero, 0.3f, Glint);
            var trail = t.gameObject.AddComponent<TrailRenderer>();
            trail.time = 0.22f;
            trail.widthCurve = new AnimationCurve(new Keyframe(0, 0.55f), new Keyframe(1, 0));
            trail.minVertexDistance = 0.1f;
            trail.sharedMaterial = Effect("FxTrail", 3);
            trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var ps = Group("Halo", t).gameObject.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.startLifetime = 0.25f;
            main.startSpeed = 0.4f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.5f, 1.1f);
            main.maxParticles = 40;
            var emission = ps.emission;
            emission.rateOverTime = 45;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.05f;
            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.Linear(0, 1, 1, 0));
            ps.GetComponent<ParticleSystemRenderer>().sharedMaterial = Glow("GlowDot", 5);
            Lamp(t, Vector3.zero, Color.white, 5f, 3f);
        });
    }
}
