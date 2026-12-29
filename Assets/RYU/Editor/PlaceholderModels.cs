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

        class Face
        {
            public Vector3 body = Vector3.one;
            public float horn = 0.34f, lean = 14f, stalkEye, eye = 0.1f, lid, smile = 0.34f;
            public bool feelers, blind;
        }

        static GameObject Snail(string name, Color skin, Face face, Action<Transform> dress, float lift = 0f) => Model(name, t =>
        {
            var body = Group("Body", t, V(0, lift, 0));
            if (lift > 0f) Wobble(body, 2.4f, V(3, 0, 0), V(0, 0.06f, 0));
            var m = Toon(name + "Skin", skin);
            Vector3 On(float x, float y, float z) => Vector3.Scale(V(x, y, z), face.body);
            Part("SnailBody", body, Vector3.zero, face.body, m);
            foreach (int s in new[] { -1, 1 })
            {
                var horn = Group("Horn", body, On(0.17f * s, 0.6f, 0.62f), V(8, 0, -face.lean * s));
                Wobble(horn, 2.1f, V(5, 0, 4), default, default, default, s);
                float top = face.horn * 0.68f;
                Part("Ball", horn, V(0, face.horn * 0.24f, 0), V(0.12f, face.horn, 0.12f), m);
                if (face.stalkEye > 0f)
                {
                    float size = face.stalkEye;
                    Part("Ball", horn, V(0, top, 0), size * 1.18f, m);
                    Part("Ball", horn, V(0, top, size * 0.42f), V(0.78f, 0.86f, 0.5f) * size, Black);
                    Part("Ball", horn, V(-0.16f * size, top + 0.16f * size, size * 0.62f), size * 0.26f, Glint);
                    if (face.lid > 0f) Part("Ball", horn, V(0, top + size * 0.34f, size * 0.16f), V(1.3f, face.lid * 1.5f, 1.24f) * size, m);
                }
                else if (face.blind) Part("Ball", body, On(0.22f * s, 0.42f, 0.855f), V(0.15f, 0.024f, 0.07f), Black, V(0, 40 * s, 14 * s));
                else
                {
                    Part("Ball", body, On(0.225f * s, 0.43f, 0.85f), V(0.9f, 1f, 0.7f) * face.eye, Black, V(0, 40 * s, 0));
                    Part("Ball", body, On(0.235f * s, 0.43f, 0.85f) + V(-0.12f * face.eye, 0.22f * face.eye, 0.3f * face.eye), face.eye * 0.3f, Glint);
                }
                if (face.feelers) Part("Ball", body, On(0.13f * s, 0.18f, 0.96f), V(0.085f, 0.085f, 0.2f), m, V(24, 26 * s, 0));
            }
            if (face.smile > 0f) Part("Ball", body, On(0, 0.27f, 0.87f), V(face.smile, 0.026f, 0.2f), Black);
            dress(body);
        });

        static void Shell(Transform t, Vector3 at, Vector3 size, float yaw, float tilt, Material material)
        {
            var shell = Group("Shell", t, at, (Quaternion.Euler(0, yaw, 0) * Quaternion.Euler(0, 0, tilt - 90f)).eulerAngles);
            var turn = Quaternion.Euler(0, 216, 0);
            Part("Whorl", shell, turn * V(0, -0.24f * size.y, 0), size, material, turn.eulerAngles);
        }

        static GameObject Sculpted(string name, string source, float lift = 0f) => Model(name, t =>
        {
            const float scale = 1.15f;
            var folder = new[] { "Assets/SDG/Fbx/" + source };
            T Find<T>(string filter) where T : UnityEngine.Object => AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(AssetDatabase.FindAssets(filter, folder)[0]));
            var parts = Find<GameObject>("t:Model").GetComponentsInChildren<MeshFilter>().ToLookup(f => f.name.Contains("Wings"));
            var bounds = parts[false].First().GetComponent<Renderer>().bounds;
            foreach (var part in parts[false]) bounds.Encapsulate(part.GetComponent<Renderer>().bounds);
            var place = Matrix4x4.Scale(Vector3.one * scale) * Matrix4x4.Rotate(Quaternion.Euler(0, 180, 0)) * Matrix4x4.Translate(-V(bounds.center.x, bounds.min.y, bounds.center.z));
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

        public static GameObject DesertSnail() => Snail("DesertSnail", Color.Lerp(Palette.Horizon, Palette.Fire, 0.14f), new Face { body = V(1.04f, 0.9f, 0.95f), horn = 0.42f, stalkEye = 0.2f, lid = 0.62f, smile = 0.2f }, t =>
        {
            Shell(t, V(0, 0.84f, -0.22f), V(1.32f, 1.5f, 1.32f), -12f, 24f, Toon("DesertShell", Color.Lerp(Palette.Path, Palette.Cream, 0.25f)));
        });

        public static GameObject AppleSnail() => Sculpted("AppleSnail", "Nomal");

        public static GameObject ConeSnail() => Snail("ConeSnail", Color.Lerp(Palette.SkyMid, Palette.Cream, 0.2f), new Face { body = V(0.86f, 0.94f, 1.08f), horn = 0.28f, lean = 26f, eye = 0.085f, smile = 0f }, t =>
        {
            var shell = Group("Shell", t, V(0, 0.2f, -0.12f), V(-14, 0, 0));
            shell.localScale = V(1.12f, 1.36f, 1.12f);
            Part("ShellCone", shell, Vector3.zero, Vector3.one, White);
            Part("ConeBands", shell, Vector3.zero, Vector3.one, Toon("WaterBand", Palette.Water, null, 0f, 0f, 0f, false));
            Part("Cone", t, V(0, 0.36f, 0.93f), V(0.16f, 0.24f, 0.16f), Toon("ConeSnailSkin", Color.Lerp(Palette.SkyMid, Palette.Cream, 0.2f)), V(88, 0, 0));
        });

        public static GameObject VioletSnail() => Snail("VioletSnail", Color.Lerp(Palette.Wind, Palette.Cream, 0.5f), new Face { body = V(0.94f, 1.04f, 0.9f), horn = 0.26f, blind = true, smile = 0.16f }, t =>
        {
            Shell(t, V(0, 0.82f, -0.18f), V(1.2f, 2f, 1.2f), -20f, 38f, Toon("VioletShell", Palette.Magic));
            var foam = Toon("Foam", Color.Lerp(Color.Lerp(Palette.Magic, Palette.SkyMid, 0.45f), Palette.Cream, 0.35f));
            for (int i = 0; i < 7; i++)
            {
                var at = Quaternion.Euler(0, i * 360f / 7f + 12f, 0) * V(0, -0.12f, 0.48f);
                var bubble = Part("Ball", t, V(at.x, at.y, at.z * 1.35f), 0.44f + i % 2 * 0.06f, foam);
                Wobble(bubble, 2.2f, default, default, V(0.06f, 0.06f, 0.06f), default, i);
                Part("Ball", t, V(at.x * 1.25f, at.y + 0.13f, at.z * 1.6f), 0.08f, Glint);
            }
        }, 0.36f);

        public static GameObject SeaButterfly() => Sculpted("SeaButterfly", "Butterfly", 0.45f);

        public static GameObject SwingSnail() => Snail("SwingSnail", Color.Lerp(Palette.Horizon, Palette.Cream, 0.45f), new Face { body = V(0.88f, 1.08f, 0.96f), horn = 0.56f, lean = 20f, stalkEye = 0.24f, smile = 0.26f }, t =>
        {
            Shell(t, V(0, 0.98f, -0.24f), V(1.55f, 1.3f, 1.55f), 0f, 8f, Toon("SwingShell", Palette.Earth));
        });

        public static GameObject GiantSnail() => Snail("GiantAfricanSnail", Color.Lerp(Palette.Earth, Palette.Horizon, 0.45f), new Face { body = V(1.2f, 1.02f, 1.06f), horn = 0.46f, stalkEye = 0.18f, smile = 0.46f, feelers = true }, t =>
        {
            var shell = Group("Shell", t, V(0, 0.2f, -0.08f), V(-22, 0, 0));
            shell.localScale = V(1.34f, 1.62f, 1.34f);
            Part("ShellLong", shell, Vector3.zero, Vector3.one, Toon("AfricanShell", Color.Lerp(Palette.Wood, Palette.WoodDark, 0.25f)));
            Part("LongStripes", shell, Vector3.zero, Vector3.one, Toon("AfricanStripe", Color.Lerp(Palette.Horizon, Palette.Cream, 0.35f), null, 0f, 0f, 0f, false));
        });

        public static GameObject FireflySnail() => Snail("FireflySnail", Color.Lerp(Palette.Fire, Palette.WoodDark, 0.45f), new Face { body = V(0.86f, 0.88f, 0.96f), horn = 0.38f, lean = 24f, stalkEye = 0.17f, smile = 0.22f }, t =>
        {
            Shell(t, V(0, 0.8f, -0.2f), V(1.3f, 1.6f, 1.3f), 0f, 14f, Toon("FireflyShell", Color.Lerp(Palette.WoodDark, Palette.Ink, 0.35f)));
            var light = Toon("FireflyLight", Color.Lerp(Palette.Gold, Palette.GrassTip, 0.35f), null, 0f, 0.9f, 0f, false);
            for (int i = 0; i < 9; i++)
            {
                var turn = Quaternion.Euler(-i * 22f, i % 2 == 0 ? 38 : -38, 0);
                var spot = Part("Ball", t, V(0, 0.8f, -0.2f) + turn * V(0, 0, 0.5f), V(0.2f, 0.2f, 0.12f), light, turn.eulerAngles);
                Wobble(spot, 3f, default, default, V(0.25f, 0.25f, 0.25f), default, i * 0.7f);
            }
            var tail = Part("Ball", t, V(0, 0.24f, -0.95f), V(0.36f, 0.3f, 0.46f), light);
            Wobble(tail, 3f, default, default, V(0.12f, 0.12f, 0.12f));
        });

        public static GameObject TurbanSnail() => Sculpted("TurbanSnail", "Tire");

        public static GameObject GlaucusSnail() => Snail("GlaucusSnail", Color.Lerp(Palette.SkyTop, Palette.Cream, 0.15f), new Face { body = V(0.78f, 0.78f, 1.16f), horn = 0.18f, lean = 34f, eye = 0.07f, smile = 0.16f }, t =>
        {
            var stripe = Toon("GlaucusStripe", Color.Lerp(Palette.SkyTop, Palette.Shadow, 0.55f));
            var tip = Toon("GlaucusTip", Color.Lerp(Palette.SkyMid, Palette.Cream, 0.45f), null, 0f, 0.15f);
            Part("Ball", t, V(0, 0.44f, -0.1f), V(0.2f, 0.16f, 1.5f), stripe);
            foreach (int s in new[] { -1, 1 })
                for (int i = 0; i < 3; i++)
                {
                    var fan = Group("Fan", t, V(0.24f * s, 0.26f, 0.4f - i * 0.46f), V(0, 0, 14 * s));
                    Wobble(fan, 2.6f, V(0, 8, 12), default, default, default, i * 0.8f + s);
                    for (int k = -2; k <= 2; k++)
                    {
                        var turn = Quaternion.Euler(0, 90 * s + k * 24, 0);
                        float length = (0.62f - i * 0.1f) * (1f - Mathf.Abs(k) * 0.12f);
                        Part("Ball", fan, turn * V(0, 0, length * 0.5f), V(0.12f, 0.1f, length), stripe, turn.eulerAngles);
                        Part("Ball", fan, turn * V(0, 0.01f, length), V(0.13f, 0.12f, 0.2f), tip, turn.eulerAngles);
                    }
                }
        }, 0.5f);

        public static GameObject SlugSnail() => Snail("SlugSnail", Color.Lerp(Palette.Earth, Palette.Cream, 0.3f), new Face { body = V(0.94f, 0.84f, 1.14f), horn = 0.5f, lean = 18f, stalkEye = 0.19f, smile = 0.3f, feelers = true }, t =>
        {
            Part("Ball", t, V(0, 0.42f, -0.12f), V(0.62f, 0.46f, 0.95f), Toon("SlugBack", Color.Lerp(Palette.Earth, Palette.WoodDark, 0.45f)));
            foreach (int s in new[] { -1, 1 })
                for (int i = 0; i < 3; i++) Part("Ball", t, V(0.2f * s, 0.6f, 0.12f - i * 0.24f), V(0.14f, 0.06f, 0.16f), White, V(0, 0, -24 * s));
            var sprout = Group("Sprout", t, V(0, 0.62f, -0.12f));
            Wobble(sprout, 2f, V(8, 0, 6));
            Part("Rod", sprout, V(0, 0.2f, 0), V(0.06f, 0.42f, 0.06f), Leaf);
            foreach (int s in new[] { -1, 1 }) Part("Ball", sprout, V(0.2f * s, 0.46f, 0), V(0.42f, 0.09f, 0.26f), s > 0 ? Leaf : Foliage, V(0, 0, 24 * s));
        });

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

        public static GameObject Egg() => Prefab($"{Root}/Prefabs/Egg.prefab", t =>
        {
            Part("Ball", t, V(0, 0.5f, 0), V(0.8f, 1.04f, 0.8f), White);
            foreach (var spot in new[] { V(20, 0, 0.2f), V(-25, 60, 0.16f), V(10, 130, 0.22f), V(-35, 190, 0.18f), V(28, 240, 0.16f), V(-8, 305, 0.2f) })
            {
                var turn = Quaternion.Euler(spot.x, spot.y, 0);
                Part("Ball", t, V(0, 0.5f, 0) + Vector3.Scale(turn * Vector3.forward, V(0.39f, 0.5f, 0.39f)), V(spot.z, spot.z, 0.05f), Pink, turn.eulerAngles);
            }
        });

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

        public static GameObject Chest(bool open) => Prefab($"{Root}/Prefabs/{(open ? "ChestOpen" : "ChestClosed")}.prefab", t =>
        {
            Part("Box", t, V(0, 0.32f, 0), V(1.3f, 0.64f, 0.86f), Wood);
            foreach (int s in new[] { -1, 1 }) Part("Box", t, V(0.48f * s, 0.32f, 0), V(0.14f, 0.68f, 0.9f), Gold);
            var lid = Group("Lid", t, V(0, 0.66f, -0.42f), V(open ? -105 : 0, 0, 0));
            Part("Rod", lid, V(0, 0, 0.42f), V(0.86f, 1.3f, 0.86f), WoodDark, V(0, 0, 90));
            foreach (int s in new[] { -1, 1 }) Part("Rod", lid, V(0.48f * s, 0, 0.42f), V(0.92f, 0.14f, 0.92f), Gold, V(0, 0, 90));
            if (open) { Part("Box", t, V(0, 0.6f, 0), V(1.1f, 0.1f, 0.66f), Black); return; }
            Part("Box", lid, V(0, -0.05f, 0.86f), V(0.24f, 0.3f, 0.1f), Gold);
        });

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

        static Material Bark => Toon("Bark", Color.Lerp(Palette.Wood, Palette.WoodDark, 0.3f));
        static Material LeafDark => Toon("LeafDark", Color.Lerp(Palette.Leaf, Palette.GrassDark, 0.6f));
        static Material LeafLight => Toon("LeafLight", Color.Lerp(Palette.Leaf, Palette.GrassTip, 0.6f));
        static Material Pink => Toon("Pink", Color.Lerp(Palette.Danger, Palette.Cream, 0.55f));
        static Material Coral => Toon("Coral", Color.Lerp(Palette.Fire, Palette.Danger, 0.5f));
        static Material Quartz => Toon("Quartz", Color.Lerp(Palette.Horizon, Palette.Cream, 0.55f), Palette.Cream, 0.5f, 0.15f, 0f, true, new Vector2(0.3f, 1.1f));
        static Material Pearl => Toon("Pearl", Color.Lerp(Palette.Water, Palette.Cream, 0.65f), null, 0f, 0.35f);
        static Material GlowOrb => Toon("GlowOrb", Color.Lerp(Palette.Gold, Palette.Cream, 0.25f), null, 0f, 0.8f);

        public static GameObject Nature(string name) => Model("Nature" + name, t =>
        {
            switch (name)
            {
                case "Oak":
                    Part("Rod", t, V(0, 0.5f, 0), V(0.24f, 1.1f, 0.24f), Bark, V(0, 0, 4));
                    Part("Rod", t, V(0.22f, 0.95f, 0), V(0.1f, 0.6f, 0.1f), Bark, V(0, 0, -48));
                    Part("Ball", t, V(0, 1.45f, 0), V(1.15f, 0.95f, 1.1f), LeafDark);
                    Part("Ball", t, V(0.42f, 1.3f, 0.15f), V(0.75f, 0.62f, 0.75f), Leaf);
                    Part("Ball", t, V(-0.38f, 1.55f, 0.2f), V(0.7f, 0.6f, 0.7f), Leaf);
                    Part("Ball", t, V(0.05f, 1.85f, -0.08f), V(0.7f, 0.5f, 0.7f), LeafLight);
                    break;
                case "Pine":
                    Part("Rod", t, V(0, 0.3f, 0), V(0.2f, 0.7f, 0.2f), WoodDark);
                    for (int i = 0; i < 4; i++) Part("Cone", t, V(0, 0.38f + i * 0.4f, 0), V(1.15f - i * 0.24f, 0.75f, 1.15f - i * 0.24f), i % 2 == 0 ? Toon("PineDark", Palette.GrassDark) : LeafDark, V(0, i * 23, 0));
                    break;
                case "Willow":
                    Part("Rod", t, V(0, 0.6f, 0), V(0.22f, 1.3f, 0.22f), Bark, V(0, 0, -7));
                    Part("Ball", t, V(0, 1.5f, 0), V(1.15f, 0.6f, 1.15f), LeafLight);
                    for (int i = 0; i < 10; i++)
                    {
                        var at = Quaternion.Euler(0, i * 36, 0) * V(0, 0, 0.5f);
                        Part("Ball", t, V(at.x, 1.08f - i % 3 * 0.08f, at.z), V(0.14f, 0.96f, 0.14f), i % 2 == 0 ? LeafLight : Leaf, V(-at.z * 14, 0, at.x * 14));
                    }
                    break;
                case "Cactus":
                    var green = Toon("Cactus", Color.Lerp(Palette.GrassDark, Palette.Wind, 0.2f));
                    Part("Ball", t, V(0, 0.6f, 0), V(0.4f, 1.3f, 0.4f), green);
                    foreach (int s in new[] { -1, 1 })
                    {
                        Part("Rod", t, V(0.26f * s, 0.6f + 0.1f * s, 0), V(0.16f, 0.32f, 0.16f), green, V(0, 0, 90));
                        Part("Ball", t, V(0.38f * s, 0.8f + 0.1f * s, 0), V(0.2f, 0.52f, 0.2f), green);
                    }
                    Part("Ball", t, V(0, 1.25f, 0), V(0.2f, 0.14f, 0.2f), Pink);
                    break;
                case "Bush":
                    Part("Ball", t, V(0, 0.26f, 0), V(0.85f, 0.62f, 0.8f), Leaf);
                    Part("Ball", t, V(0.3f, 0.24f, 0.18f), V(0.55f, 0.46f, 0.55f), LeafLight);
                    Part("Ball", t, V(-0.28f, 0.28f, -0.1f), V(0.55f, 0.5f, 0.55f), LeafLight);
                    for (int i = 0; i < 6; i++) Part("Ball", t, V(0, 0.26f, 0) + Vector3.Scale(Quaternion.Euler(-35 - i % 2 * 25, i * 60, 0) * Vector3.forward, V(0.43f, 0.32f, 0.41f)), 0.09f, Coral);
                    break;
                case "Fern":
                    for (int i = 0; i < 8; i++)
                    {
                        var turn = Quaternion.Euler(0, i * 45, 0);
                        Part("Ball", t, turn * V(0, 0.32f, 0.26f), V(0.15f, 0.04f, 0.72f), i % 2 == 0 ? LeafDark : Leaf, (turn * Quaternion.Euler(-42 + i % 2 * 16, 0, 0)).eulerAngles);
                    }
                    break;
                case "Daisy":
                    Daisy(t);
                    var small = Group("Small", t, V(0.24f, 0, 0.12f));
                    small.localScale = Vector3.one * 0.7f;
                    Daisy(small);
                    break;
                case "Tulip":
                    for (int i = 0; i < 3; i++)
                    {
                        var stem = Group("Tulip", t, V((i - 1) * 0.2f, 0, i % 2 * 0.16f));
                        stem.localScale = Vector3.one * (1f - i * 0.12f);
                        Part("Rod", stem, V(0, 0.32f, 0), V(0.045f, 0.64f, 0.045f), Leaf);
                        Part("Ball", stem, V(0, 0.7f, 0), V(0.2f, 0.28f, 0.2f), i == 1 ? Gold : Pink);
                        Part("Ball", stem, V(0.08f, 0.22f, 0), V(0.06f, 0.36f, 0.12f), Leaf, V(0, 0, -22));
                    }
                    break;
                case "Mushroom":
                    Toadstool(t, Vector3.zero, 0.75f, Of(Element.Fire));
                    Toadstool(t, V(0.34f, 0, 0.12f), 0.4f, Gold);
                    break;
                case "Log":
                    Part("Rod", t, V(0, 0.2f, 0), V(0.42f, 1.2f, 0.42f), Bark, V(0, 0, 90));
                    foreach (int s in new[] { -1, 1 }) Part("Rod", t, V(0.6f * s, 0.2f, 0), V(0.34f, 0.02f, 0.34f), Toon("LogEnd", Color.Lerp(Palette.Path, Palette.Wood, 0.25f)), V(0, 0, 90));
                    Part("Ball", t, V(-0.15f, 0.38f, 0), V(0.5f, 0.12f, 0.32f), Leaf);
                    break;
                case "Boulder":
                    Part("Ball", t, V(0, 0.3f, 0), V(1f, 0.75f, 0.85f), Stone, V(8, 20, 6));
                    Part("Ball", t, V(0.38f, 0.16f, 0.22f), V(0.5f, 0.4f, 0.5f), Stone);
                    Part("Ball", t, V(-0.08f, 0.6f, 0), V(0.55f, 0.16f, 0.48f), Leaf, V(0, 0, 8));
                    break;
                case "Arch":
                    for (int i = 0; i <= 6; i++)
                    {
                        float a = i / 6f * Mathf.PI;
                        Part("Ball", t, V(Mathf.Cos(a) * 0.65f, 0.12f + Mathf.Sin(a) * 0.95f, 0), V(0.5f - 0.1f * Mathf.Sin(a), 0.48f, 0.46f), i % 2 == 0 ? Stone : DarkStone, V(0, i * 31, i * 17));
                    }
                    break;
                case "Crystal":
                    for (int i = 0; i < 5; i++) Part("Cone", t, Vector3.zero, V(0.24f, i == 0 ? 0.95f : 0.6f - i * 0.06f, 0.24f), i % 2 == 0 ? Quartz : Pearl, (Quaternion.Euler(0, i * 90, 0) * Quaternion.Euler(i == 0 ? 0 : 32, 0, 0)).eulerAngles);
                    break;
                case "Lily":
                    Part("Rod", t, V(0, 0.02f, 0), V(0.85f, 0.03f, 0.85f), Leaf);
                    Part("Rod", t, V(0.5f, 0.02f, 0.32f), V(0.5f, 0.03f, 0.5f), LeafLight);
                    for (int i = 0; i < 6; i++)
                    {
                        var turn = Quaternion.Euler(0, i * 60, 0);
                        Part("Ball", t, turn * V(0, 0.12f, 0.1f), V(0.1f, 0.05f, 0.22f), Pink, (turn * Quaternion.Euler(-40, 0, 0)).eulerAngles);
                    }
                    Part("Ball", t, V(0, 0.12f, 0), 0.09f, Gold);
                    break;
                case "Reed":
                    for (int i = 0; i < 5; i++)
                    {
                        var at = Quaternion.Euler(0, i * 72, 0) * V(0, 0, 0.15f);
                        float h = 1.1f - i % 3 * 0.2f;
                        Part("Rod", t, V(at.x, h * 0.5f, at.z), V(0.035f, h, 0.035f), LeafLight, V(at.z * 30, 0, -at.x * 30));
                        if (i % 2 == 0) Part("Ball", t, V(at.x * 1.3f, h, at.z * 1.3f), V(0.1f, 0.3f, 0.1f), Bark);
                    }
                    break;
                case "Weed":
                    for (int i = 0; i < 7; i++)
                    {
                        var at = Quaternion.Euler(0, i * 51, 0) * V(0, 0, i == 0 ? 0 : 0.18f);
                        float h = 0.55f - i % 3 * 0.1f;
                        Part("Ball", t, V(at.x, h * 0.5f, at.z), V(0.1f, h, 0.05f), i % 2 == 0 ? LeafDark : Toon("SeaWeed", Color.Lerp(Palette.Wind, Palette.GrassDark, 0.5f)), V(at.z * 60, i * 40, -at.x * 60));
                    }
                    break;
                case "Coral":
                    for (int i = 0; i < 5; i++)
                    {
                        float x = new[] { 0f, 0.16f, -0.16f, 0.05f, -0.06f }[i], h = new[] { 0.55f, 0.4f, 0.42f, 0.34f, 0.3f }[i], lean = new[] { 0f, -28f, 28f, -52f, 54f }[i];
                        Part("Ball", t, V(x, h * 0.6f, 0), V(0.12f, h, 0.12f), Coral, V(x * 80, 0, lean));
                        Part("Ball", t, V(x, h * 0.6f, 0) + Quaternion.Euler(x * 80, 0, lean) * V(0, h * 0.48f, 0), 0.13f, Pink);
                    }
                    break;
                case "Shell":
                    Part("Ball", t, V(0, 0.08f, 0), V(0.5f, 0.15f, 0.44f), Pink);
                    Part("Ball", t, V(0, 0.24f, -0.16f), V(0.5f, 0.13f, 0.44f), Pink, V(-65, 0, 0));
                    Part("Ball", t, V(0, 0.19f, 0.03f), 0.13f, Pearl);
                    break;
                case "SpringStone":
                    for (int i = 0; i < 6; i++) Part("Ball", t, Quaternion.Euler(0, i * 60, 0) * V(0, 0.12f, 0.3f), V(0.34f, 0.32f, 0.3f), i % 2 == 0 ? DarkStone : Stone, V(0, i * 60, 0));
                    Part("Ball", t, V(0, 0.12f, 0), V(0.4f, 0.2f, 0.4f), Bright(Element.Water));
                    break;
                case "Branch":
                    Part("Rod", t, V(0, 0.08f, 0), V(0.11f, 0.84f, 0.11f), Wood, V(0, 0, 90));
                    Part("Rod", t, V(0.14f, 0.14f, 0.1f), V(0.07f, 0.36f, 0.07f), Wood, V(50, 0, 50));
                    break;
                case "Pearl": Part("Ball", t, V(0, 0.13f, 0), 0.26f, Pearl); break;
                case "Orb": Part("Ball", t, V(0, 0.16f, 0), 0.3f, GlowOrb); break;
            }
        });

        static void Daisy(Transform t)
        {
            Part("Rod", t, V(0, 0.32f, 0), V(0.045f, 0.64f, 0.045f), Leaf);
            Part("Ball", t, V(0, 0.67f, 0), V(0.17f, 0.11f, 0.17f), Gold);
            for (int i = 0; i < 7; i++)
            {
                var turn = Quaternion.Euler(0, i * 51.4f, 0);
                Part("Ball", t, V(0, 0.64f, 0) + turn * V(0, 0, 0.17f), V(0.12f, 0.035f, 0.24f), White, turn.eulerAngles);
            }
        }

        static void Toadstool(Transform t, Vector3 at, float h, Material cap)
        {
            Part("Rod", t, at + V(0, h * 0.4f, 0), V(h * 0.26f, h * 0.8f, h * 0.26f), White);
            Part("Ball", t, at + V(0, h * 0.85f, 0), V(h * 0.95f, h * 0.55f, h * 0.95f), cap);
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

        public static GameObject BlossomTree => Model("BlossomTree", t => FloraBuilder.Plant("Cherry_1/Pink", t, 0.55f));

        public static GameObject Mushroom => Model("Mushroom", t =>
        {
            Part("Rod", t, V(0, 0.35f, 0), V(0.26f, 0.75f, 0.26f), White);
            Part("Dome", t, V(0, 0.6f, 0), V(1f, 1f, 1f), Of(Element.Fire));
            for (int i = 0; i < 6; i++) Part("Ball", t, Quaternion.Euler(0, i * 60, 0) * V(0, 0.84f + i % 2 * 0.14f, 0.38f - i % 2 * 0.17f), V(0.17f, 0.1f, 0.17f), White, V(35, i * 60, 0));
        });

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

        public static GameObject EmptyShells(Element e) => Model("Shells" + e, t =>
        {
            var m = Toon("Shells_" + e, e == Element.None ? Color.Lerp(Palette.Horizon, Palette.Cream, 0.5f) : Color.Lerp(ElementChart.Color(e), Palette.Cream, 0.5f));
            Part("Whorl", t, V(0, -0.08f, 0), 1.7f, m, V(12, 40, 10));
            Part("Spire", t, V(-0.5f, 0.24f, 0.55f), 1.25f, m, V(74, 300, 0));
            Part("Whorl", t, V(0.85f, 0.2f, 0.45f), 0.95f, m, V(0, 130, -62));
            Part("Whorl", t, V(0.25f, -0.03f, 1.05f), 0.5f, m, V(0, 250, 0));
        });

        public static GameObject Boss() => Model("GiantSeaHare", t =>
        {
            var skin = Toon("SeaHareSkin", Color.Lerp(Color.Lerp(Palette.Wood, Palette.Shadow, 0.45f), Palette.Danger, 0.12f), Color.Lerp(Palette.Earth, Palette.Magic, 0.3f), 0.55f, 0f, 0f, true, new Vector2(0.15f, 0.7f));
            var flap = Toon("SeaHareFlap", Color.Lerp(Palette.Shadow, Palette.Magic, 0.35f));
            var rim = Toon("SeaHareRim", Color.Lerp(Palette.Magic, Palette.Cream, 0.35f), null, 0f, 0.15f);
            var spot = Toon("SeaHareSpot", Color.Lerp(Palette.Earth, Palette.Cream, 0.55f), null, 0f, 0.1f, 0f, false);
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
            var iris = Toon("Iris", Color.Lerp(Palette.Leaf, Palette.Wind, 0.35f), null, 0f, 0.25f, 0f, false);
            var lip = Toon("Lip", Color.Lerp(Palette.Danger, Palette.WoodDark, 0.45f), null, 0f, 0f, 0f, false);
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

        public static GameObject Jar() => Prefab($"{Root}/Prefabs/Jar.prefab", t =>
        {
            Part("Dome", t, V(0, 0.03f, 0), V(0.98f, 0.14f, 0.98f), Leaf);
            Part("Rod", t, V(0, 0.05f, 0), V(0.96f, 0.07f, 0.96f), WoodDark);
            Part("Jar", t, Vector3.zero, Vector3.one, Glass);
            Part("Rod", t, V(0, 1.08f, 0), V(0.8f, 0.17f, 0.8f), Wood);
            Part("Torus", t, V(0, 0.95f, 0), V(0.88f, 0.9f, 0.88f), Gold);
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
