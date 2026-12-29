using System.IO;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;
using static TinyWorld.Sculpt;
using static TinyWorld.TinyWorldAssets;

namespace TinyWorld
{
    static class FoxHero
    {
        const float FaceSpan = 1.2f;
        static readonly Color Fur = Tone(252, 182, 80);
        static readonly Color FurDeep = Tone(238, 146, 58);
        static readonly Color Cream = Tone(255, 246, 226);
        static readonly Color Sock = Tone(112, 66, 56);
        static readonly Color Coat = Tone(92, 178, 134);
        static readonly Color CoatDeep = Tone(62, 142, 112);
        static readonly Color Boot = Tone(240, 104, 88);
        static readonly Color BootDeep = Tone(204, 74, 72);
        static readonly Color Button = Tone(255, 214, 104);
        static readonly Color Shell = Tone(255, 170, 136);
        static readonly Color ShellDeep = Tone(222, 104, 92);
        static readonly Color ShellPale = Tone(255, 236, 208);
        static readonly Color Pink = Tone(255, 158, 146);
        static readonly Color Ink = Tone(58, 34, 44);

        static Color Tone(int r, int g, int b) => new Color(r / 255f, g / 255f, b / 255f);

        static float Head(Vector3 p)
        {
            p.x = Mathf.Abs(p.x);
            float d = Egg(p, V(0, 0.02f, 0), V(0.4f, 0.335f, 0.36f));
            d = Blend(d, Egg(p, V(0.17f, -0.13f, 0.06f), V(0.24f, 0.19f, 0.27f)), 0.14f);
            d = Blend(d, Limb(p, V(0.3f, -0.12f, 0), V(0.47f, -0.17f, -0.02f), 0.11f, 0.012f), 0.1f);
            return Blend(d, Egg(p, V(0, -0.105f, 0.33f), V(0.115f, 0.075f, 0.085f)), 0.07f);
        }

        static readonly Vector4[][] Tuft =
        {
            Curve(14, new Vector4(0, 0.31f, 0.1f, 0.05f), new Vector4(0.01f, 0.4f, 0.15f, 0.046f), new Vector4(0.07f, 0.44f, 0.2f, 0.032f), new Vector4(0.13f, 0.41f, 0.23f, 0.006f)),
            Curve(14, new Vector4(-0.03f, 0.31f, 0.1f, 0.05f), new Vector4(-0.05f, 0.37f, 0.17f, 0.042f), new Vector4(-0.1f, 0.37f, 0.23f, 0.026f), new Vector4(-0.14f, 0.33f, 0.26f, 0.005f)),
        };

        static Color Face(float x, float y, bool front)
        {
            float side = Mathf.Abs(x);
            var color = Color.Lerp(FurDeep, Fur, Smooth(-0.34f, 0.1f, y));
            float under = Mathf.Min(Oval(side, y, 0.175f, -0.2f, 0.235f, 0.135f), Oval(side, y, 0f, -0.18f, 0.12f, 0.15f));
            float tuft = Oval(side, y, 0.4f, -0.17f, 0.14f, 0.06f);
            float fluff = Blend(under, tuft, 0.06f);
            if (!front) fluff += 1.1f * Mathf.Max(0.41f - side, 0f);
            color = Color.Lerp(color, Cream, Cover(fluff, 0.012f));
            if (!front) return color;

            color = Color.Lerp(color, Cream, Cover(Tilted(side, y, 0.135f, 0.15f, 0.042f, 0.024f, 14f), 0.006f));
            color = Color.Lerp(color, Pink, 0.75f * Cover(Oval(side, y, 0.275f, -0.115f, 0.052f, 0.03f), 0.03f));
            return color;
        }

        static Color Eyes(Color color, float x, float y, bool shut)
        {
            const float ex = 0.175f, ey = 0.005f;
            float side = Mathf.Abs(x);
            if (shut)
            {
                float lid = Mathf.Abs(new Vector2(side - ex, (y - ey - 0.012f) * 1.5f).magnitude - 0.056f) - 0.0085f;
                return Color.Lerp(color, Ink, Cover(Mathf.Max(lid, y - ey - 0.012f), 0.003f));
            }
            float eye = Oval(side, y, ex, ey, 0.056f, 0.082f);
            float lash = Mathf.Min(Tilted(side, y, ex + 0.052f, ey + 0.055f, 0.026f, 0.0095f, 32f), Tilted(side, y, ex + 0.06f, ey + 0.027f, 0.02f, 0.008f, 14f));
            color = Color.Lerp(color, Ink, Cover(Mathf.Min(eye, lash), 0.003f));
            var iris = Color.Lerp(Tone(214, 122, 62), Tone(92, 48, 48), Smooth(ey - 0.055f, ey + 0.02f, y));
            color = Color.Lerp(color, iris, Cover(Oval(side, y, ex, ey - 0.013f, 0.042f, 0.058f), 0.004f));
            color = Color.Lerp(color, Ink, Cover(Oval(side, y, ex, ey, 0.026f, 0.04f), 0.004f));
            float at = x > 0f ? x - ex : x + ex;
            color = Color.Lerp(color, Color.white, Cover(Oval(at, y, -0.015f, ey + 0.037f, 0.019f, 0.024f), 0.003f));
            return Color.Lerp(color, Color.white, 0.9f * Cover(Oval(at, y, 0.017f, ey - 0.034f, 0.008f, 0.01f), 0.003f));
        }

        static Color Mouth(Color color, float x, float y)
        {
            float side = Mathf.Abs(x);
            float curve = Mathf.Abs(new Vector2(side - 0.026f, y + 0.128f).magnitude - 0.026f) - 0.0048f;
            if (y > -0.128f) curve = Mathf.Max(curve, y + 0.124f);
            return Color.Lerp(color, Ink, Cover(curve, 0.003f));
        }

        static float Oval(float x, float y, float cx, float cy, float rx, float ry) => Egg(new Vector3(x, y, 0), new Vector3(cx, cy, 0), new Vector3(rx, ry, 1f));

        static float Tilted(float x, float y, float cx, float cy, float rx, float ry, float angle)
        {
            var p = Quaternion.Euler(0, 0, -angle) * new Vector3(x - cx, y - cy, 0);
            return Oval(p.x, p.y, 0, 0, rx, ry);
        }

        static float Cover(float distance, float soft) => Smooth(soft, -soft, distance);

        static Color FacePixel(int px, int py, bool shut)
        {
            bool front = px < 1024;
            float x = ((px + 0.5f) / 1024f - (front ? 0f : 1f) - 0.5f) * FaceSpan, y = ((py + 0.5f) / 1024f - 0.5f) * FaceSpan;
            var color = Face(x, y, front);
            return front ? Mouth(Eyes(color, x, y, shut), x, y) : color;
        }

        static Texture2D FaceMap(string name, bool shut)
        {
            string path = $"{Root}/Materials/{name}.png";
            var pixels = new Color[2048 * 1024];
            Parallel.For(0, 1024, y => { for (int x = 0; x < 2048; x++) pixels[x + y * 2048] = FacePixel(x, y, shut); });
            var picture = new Texture2D(2048, 1024);
            picture.SetPixels(pixels);
            File.WriteAllBytes(path, picture.EncodeToPNG());
            Object.DestroyImmediate(picture);
            AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.anisoLevel = 4;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        static Material Skin(string name, Texture2D map) => Material(name, "Toon", m =>
        {
            m.SetTexture("_BaseMap", map);
            m.SetColor("_BaseColor", Color.white * 1.03f);
            m.SetColor("_ShadowTint", Color.Lerp(Palette.Shadow, Tone(255, 226, 222), 0.55f));
            m.SetColor("_OutlineColor", Tone(74, 44, 60));
            m.SetFloat("_OutlineWidth", 1.6f);
            m.SetFloat("_Rim", 0.35f);
        });

        static Mesh HeadMesh()
        {
            var mesh = Build(Piece(V(0, 0, 0.02f), V(1.06f, 0.84f, 0.94f), Color.white, Head, 0.02f));
            FrontBackUV(mesh, FaceSpan);
            return mesh;
        }

        static Mesh TrimMesh() => Build(
            Piece(V(0, 0.36f, 0.17f), V(0.42f, 0.32f, 0.4f), p => Color.Lerp(FurDeep, Fur, Smooth(0.24f, 0.34f, p.y)), p => Blend(Along(p, Tuft[0], out _), Along(p, Tuft[1], out _), 0.02f), 0.012f),
            Piece(V(0, -0.065f, 0.41f), V(0.12f, 0.1f, 0.12f), p => Color.Lerp(Ink, Cream, 0.75f * Smooth(0.017f, 0.007f, (p - V(-0.014f, -0.047f, 0.437f)).magnitude)), p => Blend(Egg(p, V(0, -0.06f, 0.41f), V(0.038f, 0.024f, 0.03f)), Egg(p, V(0, -0.075f, 0.412f), V(0.018f, 0.02f, 0.02f)), 0.02f), 0.005f));

        static Mesh EarMesh(int s)
        {
            float Outer(Vector3 p)
            {
                p.z *= 1.7f;
                return Blend(Limb(p, V(0, -0.04f, 0), V(0.05f * s, 0.24f, 0), 0.135f, 0.04f), Limb(p, V(0.03f * s, 0.1f, 0), V(0.07f * s, 0.31f, 0), 0.09f, 0.02f), 0.05f) * 0.6f;
            }
            float Hollow(Vector3 p)
            {
                p.z = (p.z - 0.085f) * 1.3f;
                return Limb(p, V(0.004f * s, 0, 0), V(0.048f * s, 0.215f, 0), 0.088f, 0.018f) * 0.75f;
            }
            return Build(Piece(V(0.03f * s, 0.09f, 0), V(0.42f, 0.56f, 0.3f), p =>
            {
                var color = Color.Lerp(Fur, Sock, Smooth(0.17f, 0.2f, p.y - 0.02f * Mathf.Cos(p.x * 60f)));
                return Color.Lerp(color, Cream, Smooth(0.014f, 0.002f, Hollow(p)));
            }, p => Carve(Outer(p), Hollow(p), 0.02f), 0.013f));
        }

        static Mesh ShellMesh()
        {
            const float turns = 2.4f;
            var coil = new Vector4[61];
            for (int i = 0; i <= 60; i++)
            {
                float t = i / 60f, a = t * turns * Mathf.PI * 2f, r = 0.092f * Mathf.Exp(-1.75f * t);
                coil[i] = new Vector4(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0.045f * t, 0.052f * Mathf.Exp(-1.25f * t));
            }
            var leaf = CoatDeep;
            Field Blade(float angle) => p =>
            {
                p = Quaternion.Euler(0, 0, -angle) * p;
                p.z = (p.z + 0.015f + p.x * p.x * 0.8f) * 2f;
                return Limb(p, V(0.08f, 0, 0), V(0.19f, 0, 0), 0.045f, 0.02f) * 0.55f;
            };
            return Build(
                Piece(V(0, 0, 0.02f), V(0.36f, 0.36f, 0.22f), p =>
                {
                    float near = Along(p, coil, out float t), next = 1f;
                    for (int i = 0; i <= 60; i++)
                        if (Mathf.Abs(i / 60f - t) > 0.2f) next = Mathf.Min(next, (p - (Vector3)coil[i]).magnitude - coil[i].w);
                    var color = Color.Lerp(ShellPale, Shell, Smooth(0f, 1f, t) * 0.55f + 0.1f);
                    return Color.Lerp(color, ShellDeep, Smooth(0.017f, 0.004f, next - near));
                }, p => Along(p, coil, out _), 0.01f),
                Piece(V(0, 0, 0), V(0.52f, 0.52f, 0.2f), leaf, Blade(205f), 0.008f),
                Piece(V(0, 0, 0), V(0.52f, 0.52f, 0.2f), Coat, Blade(238f), 0.008f));
        }

        static float Cape(Vector3 p, float grow = 0f)
        {
            p.z *= 1.12f;
            float d = Limb(p, V(0, 0.38f, 0), V(0, 0.72f, 0), 0.265f, 0.125f) - grow;
            return Carve(d, p.y - 0.31f, 0.04f);
        }

        static Mesh BodyMesh() => Build(
            Piece(V(0, 0.52f, 0), V(0.7f, 0.72f, 0.64f), p => Color.Lerp(CoatDeep, Coat, Smooth(0.28f, 0.5f, p.y)), p => Cape(p), 0.026f),
            Piece(V(0, 0.33f, 0), V(0.72f, 0.16f, 0.66f), Cream, p => { p.z *= 1.12f; return Ring(p, V(0, 0.325f, 0), new Vector2(0.252f, 0.252f), 0.022f); }, 0.016f),
            Piece(V(0, 0.76f, -0.01f), V(0.62f, 0.3f, 0.56f), Coat, p => { float back = Smooth(0.1f, -0.2f, p.z); p.y += p.z * 0.12f; return Ring(p, V(0, 0.755f, -0.015f), new Vector2(0.165f, 0.15f), 0.052f + 0.022f * back); }, 0.018f),
            Buttons(0.62f), Buttons(0.52f), Buttons(0.42f),
            Pocket(1), Pocket(-1),
            Piece(V(0, 0.735f, 0.17f), V(0.4f, 0.24f, 0.2f), Boot, p => { p.x = Mathf.Abs(p.x); p.z = (p.z - 0.195f) * 1.4f; return Blend(Limb(p, V(0.02f, 0.735f, 0), V(0.1f, 0.745f, 0), 0.018f, 0.044f), Egg(p, V(0, 0.735f, 0.01f), V(0.03f, 0.03f, 0.032f)), 0.012f) * 0.75f; }, 0.008f));

        static float FrontOf(float y)
        {
            float z = 0.4f;
            for (int i = 0; i < 24; i++) z -= Cape(V(0, y, z)) * 0.8f;
            return z;
        }

        static Clay Buttons(float y)
        {
            var at = V(0, y, FrontOf(y));
            return Piece(at, V(0.09f, 0.09f, 0.08f), Button, p => Egg(p, at, V(0.026f, 0.026f, 0.018f)), 0.006f);
        }

        static Clay Pocket(int s)
        {
            var turn = Quaternion.Euler(-19f, 36f * s, 0);
            var center = V(0.158f * s, 0.43f, 0.178f);
            return Piece(center, V(0.24f, 0.2f, 0.24f), CoatDeep, p => Slab(Quaternion.Inverse(turn) * (p - center), Vector3.zero, V(0.062f, 0.026f, 0.02f), 0.017f), 0.011f);
        }

        static Mesh LegMesh() => Build(
            Piece(V(0, -0.09f, 0), V(0.24f, 0.3f, 0.24f), Sock, p => Limb(p, V(0, 0, 0), V(0, -0.18f, 0), 0.068f, 0.062f), 0.02f),
            Piece(V(0, -0.23f, 0.035f), V(0.28f, 0.28f, 0.42f), Boot, p =>
            {
                float d = Limb(p, V(0, -0.15f, 0), V(0, -0.27f, 0), 0.084f, 0.08f);
                d = Blend(d, Egg(p, V(0, -0.275f, 0.06f), V(0.096f, 0.078f, 0.135f)), 0.05f);
                return Carve(d, p.y + 0.325f, 0.02f);
            }, 0.015f),
            Piece(V(0, -0.325f, 0.04f), V(0.28f, 0.1f, 0.42f), Cream, p => { float d = Egg(V(p.x, 0, p.z), V(0, 0, 0.045f), V(0.101f, 1f, 0.153f)); return Mathf.Max(d, Mathf.Abs(p.y + 0.326f) - 0.014f) - 0.006f; }, 0.014f),
            Piece(V(0, -0.13f, 0), V(0.28f, 0.1f, 0.28f), BootDeep, p => Ring(p, V(0, -0.13f, 0), new Vector2(0.078f, 0.078f), 0.02f), 0.014f));

        static Mesh ArmMesh(Vector3 hand)
        {
            var cuff = Vector3.Lerp(Vector3.zero, hand, 0.74f);
            var turn = Quaternion.Inverse(Quaternion.FromToRotation(Vector3.up, hand));
            var size = V(Mathf.Abs(hand.x), Mathf.Abs(hand.y), Mathf.Abs(hand.z)) + Vector3.one * 0.32f;
            return Build(
                Piece(hand * 0.5f, size, Coat, p => Limb(p, Vector3.zero, cuff, 0.066f, 0.082f), 0.015f),
                Piece(cuff, Vector3.one * 0.3f, Cream, p => Ring(turn * (p - cuff), V(0, 0.035f, 0), new Vector2(0.07f, 0.07f), 0.022f), 0.014f),
                Piece(hand, Vector3.one * 0.32f, Sock, p => Blend(Egg(p, hand, V(0.07f, 0.07f, 0.07f)), Limb(p, cuff, hand, 0.05f, 0.05f), 0.03f), 0.014f));
        }

        static readonly Vector4[] TailLine = Curve(64, new Vector4(0, 0, 0, 0.05f), new Vector4(-0.1f, -0.1f, -0.13f, 0.09f), new Vector4(-0.28f, -0.15f, -0.2f, 0.128f), new Vector4(-0.46f, -0.08f, -0.17f, 0.13f), new Vector4(-0.58f, 0.08f, -0.09f, 0.085f), new Vector4(-0.59f, 0.22f, -0.03f, 0.012f));

        static Mesh TailMesh() => Build(Piece(V(-0.31f, -0.02f, -0.12f), V(0.94f, 0.72f, 0.6f), p =>
        {
            Along(p, TailLine, out float t);
            var color = Color.Lerp(FurDeep, Fur, Smooth(0.05f, 0.4f, t));
            return Color.Lerp(color, Cream, Smooth(0.66f, 0.69f, t + 0.02f * Mathf.Sin((p.x + p.z) * 70f)));
        }, p => Along(p, TailLine, out _), 0.017f));

        public static GameObject Model() => Prefab($"{Root}/Models/FoxHero.prefab", Compose);

        [MenuItem("TinyWorld/여우 주인공 다시 만들기")]
        static void Rebuild()
        {
            Overwrite = true;
            Model();
            Overwrite = false;
            AssetDatabase.SaveAssets();
        }

        static void Compose(Transform t)
        {
            var open = Skin("FoxFace", FaceMap("FoxFace", false));
            var paint = Skin("FoxPaint", null);
            Part(Mesh("FoxBody", BodyMesh), t, Vector3.zero, Vector3.one, paint);
            foreach (int s in new[] { -1, 1 })
                Part(Mesh("FoxLeg", LegMesh), Group(s < 0 ? "LegL" : "LegR", t, V(0.108f * s, 0.345f, 0)), Vector3.zero, Vector3.one, paint);
            Part(Mesh("FoxArmL", () => ArmMesh(V(-0.17f, -0.2f, 0.07f))), Group("ArmL", t, V(-0.165f, 0.665f, 0)), Vector3.zero, Vector3.one, paint);
            Part(Mesh("FoxArmR", () => ArmMesh(V(0.25f, -0.06f, 0.24f))), Group("ArmR", t, V(0.165f, 0.665f, 0)), Vector3.zero, Vector3.one, paint);
            var tail = Group("Tail", t, V(0, 0.42f, -0.2f));
            Wobble(tail, 2.6f, V(0, 7, 4));
            Part(Mesh("FoxTail", TailMesh), tail, Vector3.zero, Vector3.one, paint);
            var head = Group("Head", t, V(0, 1.09f, 0.03f));
            Wobble(head, 1.9f, V(2, 0, 2));
            var face = Part(Mesh("FoxHead", HeadMesh), head, Vector3.zero, Vector3.one, open);
            Part(Mesh("FoxTrim", TrimMesh), head, Vector3.zero, Vector3.one, paint);
            foreach (int s in new[] { -1, 1 })
                Part(Mesh(s < 0 ? "FoxEarL" : "FoxEarR", () => EarMesh(s)), Group(s < 0 ? "EarL" : "EarR", head, V(0.215f * s, 0.27f, -0.02f), V(0, 0, -12f * s)), Vector3.zero, Vector3.one, paint);
            Part(Mesh("FoxShell", ShellMesh), head, V(-0.315f, 0.215f, 0.17f), Vector3.one * 1.1f, paint, V(-24f, -50f, 0));
            var net = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>($"{Root}/Models/Collector.prefab").transform.Find("Net"), t);
            net.name = "Net";
            net.localPosition = V(0.43f, 0.61f, 0.27f);
            var steps = t.gameObject.AddComponent<HeroSteps>();
            steps.face = face.GetComponent<Renderer>();
            steps.open = open;
            steps.shut = Skin("FoxFaceShut", FaceMap("FoxFaceShut", true));
        }
    }
}
