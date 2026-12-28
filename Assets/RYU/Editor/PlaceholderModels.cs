using System;
using UnityEditor;
using UnityEngine;
using static TinyWorld.TinyWorldAssets;

namespace TinyWorld
{
    /// 임시 모델. 전용 모델이 나오면 Models 폴더의 프리팹 내용만 바꾸면 된다. 발밑이 원점, 앞이 +Z.
    static class PlaceholderModels
    {
        public static Material Of(Element e) => Toon("Element_" + e, ElementChart.Color(e), null, 0f, 0.08f);
        public static Material Bright(Element e) => Toon("Bright_" + e, Color.Lerp(ElementChart.Color(e), Palette.Gold, e == Element.Fire ? 0.35f : 0.08f), null, 0f, 0.4f);
        public static Material White => Toon("White", Palette.Cream);
        public static Material Black => Toon("Black", Palette.Ink);
        public static Material Flame => Toon("Flame", Palette.Gold, null, 0f, 0.7f, 0f, false);
        public static Material Wood => Toon("Wood", Palette.Wood);
        public static Material WoodDark => Toon("WoodDark", Palette.WoodDark);
        public static Material Stone => Toon("Stone", Palette.Stone);
        public static Material MossStone => Toon("MossStone", Palette.Stone, Palette.Leaf, 0.95f);
        public static Material DarkStone => Toon("DarkStone", Palette.StoneDark);
        public static Material Leaf => Toon("Leaf", Palette.Leaf);
        public static Material Foliage => Toon("Foliage", Color.Lerp(Palette.Leaf, Palette.GrassDark, 0.4f), Palette.GrassTip, 0.7f);
        public static Material Blossom => Toon("Blossom", Color.Lerp(Palette.Wind, Palette.GrassDark, 0.25f), Palette.Cream, 0.75f);
        public static Material Gold => Toon("Gold", Palette.Gold, null, 0f, 0.25f);
        public static Material Magic => Toon("MagicCrystal", Palette.Magic, Palette.Cream, 0.5f, 0.6f, 0f, true, new Vector2(0.3f, 1.1f));
        public static Material Glint => Toon("Glint", Palette.Cream, null, 0f, 1f, 0f, false);
        public static Material Blush => Toon("Blush", Color.Lerp(Palette.Danger, Palette.Cream, 0.35f), null, 0f, 0.1f, 0f, false);
        public static Material Lava => Material("Lava", "Water", m => { m.SetColor("_BaseColor", Palette.Fire); m.SetColor("_LineColor", Palette.Gold); m.SetColor("_EmissionColor", Palette.Fire.Bright(0.25f)); m.SetFloat("_Scale", 0.7f); m.SetFloat("_Speed", 0.3f); });
        public static Material Water => Material("Water", "Water", m => { m.SetColor("_BaseColor", Palette.Water); m.SetColor("_LineColor", Palette.Cream); m.SetFloat("_Scale", 0.9f); });
        public static Material Glass => Material("Glass", "Glass", m => { m.SetColor("_BaseColor", Color.Lerp(Palette.SkyMid, Palette.Cream, 0.5f).Alpha(0.07f)); m.SetColor("_RimColor", Palette.Cream.Alpha(0.6f)); m.SetFloat("_RimPower", 2.2f); });

        static GameObject Model(string name, Action<Transform> build) => Prefab($"{Root}/Models/{name}.prefab", build);

        /// 큰 눈: 검은 눈동자와 반짝임 두 개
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

        public static GameObject Creature(Element e)
        {
            var main = Of(e);
            var bright = Bright(e);
            switch (e)
            {
                case Element.Fire:
                    return Model("FireLizard", t =>
                    {
                        var belly = Toon("FireBelly", Color.Lerp(Palette.Fire, Palette.Cream, 0.65f));
                        Part("Ball", t, V(0, 0.52f, -0.05f), V(0.78f, 0.74f, 1.05f), main);
                        Part("Ball", t, V(0, 0.44f, 0.08f), V(0.62f, 0.62f, 0.92f), belly);
                        var head = Group("Head", t, V(0, 0.98f, 0.42f));
                        Wobble(head, 1.7f, V(4, 0, 3));
                        Part("Ball", head, Vector3.zero, V(0.86f, 0.74f, 0.8f), main);
                        Part("Ball", head, V(0, -0.13f, 0.25f), V(0.56f, 0.36f, 0.5f), belly);
                        Eyes(head, 0.25f, 0.07f, 0.33f, 0.25f, 28f);
                        Cheeks(head, 0.31f, -0.1f, 0.27f, 0.15f, 42f);
                        foreach (int s in new[] { -1, 1 })
                        {
                            Part("Drop", head, V(0.32f * s, 0.12f, -0.12f), V(0.28f, 0.52f, 0.1f), bright, V(-25, 0, -58 * s));
                            Part("Ball", t, V(0.33f * s, 0.16f, 0.3f), V(0.27f, 0.34f, 0.32f), main);
                            Part("Ball", t, V(0.35f * s, 0.16f, -0.35f), V(0.3f, 0.34f, 0.34f), main);
                        }
                        for (int i = 0; i < 3; i++) Part("Drop", t, V(0, 0.8f - i * 0.05f, 0.05f - i * 0.23f), V(0.2f, 0.34f - i * 0.05f, 0.16f), bright, V(-28, 0, 0));
                        var tail = Group("Tail", t, V(0, 0.45f, -0.5f));
                        Wobble(tail, 3.2f, V(0, 16, 0));
                        Part("Ball", tail, V(0, 0.02f, -0.14f), V(0.36f, 0.34f, 0.5f), main);
                        Part("Ball", tail, V(0, 0.13f, -0.42f), V(0.24f, 0.24f, 0.4f), main, V(35, 0, 0));
                        var fire = Group("TailFlame", tail, V(0, 0.18f, -0.6f));
                        Wobble(fire, 11f, V(0, 0, 7), default, V(0.1f, 0.18f, 0.1f));
                        Part("Drop", fire, Vector3.zero, V(0.46f, 0.76f, 0.46f), bright);
                        Part("Drop", fire, V(0, -0.02f, 0.13f), V(0.26f, 0.46f, 0.26f), Flame);
                    });
                case Element.Water:
                    return Model("WaterDrop", t =>
                    {
                        var body = Group("Body", t);
                        Wobble(body, 3f, default, default, V(0.04f, -0.05f, 0.04f));
                        Part("Drop", body, V(0, 0.02f, 0), V(1.25f, 1.6f, 1.2f), Toon("WaterBody", Palette.Water, Color.Lerp(Palette.Water, Palette.Cream, 0.7f), 0.8f, 0.1f, 0f, true, new Vector2(0.45f, 1.05f)));
                        Part("Ball", body, V(0, 0.36f, 0.2f), V(0.82f, 0.62f, 0.72f), Toon("WaterBelly", Color.Lerp(Palette.Water, Palette.Cream, 0.72f)));
                        Eyes(body, 0.25f, 0.68f, 0.55f, 0.29f, 24f);
                        Cheeks(body, 0.4f, 0.5f, 0.49f, 0.17f, 38f);
                        foreach (int s in new[] { -1, 1 })
                        {
                            var fin = Group("Fin", body, V(0.5f * s, 0.55f, 0), V(0, 0, -70 * s));
                            Wobble(fin, 4.5f, V(0, 0, 16));
                            Part("Drop", fin, Vector3.zero, V(0.3f, 0.5f, 0.13f), bright);
                            Part("Ball", t, V(0.24f * s, 0.07f, 0.2f), V(0.32f, 0.18f, 0.42f), main);
                        }
                        for (int i = 0; i < 3; i++)
                        {
                            var bubble = Part("Ball", t, Quaternion.Euler(0, i * 120, 0) * V(0.62f, 1.15f + i * 0.13f, 0), 0.16f - i * 0.025f, bright);
                            Wobble(bubble, 1.8f, default, V(0, 0.14f, 0), default, default, i * 2f);
                        }
                    });
                case Element.Wind:
                    return Model("WindBird", t =>
                    {
                        var body = Group("Body", t, V(0, 0.82f, 0));
                        Wobble(body, 3.4f, V(3, 0, 0), V(0, 0.1f, 0));
                        Part("Ball", body, Vector3.zero, V(0.98f, 0.94f, 1f), main);
                        Part("Ball", body, V(0, -0.13f, 0.13f), V(0.78f, 0.68f, 0.8f), White);
                        Eyes(body, 0.25f, 0.13f, 0.38f, 0.24f, 30f);
                        Cheeks(body, 0.35f, -0.03f, 0.34f, 0.14f, 45f);
                        Part("Cone", body, V(0, 0.02f, 0.46f), V(0.2f, 0.26f, 0.15f), Gold, V(96, 0, 0));
                        for (int i = -1; i <= 1; i++)
                        {
                            Part("Drop", body, V(0.07f * i, 0.4f, 0.03f), V(0.15f, 0.42f - Mathf.Abs(i) * 0.1f, 0.09f), bright, V(-22, 0, -24 * i));
                            Part("Drop", body, V(0.1f * i, -0.06f, -0.4f), V(0.2f, 0.62f, 0.09f), i == 0 ? bright : main, V(-72, 0, -26 * i));
                        }
                        foreach (int s in new[] { -1, 1 })
                        {
                            var wing = Group("Wing", body, V(0.42f * s, 0.1f, -0.03f), V(0, 0, -78 * s));
                            Wobble(wing, 13f, V(0, 0, 34 * s));
                            Part("Drop", wing, V(0, -0.05f, 0), V(0.52f, 0.92f, 0.13f), main, V(0, 90, 0));
                            Part("Drop", wing, V(0.03f * s, -0.02f, -0.02f), V(0.34f, 0.7f, 0.15f), White, V(0, 90, 0));
                            Part("Ball", body, V(0.17f * s, -0.47f, 0.08f), V(0.13f, 0.12f, 0.22f), Gold);
                        }
                    });
                default:
                    return Model("StoneTurtle", t =>
                    {
                        var skin = Toon("TurtleSkin", Color.Lerp(Palette.Leaf, Palette.GrassTip, 0.45f));
                        Part("Dome", t, V(0, 0.36f, -0.1f), V(1.45f, 1.5f, 1.55f), Toon("TurtleShell", Palette.Earth, Palette.Leaf, 0.95f));
                        Part("Torus", t, V(0, 0.42f, -0.1f), V(1.52f, 2f, 1.62f), Toon("TurtleRim", Color.Lerp(Palette.Earth, Palette.Cream, 0.4f)));
                        Part("Ball", t, V(0, 0.38f, -0.1f), V(1.15f, 0.45f, 1.25f), skin);
                        for (int i = 0; i < 5; i++)
                        {
                            var at = Quaternion.Euler(0, i * 72 + 20, 0) * V(0, 0, 0.5f);
                            Part("Rock", t, V(at.x, 0.78f, at.z - 0.1f), V(0.34f, 0.24f, 0.34f), main, V(0, i * 50, 0));
                        }
                        var sprout = Group("Sprout", t, V(0, 1.06f, -0.1f));
                        Wobble(sprout, 2f, V(0, 0, 7));
                        Part("Rod", sprout, V(0, 0.12f, 0), V(0.07f, 0.28f, 0.07f), WoodDark);
                        foreach (int s in new[] { -1, 1 }) Part("Drop", sprout, V(0, 0.22f, 0), V(0.24f, 0.38f, 0.08f), Leaf, V(0, 0, -52 * s));
                        var head = Group("Head", t, V(0, 0.62f, 0.86f));
                        Wobble(head, 1.6f, V(5, 0, 3), V(0, 0.02f, 0.03f));
                        Part("Ball", head, Vector3.zero, V(0.66f, 0.6f, 0.62f), skin);
                        Eyes(head, 0.2f, 0.05f, 0.24f, 0.2f, 26f);
                        Cheeks(head, 0.25f, -0.09f, 0.21f, 0.12f, 42f);
                        foreach (int s in new[] { -1, 1 })
                        {
                            Part("Ball", t, V(0.52f * s, 0.18f, 0.42f), V(0.34f, 0.38f, 0.4f), skin);
                            Part("Ball", t, V(0.52f * s, 0.18f, -0.6f), V(0.34f, 0.38f, 0.4f), skin);
                        }
                        Part("Cone", t, V(0, 0.3f, -0.82f), V(0.2f, 0.32f, 0.2f), skin, V(-105, 0, 0));
                    });
            }
        }

        public static GameObject Prop(Element e)
        {
            var bright = Bright(e);
            switch (e)
            {
                case Element.Fire:
                    return Model("LavaRock", t =>
                    {
                        Part("Volcano", t, Vector3.zero, V(2.4f, 1.9f, 2.4f), DarkStone);
                        Part("Rod", t, V(0, 1.57f, 0), V(0.84f, 0.06f, 0.84f), Lava);
                        for (int i = 0; i < 4; i++) Part("Drop", t, Quaternion.Euler(0, i * 90 + 25, 0) * V(0, 0.75f, 0.68f), V(0.2f, 0.85f, 0.14f), bright, V(-24, i * 90 + 25, 0));
                        for (int i = 0; i < 5; i++) Part("Rock", t, Quaternion.Euler(0, i * 72, 0) * V(0, 0.14f, 1.15f), 0.45f + i % 2 * 0.2f, DarkStone, V(0, i * 60, 0));
                        var fire = Group("Fire", t, V(0, 1.6f, 0));
                        Wobble(fire, 9f, V(0, 0, 6), default, V(0.08f, 0.2f, 0.08f));
                        Part("Drop", fire, V(0, -0.08f, 0), V(0.6f, 0.95f, 0.6f), bright);
                        Part("Drop", fire, V(0, -0.1f, 0.12f), V(0.36f, 0.6f, 0.36f), Flame);
                    });
                case Element.Water:
                    return Model("Spring", t =>
                    {
                        for (int i = 0; i < 9; i++) Part(i % 2 == 0 ? "Rock" : "Boulder", t, Quaternion.Euler(0, i * 40, 0) * V(0, 0.18f, 1.12f), V(0.75f, 0.62f + i % 3 * 0.12f, 0.6f), MossStone, V(0, i * 40, 0));
                        Part("Rod", t, V(0, 0.2f, 0), V(2.1f, 0.24f, 2.1f), Water);
                        Part("Volcano", t, V(0, 0.1f, 0), V(0.95f, 0.8f, 0.95f), Stone);
                        var jet = Group("Jet", t, V(0, 0.7f, 0));
                        Wobble(jet, 5f, default, default, V(0.07f, 0.14f, 0.07f));
                        Part("Drop", jet, V(0, -0.1f, 0), V(0.5f, 1.05f, 0.5f), bright);
                        for (int i = 0; i < 5; i++)
                        {
                            var drop = Part("Drop", t, Quaternion.Euler(0, i * 72, 0) * V(0, 1.1f, 0.46f), 0.2f, bright);
                            Wobble(drop, 5f, default, V(0, 0.28f, 0), default, default, i * 1.3f);
                        }
                        foreach (int i in new[] { 0, 1 })
                        {
                            Part("Rod", t, V(0.55f - i * 1.15f, 0.34f, 0.45f - i * 0.8f), V(0.42f, 0.04f, 0.42f), Leaf);
                            Part("Drop", t, V(0.55f - i * 1.15f, 0.34f, 0.45f - i * 0.8f), V(0.18f, 0.24f, 0.18f), Blush);
                        }
                    });
                case Element.Wind:
                    return Model("PinwheelTree", t =>
                    {
                        Part("Cone", t, Vector3.zero, V(0.75f, 0.7f, 0.75f), White);
                        Part("Rod", t, V(0, 1.25f, 0), V(0.2f, 2.5f, 0.2f), White);
                        foreach (int s in new[] { -1, 1 })
                        {
                            Part("Rod", t, V(0.27f * s, 1.45f, 0), V(0.11f, 0.7f, 0.11f), White, V(0, 0, -48 * s));
                            Part("Ball", t, V(0.62f * s, 1.78f, 0), V(0.75f, 0.58f, 0.7f), Blossom);
                        }
                        var spin = Group("Pinwheel", t, V(0, 2.5f, 0.2f));
                        Wobble(spin, 1f, default, default, default, V(0, 0, 110));
                        for (int i = 0; i < 6; i++) Part("Drop", spin, Vector3.zero, V(0.52f, 1.15f, 0.12f), i % 2 == 0 ? Of(e) : bright, (Quaternion.Euler(0, 0, i * 60) * Quaternion.Euler(0, 24, 0)).eulerAngles);
                        Part("Ball", spin, V(0, 0, 0.06f), V(0.32f, 0.32f, 0.22f), Gold);
                    });
                default:
                    return Model("GreatTree", t =>
                    {
                        Tree(t, Foliage);
                        for (int i = 0; i < 5; i++) Part("Ball", t, Quaternion.Euler(0, i * 72 + 10, 0) * V(0, 1.85f + i % 2 * 0.45f, 1.08f), 0.26f, Of(Element.Fire));
                    });
            }
        }

        static void Tree(Transform t, Material leaves)
        {
            Part("Cone", t, Vector3.zero, V(1.15f, 1.2f, 1.15f), Wood);
            Part("Rod", t, V(0, 0.95f, 0), V(0.42f, 1.9f, 0.42f), Wood);
            Part("Rod", t, V(0.42f, 1.35f, 0.1f), V(0.2f, 1f, 0.2f), Wood, V(0, 0, -45));
            var crown = Group("Crown", t, V(0, 1.6f, 0));
            Wobble(crown, 1.1f, V(1.6f, 0, 1.6f));
            Part("Ball", crown, V(0, 1.05f, 0), V(2.2f, 1.9f, 2.2f), leaves);
            for (int i = 0; i < 5; i++)
            {
                var at = Quaternion.Euler(0, i * 72, 0) * V(0, 0.55f + i % 2 * 0.3f, 0.85f);
                Part("Ball", crown, at, V(1.35f, 1.15f, 1.35f), leaves);
            }
        }

        public static GameObject DecorTree => Model("DecorTree", t => Tree(t, Foliage));
        public static GameObject BlossomTree => Model("BlossomTree", t => Tree(t, Toon("BlossomLeaves", Color.Lerp(Palette.Magic, Palette.Danger, 0.35f), Palette.Cream, 0.65f)));

        public static GameObject Pine => Model("Pine", t =>
        {
            Part("Rod", t, V(0, 0.5f, 0), V(0.4f, 1.1f, 0.4f), WoodDark);
            var needles = Toon("PineLeaves", Palette.GrassDark, Palette.GrassTip, 0.55f, 0f, 0f, true, new Vector2(0.1f, 1f));
            for (int i = 0; i < 4; i++) Part("Cone", t, V(0, 0.7f + i * 0.75f, 0), V(2.3f - i * 0.5f, 1.5f, 2.3f - i * 0.5f), needles, V(0, i * 30, 0));
        });

        public static GameObject Mushroom => Model("Mushroom", t =>
        {
            Part("Rod", t, V(0, 0.35f, 0), V(0.26f, 0.75f, 0.26f), White);
            Part("Dome", t, V(0, 0.6f, 0), V(1f, 1f, 1f), Of(Element.Fire));
            for (int i = 0; i < 6; i++) Part("Ball", t, Quaternion.Euler(0, i * 60, 0) * V(0, 0.84f + i % 2 * 0.14f, 0.38f - i % 2 * 0.17f), V(0.17f, 0.1f, 0.17f), White, V(35, i * 60, 0));
        });

        public static GameObject MushroomHouse => Model("MushroomHouse", t =>
        {
            Part("Robe", t, Vector3.zero, V(5f, 3.6f, 5f), White);
            Part("Dome", t, V(0, 2.5f, 0), V(6.4f, 5.6f, 6.4f), Toon("HouseRoof", Color.Lerp(Palette.Magic, Palette.Danger, 0.25f), Palette.Cream, 0.18f));
            for (int i = 0; i < 9; i++) Part("Ball", t, Quaternion.Euler(0, i * 40, 0) * V(0, 3.7f + i % 3 * 0.55f, 2.62f - i % 3 * 0.6f), V(0.85f, 0.4f, 0.85f), White, V(55 - i % 3 * 12, i * 40, 0));
            Part("Box", t, V(0, 0.95f, 1.95f), V(1.2f, 1.9f, 0.35f), WoodDark, V(-10, 0, 0));
            Part("Ball", t, V(0.38f, 0.95f, 2.2f), 0.15f, Gold);
            foreach (int s in new[] { -1, 1 })
            {
                Part("Rod", t, V(1.35f * s, 1.55f, 1.25f), V(0.85f, 0.2f, 0.85f), WoodDark, V(80, 46 * s, 0));
                Part("Rod", t, V(1.39f * s, 1.56f, 1.29f), V(0.66f, 0.2f, 0.66f), Flame, V(80, 46 * s, 0));
            }
            Part("Rod", t, V(1.4f, 5.1f, -0.4f), V(0.6f, 1.6f, 0.6f), Stone, V(0, 0, -8));
        });

        public static GameObject Lantern => Model("Lantern", t =>
        {
            Part("Rod", t, V(0, 1.2f, 0), V(0.16f, 2.4f, 0.16f), WoodDark);
            Part("Rod", t, V(0.28f, 2.35f, 0), V(0.11f, 0.75f, 0.11f), WoodDark, V(0, 0, 90));
            var lamp = Group("Swing", t, V(0.55f, 2.3f, 0));
            Wobble(lamp, 1.6f, V(0, 0, 7));
            Part("Cone", lamp, V(0, -0.2f, 0), V(0.5f, 0.24f, 0.5f), WoodDark);
            Part("Ball", lamp, V(0, -0.38f, 0), V(0.36f, 0.42f, 0.36f), Flame);
            Part("Rod", lamp, V(0, -0.6f, 0), V(0.34f, 0.08f, 0.34f), WoodDark);
        });

        public static GameObject CrystalCluster(Element e) => Model("Crystal" + e, t =>
        {
            var m = Toon("Crystal_" + e, ElementChart.Color(e), Palette.Cream, 0.7f, 0.25f, 0f, true, new Vector2(0.2f, 1.1f));
            for (int i = 0; i < 5; i++)
                Part("Crystal", t, Quaternion.Euler(0, i * 78, 0) * V(0, -0.1f, i == 0 ? 0f : 0.35f), V(1.1f, 1.9f - i * 0.25f, 1.1f), m, i == 0 ? Vector3.zero : V(24, i * 78, 0));
        });

        public static GameObject Boss() => Model("AncientGiant", t =>
        {
            var rock = Toon("GiantRock", Color.Lerp(Palette.Stone, Palette.StoneDark, 0.4f), Palette.Leaf, 0.9f);
            var dark = DarkStone;
            var rune = Toon("GiantEye", Color.Lerp(Palette.Gold, Palette.Fire, 0.25f), null, 0f, 0.9f, 0f, false);
            Part("Boulder", t, V(0, 3.35f, 0), V(5f, 3.9f, 3.6f), rock);
            Part("Rock", t, V(0, 2.05f, 0), V(3.2f, 1.9f, 2.6f), dark);
            Part("Ball", t, V(0, 3.5f, 1.32f), V(1.15f, 1.15f, 0.5f), dark);
            var core = Part("Crystal", t, V(0, 3.05f, 1.45f), V(1.15f, 0.95f, 0.8f), rune);
            Wobble(core, 2.5f, default, default, V(0.08f, 0.08f, 0.08f));
            var head = Group("Head", t, V(0, 5.15f, 0.55f));
            Wobble(head, 1.3f, V(3, 6, 0));
            Part("Box", head, Vector3.zero, V(1.9f, 1.55f, 1.6f), rock);
            Part("Box", head, V(0, 0.32f, 0.68f), V(1.95f, 0.42f, 0.55f), dark, V(8, 0, 0));
            Part("Box", head, V(0, -0.55f, 0.42f), V(1.45f, 0.7f, 1.1f), dark);
            foreach (int s in new[] { -1, 1 })
            {
                Part("Ball", head, V(0.44f * s, 0.02f, 0.78f), V(0.42f, 0.26f, 0.2f), rune, V(0, 0, 14 * s));
                Part("Crystal", head, V(0.85f * s, 0.45f, -0.1f), V(1.1f, 1.7f, 1.1f), Magic, V(-10, 0, -32 * s));
                for (int i = 0; i < 2; i++) Part("Drop", head, V(0.32f * s * (1 - i * 0.5f), -0.7f, 0.95f - i * 0.05f), V(0.42f, 1f, 0.24f), Leaf, V(180, 0, 8 * s));

                var arm = Group(s < 0 ? "ArmL" : "ArmR", t, V(2.35f * s, 4.3f, 0.1f));
                Part("Rock", arm, V(0.2f * s, 0.05f, 0), V(2.4f, 2f, 2.3f), rock);
                Part("Boulder", arm, V(0.42f * s, -1.35f, 0.1f), V(1.5f, 2.2f, 1.5f), dark);
                Part("Rock", arm, V(0.5f * s, -2.85f, 0.25f), V(2.1f, 2.2f, 2.1f), rock);
                Part("Torus", arm, V(0.46f * s, -1.95f, 0.17f), V(1.75f, 2.6f, 1.75f), rune);
                Part("Crystal", arm, V(0.55f * s, 0.55f, -0.35f), V(1f, 1.5f, 1f), Magic, V(-20, 0, -28 * s));

                Part("Box", t, V(1.05f * s, 1.15f, 0), V(1.35f, 1.9f, 1.5f), dark);
                Part("Box", t, V(1.1f * s, 0.36f, 0.25f), V(1.75f, 0.75f, 2.2f), rock);
            }
            // 등과 어깨에 자란 나무가 오랜 세월을 보여준다.
            var pine = Group("Pine", t, V(-1.5f, 4.9f, -0.7f), V(-8, 0, 12));
            pine.localScale = Vector3.one * 0.62f;
            PrefabUtility.InstantiatePrefab(Pine, pine);
            var tree = Group("Tree", t, V(0.9f, 4.85f, -0.95f), V(-14, 0, -8));
            tree.localScale = Vector3.one * 0.55f;
            PrefabUtility.InstantiatePrefab(DecorTree, tree);
        });

        public static GameObject Wizard() => Model("Wizard", t =>
        {
            var robe = Toon("Robe", Color.Lerp(Palette.Magic, Palette.Shadow, 0.45f));
            var cape = Toon("Cape", Color.Lerp(Palette.Shadow, Palette.Ink, 0.25f));
            var skin = Toon("Skin", Color.Lerp(Palette.Horizon, Palette.Cream, 0.45f));
            var hair = Toon("Hair", Color.Lerp(Palette.Wood, Palette.Horizon, 0.25f));
            foreach (int s in new[] { -1, 1 }) Part("Ball", t, V(0.17f * s, 0.09f, 0.08f), V(0.27f, 0.2f, 0.42f), WoodDark);
            Part("Robe", t, V(0, 0.08f, 0), V(1.12f, 1.05f, 1f), robe);
            Part("Torus", t, V(0, 0.15f, 0), V(1.14f, 0.7f, 1.02f), Gold);
            Part("Torus", t, V(0, 0.62f, 0), V(0.82f, 1.1f, 0.74f), WoodDark);
            Part("Box", t, V(0, 0.62f, 0.36f), V(0.17f, 0.15f, 0.07f), Gold);
            var back = Group("Cape", t, V(0, 1.05f, -0.14f), V(9, 0, 0));
            Wobble(back, 2.6f, V(5, 0, 2));
            Part("Drop", back, V(0, 0.08f, -0.06f), V(1.15f, 1.15f, 0.24f), cape, V(180, 0, 0));
            foreach (int s in new[] { -1, 1 })
            {
                Part("Drop", t, V(0.27f * s, 1.02f, 0.02f), V(0.3f, 0.55f, 0.3f), robe, V(s > 0 ? 128 : 150, 0, s > 0 ? 30 : -26));
                Part("Ball", t, s > 0 ? V(0.48f, 0.82f, 0.32f) : V(-0.42f, 0.62f, 0.1f), 0.18f, skin);
            }
            var head = Group("Head", t, V(0, 1.35f, 0.03f));
            Wobble(head, 1.9f, V(2, 0, 2));
            Part("Ball", head, V(0, 0.02f, -0.05f), V(0.7f, 0.66f, 0.62f), hair);
            Part("Ball", head, V(0, 0, 0.03f), V(0.6f, 0.56f, 0.56f), skin);
            Eyes(head, 0.13f, 0f, 0.27f, 0.14f, 20f);
            Cheeks(head, 0.2f, -0.09f, 0.24f, 0.1f, 36f);
            Part("Hat", head, V(0, 0.2f, 0), V(0.95f, 1.05f, 0.95f), robe, V(-7, 0, 0));
            Part("Torus", head, V(0, 0.32f, -0.02f), V(0.7f, 1.1f, 0.7f), Gold, V(-7, 0, 0));
            Part("Crystal", head, V(0, 0.27f, 0.33f), V(0.24f, 0.2f, 0.18f), Magic);
            // 지팡이
            var staff = Group("Staff", t, V(0.5f, 0.05f, 0.36f), V(6, 0, -3));
            Part("Rod", staff, V(0, 0.85f, 0), V(0.08f, 1.65f, 0.08f), Wood);
            Part("Torus", staff, V(0, 1.86f, 0), V(0.52f, 0.7f, 0.52f), Gold, V(90, 0, 0));
            var gem = Group("Gem", staff, V(0, 1.72f, 0));
            Wobble(gem, 2.2f, default, V(0, 0.03f, 0), default, V(0, 90, 0));
            Part("Crystal", gem, Vector3.zero, V(0.5f, 0.32f, 0.5f), Magic);
        });

        public static GameObject Jar() => Prefab($"{Root}/Prefabs/Jar.prefab", t =>
        {
            Part("Dome", t, V(0, 0.03f, 0), V(0.98f, 0.14f, 0.98f), Leaf);
            Part("Rod", t, V(0, 0.05f, 0), V(0.96f, 0.07f, 0.96f), WoodDark);
            Part("Jar", t, Vector3.zero, Vector3.one, Glass);
            Part("Rod", t, V(0, 1.08f, 0), V(0.8f, 0.17f, 0.8f), Wood);
            Part("Torus", t, V(0, 0.95f, 0), V(0.88f, 0.9f, 0.88f), Gold);
            var content = Group("Content", t, V(0, 0.09f, 0));
            t.gameObject.AddComponent<JarView>().content = content;
        });

        public static GameObject Projectile() => Prefab($"{Root}/Prefabs/Projectile.prefab", t =>
        {
            Part("Ball", t, Vector3.zero, 0.3f, Glint);
            var trail = t.gameObject.AddComponent<TrailRenderer>();
            trail.time = 0.22f;
            trail.widthCurve = new AnimationCurve(new Keyframe(0, 0.55f), new Keyframe(1, 0));
            trail.minVertexDistance = 0.1f;
            trail.sharedMaterial = Glow("GlowTrail", 2);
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
            ps.GetComponent<ParticleSystemRenderer>().sharedMaterial = Glow("GlowDot", 0);
            Lamp(t, Vector3.zero, Color.white, 5f, 3f);
        });
    }
}
