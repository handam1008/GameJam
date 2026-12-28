using System;
using System.Collections.Generic;
using UnityEngine;

namespace TinyPalworld
{
    public enum Shape { Cube, Sphere, Capsule, Cylinder, Cone }

    /// <summary>기본 도형 대신 쓸 실제 모델. id는 GameData의 id와 같습니다.</summary>
    [Serializable]
    public class ModelOverride { public string id; public GameObject prefab; }

    /// <summary>기본 도형으로 임시 모델을 조립합니다. 에셋이 생기면 Game 오브젝트의 Overrides에 등록하세요.</summary>
    public static class Shapes
    {
        static Dictionary<Shape, Mesh> meshes;
        static Dictionary<string, Material> materials;
        static Material litBase, glassBase, glowBase;
        static ModelOverride[] overrides;
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        static readonly int Emission = Shader.PropertyToID("_EmissionColor");

        public static void Init(Material lit, Material glass, Material glow, ModelOverride[] models)
        {
            litBase = lit; glassBase = glass; glowBase = glow; overrides = models;
            materials = new Dictionary<string, Material>();
            meshes = new Dictionary<Shape, Mesh>();
            foreach (var (s, p) in new[] { (Shape.Cube, PrimitiveType.Cube), (Shape.Sphere, PrimitiveType.Sphere), (Shape.Capsule, PrimitiveType.Capsule), (Shape.Cylinder, PrimitiveType.Cylinder) })
            {
                var go = GameObject.CreatePrimitive(p);
                meshes[s] = go.GetComponent<MeshFilter>().sharedMesh;
                UnityEngine.Object.DestroyImmediate(go);
            }
            meshes[Shape.Cone] = BuildCone(8);
        }

        static Mesh BuildCone(int sides)
        {
            var v = new List<Vector3>(); var t = new List<int>();
            for (int i = 0; i < sides; i++)
            {
                float a = i * Mathf.PI * 2 / sides, b = (i + 1) * Mathf.PI * 2 / sides;
                t.Add(v.Count); t.Add(v.Count + 1); t.Add(v.Count + 2);
                v.Add(new Vector3(0, 0.5f, 0));
                v.Add(new Vector3(Mathf.Cos(b) * 0.5f, -0.5f, Mathf.Sin(b) * 0.5f));
                v.Add(new Vector3(Mathf.Cos(a) * 0.5f, -0.5f, Mathf.Sin(a) * 0.5f));
            }
            var m = new Mesh { name = "Cone" };
            m.SetVertices(v); m.SetTriangles(t, 0); m.SetUVs(0, new Vector2[v.Count]);
            m.RecalculateNormals(); m.RecalculateBounds();
            return m;
        }

        public static Mesh MeshOf(Shape s) => meshes[s];

        public static Color Hex(string hex) { ColorUtility.TryParseHtmlString(hex, out var c); return c; }

        public static Material Lit(string hex) => Get("L" + hex, litBase, Hex(hex), false);
        public static Material Glow(string hex) => Get("G" + hex, glowBase, Hex(hex), true);
        public static Material Glass(string hex, float alpha)
        {
            var c = Hex(hex); c.a = alpha;
            return Get("T" + hex + alpha, glassBase, c, false);
        }

        static Material Get(string key, Material source, Color c, bool emissive)
        {
            if (materials.TryGetValue(key, out var m)) return m;
            m = new Material(source) { name = key };
            m.SetColor(BaseColor, c);
            if (emissive) m.SetColor(Emission, c * 1.6f);
            return materials[key] = m;
        }

        public static Transform Part(Transform parent, Shape s, Material mat, Vector3 pos, Vector3 scale, Vector3 euler = default, string name = null)
        {
            var go = new GameObject(name ?? s.ToString());
            var t = go.transform;
            t.SetParent(parent, false);
            t.localPosition = pos; t.localScale = scale; t.localEulerAngles = euler;
            go.AddComponent<MeshFilter>().sharedMesh = meshes[s];
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            return t;
        }

        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        static Vector3 V(float s) => new Vector3(s, s, s);

        static bool TryOverride(string id, Transform root)
        {
            if (overrides == null) return false;
            foreach (var o in overrides)
                if (o != null && o.id == id && o.prefab) { UnityEngine.Object.Instantiate(o.prefab, root, false); return true; }
            return false;
        }

        static Transform Root(Transform parent, string name)
        {
            var r = new GameObject(name).transform;
            r.SetParent(parent, false);
            return r;
        }

        static void Eyes(Transform r, float x, float y, float z, float size = 0.16f)
        {
            for (int s = -1; s <= 1; s += 2)
            {
                Part(r, Shape.Sphere, Lit("#FFFFFF"), V(x * s, y, z), V(size));
                Part(r, Shape.Sphere, Lit("#1B1B22"), V(x * s * 1.05f, y, z + size * 0.32f), V(size * 0.6f));
            }
        }

        static void Legs(Transform r, string hex, float spread, float length)
        {
            for (int i = -1; i <= 1; i++)
                for (int s = -1; s <= 1; s += 2)
                    Part(r, Shape.Capsule, Lit(hex), V(s * spread, 0.17f, i * length), V(0.09f, 0.2f, 0.09f), V(0, 0, s * 40));
        }

        static void Wing(Transform r, int side, Material mat, Vector3 pos, Vector3 size, Material tip = null)
        {
            var pivot = Root(r, side < 0 ? "WingL" : "WingR");
            pivot.localPosition = V(pos.x * side, pos.y, pos.z);
            Part(pivot, Shape.Sphere, mat, V(side * size.x * 0.5f, 0, 0), size);
            if (tip) Part(pivot, Shape.Sphere, tip, V(side * size.x * 0.55f, 0.02f, 0), size * 0.45f);
        }

        /// <summary>정면은 +Z, 바닥은 y=0, 폭은 약 1m 기준입니다.</summary>
        public static Transform Creature(string id, Transform parent)
        {
            var r = Root(parent, "Model_" + id);
            if (TryOverride(id, r)) return r;
            switch (id)
            {
                case "ladybug":
                    Legs(r, "#26262E", 0.42f, 0.24f);
                    Part(r, Shape.Sphere, Lit("#E8433F"), V(0, 0.42f, -0.05f), V(0.95f, 0.72f, 1.0f));
                    Part(r, Shape.Sphere, Lit("#26262E"), V(0, 0.4f, 0.44f), V(0.5f, 0.42f, 0.36f));
                    Part(r, Shape.Cube, Lit("#26262E"), V(0, 0.775f, -0.08f), V(0.03f, 0.03f, 0.6f));
                    foreach (var p in new[] { V(.25f, .69f, .12f), V(-.25f, .69f, .12f), V(.29f, .65f, -.25f), V(-.29f, .65f, -.25f) })
                        Part(r, Shape.Sphere, Lit("#26262E"), p, V(0.17f, 0.1f, 0.17f), V(0, 0, -p.x * 110));
                    Eyes(r, 0.15f, 0.47f, 0.59f);
                    break;
                case "butterfly":
                    Part(r, Shape.Capsule, Lit("#4A3B55"), V(0, 0.45f, 0), V(0.2f, 0.42f, 0.2f), V(90, 0, 0));
                    for (int s = -1; s <= 1; s += 2)
                    {
                        Wing(r, s, Lit("#FF9E45"), V(0.08f, 0.5f, 0.17f), V(0.75f, 0.05f, 0.6f), Lit("#FFE29A"));
                        Wing(r, s, Lit("#F2716B"), V(0.08f, 0.48f, -0.25f), V(0.55f, 0.05f, 0.45f), Lit("#FFE29A"));
                        Part(r, Shape.Capsule, Lit("#4A3B55"), V(s * 0.1f, 0.68f, 0.52f), V(0.03f, 0.18f, 0.03f), V(35, 0, -s * 25));
                    }
                    Eyes(r, 0.09f, 0.5f, 0.42f, 0.13f);
                    break;
                case "snail":
                    Part(r, Shape.Capsule, Lit("#E9CFA2"), V(0, 0.17f, 0.05f), V(0.42f, 0.65f, 0.34f), V(90, 0, 0));
                    Part(r, Shape.Sphere, Lit("#E9CFA2"), V(0, 0.42f, 0.55f), V(0.36f, 0.5f, 0.34f));
                    Part(r, Shape.Sphere, Lit("#B8693D"), V(0, 0.62f, -0.12f), V(0.62f, 0.92f, 0.92f));
                    Part(r, Shape.Sphere, Lit("#D99A5B"), V(0, 0.62f, -0.12f), V(0.7f, 0.6f, 0.6f));
                    Part(r, Shape.Sphere, Lit("#8A4A2B"), V(0, 0.62f, -0.12f), V(0.76f, 0.26f, 0.26f));
                    for (int s = -1; s <= 1; s += 2)
                        Part(r, Shape.Cylinder, Lit("#E9CFA2"), V(s * 0.12f, 0.75f, 0.6f), V(0.05f, 0.15f, 0.05f));
                    Eyes(r, 0.12f, 0.93f, 0.6f, 0.15f);
                    break;
                case "stag":
                    Beetle(r, "#5B3A29", "#3A2620");
                    for (int s = -1; s <= 1; s += 2)
                    {
                        Part(r, Shape.Capsule, Lit("#2B1C18"), V(s * 0.22f, 0.4f, 0.85f), V(0.11f, 0.24f, 0.11f), V(90, s * 25, 0));
                        Part(r, Shape.Capsule, Lit("#2B1C18"), V(s * 0.24f, 0.4f, 1.15f), V(0.1f, 0.2f, 0.1f), V(90, -s * 35, 0));
                    }
                    break;
                case "king":
                    Beetle(r, "#7A2E2A", "#4B1C22");
                    Part(r, Shape.Capsule, Lit("#2A1518"), V(0, 0.72f, 0.82f), V(0.13f, 0.38f, 0.13f), V(50, 0, 0));
                    for (int s = -1; s <= 1; s += 2)
                        Part(r, Shape.Capsule, Lit("#2A1518"), V(s * 0.1f, 1.0f, 1.12f), V(0.09f, 0.16f, 0.09f), V(35, 0, -s * 45));
                    Part(r, Shape.Cylinder, Glow("#FFC93C"), V(0, 0.92f, 0.1f), V(0.36f, 0.06f, 0.36f));
                    for (int i = 0; i < 5; i++)
                    {
                        var q = Quaternion.Euler(0, i * 72, 0) * V(0, 0, 0.15f);
                        Part(r, Shape.Cone, Glow("#FFC93C"), V(q.x, 1.06f, q.z + 0.1f), V(0.1f, 0.2f, 0.1f));
                    }
                    break;
                case "firefly":
                    Part(r, Shape.Capsule, Lit("#3C3550"), V(0, 0.45f, 0.12f), V(0.3f, 0.3f, 0.3f), V(90, 0, 0));
                    Part(r, Shape.Sphere, Glow("#E6FF5C"), V(0, 0.43f, -0.32f), V(0.46f, 0.44f, 0.52f));
                    Part(r, Shape.Sphere, Lit("#E8604C"), V(0, 0.48f, 0.4f), V(0.34f, 0.32f, 0.3f));
                    for (int s = -1; s <= 1; s += 2) Wing(r, s, Glass("#DDF6FF", 0.55f), V(0.08f, 0.62f, 0.05f), V(0.65f, 0.04f, 0.32f));
                    Eyes(r, 0.11f, 0.52f, 0.52f, 0.13f);
                    break;
                case "goldfish":
                    Part(r, Shape.Sphere, Lit("#FF8A3D"), V(0, 0.5f, 0.05f), V(0.5f, 0.62f, 0.95f));
                    Part(r, Shape.Sphere, Lit("#FFF1DC"), V(0, 0.36f, 0.1f), V(0.42f, 0.4f, 0.75f));
                    Part(r, Shape.Sphere, Lit("#FFB36B"), V(0, 0.62f, -0.58f), V(0.07f, 0.5f, 0.42f), V(-35, 0, 0));
                    Part(r, Shape.Sphere, Lit("#FFB36B"), V(0, 0.38f, -0.58f), V(0.07f, 0.5f, 0.42f), V(35, 0, 0));
                    Part(r, Shape.Sphere, Lit("#FFB36B"), V(0, 0.84f, -0.02f), V(0.06f, 0.3f, 0.5f));
                    for (int s = -1; s <= 1; s += 2) Wing(r, s, Lit("#FFB36B"), V(0.2f, 0.42f, 0.1f), V(0.32f, 0.05f, 0.22f));
                    Eyes(r, 0.2f, 0.58f, 0.34f, 0.17f);
                    break;
                case "puffer":
                    Part(r, Shape.Sphere, Lit("#F2C84B"), V(0, 0.52f, 0), V(0.95f, 0.9f, 0.95f));
                    Part(r, Shape.Sphere, Lit("#FFF7E0"), V(0, 0.42f, 0.03f), V(0.88f, 0.72f, 0.88f));
                    for (int i = 0; i < 14; i++)
                    {
                        var d = Quaternion.Euler(-20 - (i % 3) * 28, i * 137.5f, 0) * Vector3.forward;
                        if (d.z > 0.75f) continue;
                        var spike = Part(r, Shape.Cone, Lit("#C98A2B"), V(0, 0.52f, 0) + d * 0.52f, V(0.1f, 0.2f, 0.1f));
                        spike.localRotation = Quaternion.FromToRotation(Vector3.up, d);
                    }
                    Part(r, Shape.Sphere, Lit("#C98A2B"), V(0, 0.52f, -0.56f), V(0.06f, 0.36f, 0.3f));
                    for (int s = -1; s <= 1; s += 2) Wing(r, s, Lit("#C98A2B"), V(0.44f, 0.5f, 0.05f), V(0.28f, 0.05f, 0.22f));
                    Eyes(r, 0.25f, 0.68f, 0.36f, 0.22f);
                    break;
                case "scorpion":
                    Legs(r, "#6E3B52", 0.4f, 0.22f);
                    Part(r, Shape.Sphere, Lit("#A34F6B"), V(0, 0.32f, 0), V(0.62f, 0.4f, 1.0f));
                    var tail = new[] { V(0, .42f, -.55f), V(0, .68f, -.76f), V(0, .97f, -.72f), V(0, 1.18f, -.5f) };
                    for (int i = 0; i < 4; i++) Part(r, Shape.Sphere, Lit(i % 2 == 0 ? "#8C4160" : "#A34F6B"), tail[i], V(0.3f - i * 0.03f));
                    Part(r, Shape.Cone, Glow("#B8F04A"), V(0, 1.18f, -0.28f), V(0.15f, 0.3f, 0.15f), V(100, 0, 0));
                    for (int s = -1; s <= 1; s += 2)
                    {
                        Part(r, Shape.Capsule, Lit("#6E3B52"), V(s * 0.4f, 0.3f, 0.52f), V(0.12f, 0.24f, 0.12f), V(90, s * 25, 0));
                        Part(r, Shape.Sphere, Lit("#C4607F"), V(s * 0.5f, 0.32f, 0.85f), V(0.28f, 0.22f, 0.4f));
                    }
                    Eyes(r, 0.13f, 0.48f, 0.4f, 0.14f);
                    break;
            }
            return r;
        }

        static void Beetle(Transform r, string shell, string head)
        {
            Legs(r, head, 0.46f, 0.26f);
            Part(r, Shape.Sphere, Lit(shell), V(0, 0.44f, -0.15f), V(0.95f, 0.72f, 1.1f));
            Part(r, Shape.Sphere, Lit(head), V(0, 0.42f, 0.38f), V(0.75f, 0.55f, 0.5f));
            Part(r, Shape.Cube, Lit(head), V(0, 0.79f, -0.15f), V(0.03f, 0.04f, 0.65f));
            Eyes(r, 0.2f, 0.52f, 0.56f);
        }

        /// <summary>손잡이가 원점, 날이 +Y 방향입니다.</summary>
        public static Transform Weapon(string id, Transform parent)
        {
            var r = Root(parent, "Weapon_" + id);
            if (TryOverride(id, r)) return r;
            switch (id)
            {
                case "twig":
                    Part(r, Shape.Cylinder, Lit("#8A5A3B"), V(0, 0.45f, 0), V(0.08f, 0.55f, 0.08f));
                    Part(r, Shape.Sphere, Lit("#7CC04B"), V(0.12f, 0.85f, 0), V(0.26f, 0.05f, 0.14f), V(0, 0, 35));
                    break;
                case "spear":
                    Part(r, Shape.Cylinder, Lit("#A9744F"), V(0, 0.6f, 0), V(0.07f, 1.0f, 0.07f));
                    Part(r, Shape.Cone, Lit("#6FA84A"), V(0, 1.8f, 0), V(0.2f, 0.55f, 0.2f));
                    break;
                case "hammer":
                    Part(r, Shape.Cylinder, Lit("#8A5A3B"), V(0, 0.45f, 0), V(0.09f, 0.65f, 0.09f));
                    Part(r, Shape.Cube, Lit("#8E98A5"), V(0, 1.1f, 0), V(0.4f, 0.42f, 0.7f));
                    break;
                case "bubblegun":
                    Part(r, Shape.Cylinder, Lit("#A9744F"), V(0, 0.35f, 0), V(0.16f, 0.4f, 0.16f));
                    Part(r, Shape.Sphere, Glass("#5EC8F2", 0.7f), V(0, 0.15f, 0.2f), V(0.36f));
                    Part(r, Shape.Cylinder, Lit("#F2EAD3"), V(0, 0.78f, 0), V(0.24f, 0.05f, 0.24f));
                    break;
                case "glowsword":
                    Part(r, Shape.Cylinder, Lit("#4A3B55"), V(0, 0.05f, 0), V(0.09f, 0.2f, 0.09f));
                    Part(r, Shape.Cube, Lit("#C9CFD6"), V(0, 0.26f, 0), V(0.1f, 0.08f, 0.4f));
                    Part(r, Shape.Cube, Glow("#E6FF5C"), V(0, 0.95f, 0), V(0.05f, 1.3f, 0.18f));
                    break;
            }
            return r;
        }

        /// <summary>자연물. 밑동이 원점이며 비바리움 안에서는 나무 높이가 약 2m입니다.</summary>
        public static Transform Prop(string id, Transform parent)
        {
            var r = Root(parent, "Prop_" + id);
            if (TryOverride(id, r)) return r;
            switch (id)
            {
                case "oak":
                    Part(r, Shape.Cylinder, Lit("#8A5A3B"), V(0, 0.5f, 0), V(0.24f, 0.55f, 0.24f), V(0, 0, 4));
                    Part(r, Shape.Cylinder, Lit("#8A5A3B"), V(0.22f, 0.95f, 0), V(0.1f, 0.3f, 0.1f), V(0, 0, -48));
                    Part(r, Shape.Sphere, Lit("#5FA344"), V(0, 1.45f, 0), V(1.15f, 0.95f, 1.1f));
                    Part(r, Shape.Sphere, Lit("#74B84F"), V(0.42f, 1.3f, 0.15f), V(0.75f, 0.62f, 0.75f));
                    Part(r, Shape.Sphere, Lit("#74B84F"), V(-0.38f, 1.55f, 0.2f), V(0.7f, 0.6f, 0.7f));
                    Part(r, Shape.Sphere, Lit("#86C95C"), V(0.05f, 1.85f, -0.08f), V(0.7f, 0.5f, 0.7f));
                    break;
                case "pine":
                    Part(r, Shape.Cylinder, Lit("#76492F"), V(0, 0.3f, 0), V(0.2f, 0.35f, 0.2f));
                    for (int i = 0; i < 4; i++)
                        Part(r, Shape.Cone, Lit(i % 2 == 0 ? "#3E7F4C" : "#4B9159"), V(0, 0.75f + i * 0.4f, 0), V(1.15f - i * 0.24f, 0.75f, 1.15f - i * 0.24f), V(0, i * 23, 0));
                    break;
                case "willow":
                    Part(r, Shape.Cylinder, Lit("#8C6B4A"), V(0, 0.6f, 0), V(0.22f, 0.65f, 0.22f), V(0, 0, -7));
                    Part(r, Shape.Sphere, Lit("#9CC75B"), V(0, 1.5f, 0), V(1.15f, 0.6f, 1.15f));
                    for (int i = 0; i < 10; i++)
                    {
                        var q = Quaternion.Euler(0, i * 36, 0) * V(0, 0, 0.5f);
                        Part(r, Shape.Capsule, Lit(i % 2 == 0 ? "#9CC75B" : "#84B34B"), V(q.x, 1.08f - (i % 3) * 0.08f, q.z), V(0.12f, 0.48f, 0.12f), V(-q.z * 14, 0, q.x * 14));
                    }
                    break;
                case "cactus":
                    Part(r, Shape.Capsule, Lit("#5E9E6B"), V(0, 0.6f, 0), V(0.36f, 0.65f, 0.36f));
                    for (int s = -1; s <= 1; s += 2)
                    {
                        Part(r, Shape.Capsule, Lit("#5E9E6B"), V(s * 0.26f, 0.6f + s * 0.1f, 0), V(0.18f, 0.18f, 0.18f), V(0, 0, 90));
                        Part(r, Shape.Capsule, Lit("#6BB07A"), V(s * 0.38f, 0.8f + s * 0.1f, 0), V(0.19f, 0.25f, 0.19f));
                    }
                    Part(r, Shape.Sphere, Lit("#FF8FA8"), V(0, 1.24f, 0), V(0.2f, 0.14f, 0.2f));
                    break;
                case "bush":
                    Part(r, Shape.Sphere, Lit("#5AA83F"), V(0, 0.26f, 0), V(0.85f, 0.62f, 0.8f));
                    Part(r, Shape.Sphere, Lit("#6FBF4A"), V(0.3f, 0.24f, 0.18f), V(0.55f, 0.46f, 0.55f));
                    Part(r, Shape.Sphere, Lit("#6FBF4A"), V(-0.28f, 0.28f, -0.1f), V(0.55f, 0.5f, 0.55f));
                    for (int i = 0; i < 6; i++)
                    {
                        var d = Quaternion.Euler(-35 - (i % 2) * 25, i * 60, 0) * Vector3.forward;
                        Part(r, Shape.Sphere, Lit("#E8433F"), V(0, 0.26f, 0) + Vector3.Scale(d, V(0.43f, 0.32f, 0.41f)), V(0.09f));
                    }
                    break;
                case "fern":
                    for (int i = 0; i < 8; i++)
                    {
                        var rot = Quaternion.Euler(0, i * 45, 0);
                        var leaf = Part(r, Shape.Sphere, Lit(i % 2 == 0 ? "#4F9A4E" : "#6BB85A"), rot * V(0, 0.32f, 0.26f), V(0.15f, 0.04f, 0.72f));
                        leaf.localRotation = rot * Quaternion.Euler(-42 + (i % 2) * 16, 0, 0);
                    }
                    break;
                case "daisy": Flower(r, "#FFFFFF", "#FFD84D", 0.8f); Flower(Off(r, 0.24f, 0.12f, 0.7f), "#FFFFFF", "#FFD84D", 0.8f); break;
                case "tulip":
                    for (int i = 0; i < 3; i++)
                    {
                        var o = Off(r, (i - 1) * 0.2f, (i % 2) * 0.16f, 1 - i * 0.12f);
                        Part(o, Shape.Cylinder, Lit("#5E9E45"), V(0, 0.32f, 0), V(0.045f, 0.32f, 0.045f));
                        Part(o, Shape.Sphere, Lit(i == 1 ? "#F2C84B" : "#E85D75"), V(0, 0.7f, 0), V(0.2f, 0.28f, 0.2f));
                        Part(o, Shape.Sphere, Lit("#5E9E45"), V(0.08f, 0.22f, 0), V(0.06f, 0.36f, 0.12f), V(0, 0, -22));
                    }
                    break;
                case "mushroom":
                    Mushroom(r, V(0, 0, 0), 0.75f, "#E8604C");
                    Mushroom(r, V(0.34f, 0, 0.12f), 0.4f, "#F2A65A");
                    break;
                case "log":
                    Part(r, Shape.Cylinder, Lit("#8A5A3B"), V(0, 0.2f, 0), V(0.42f, 0.6f, 0.42f), V(0, 0, 90));
                    for (int s = -1; s <= 1; s += 2) Part(r, Shape.Cylinder, Lit("#E0B98A"), V(s * 0.6f, 0.2f, 0), V(0.34f, 0.01f, 0.34f), V(0, 0, 90));
                    Part(r, Shape.Sphere, Lit("#7CC04B"), V(-0.15f, 0.38f, 0), V(0.5f, 0.12f, 0.32f));
                    break;
                case "boulder":
                    Part(r, Shape.Sphere, Lit("#8E98A5"), V(0, 0.3f, 0), V(1.0f, 0.75f, 0.85f), V(8, 20, 6));
                    Part(r, Shape.Sphere, Lit("#A5AEB9"), V(0.38f, 0.16f, 0.22f), V(0.5f, 0.4f, 0.5f));
                    Part(r, Shape.Sphere, Lit("#7CB557"), V(-0.08f, 0.6f, 0), V(0.55f, 0.16f, 0.48f), V(0, 0, 8));
                    break;
                case "arch":
                    for (int i = 0; i <= 6; i++)
                    {
                        float a = i / 6f * Mathf.PI;
                        Part(r, Shape.Sphere, Lit(i % 2 == 0 ? "#A89A86" : "#978A78"), V(Mathf.Cos(a) * 0.65f, 0.12f + Mathf.Sin(a) * 0.95f, 0), V(0.5f - 0.1f * Mathf.Sin(a), 0.48f, 0.46f), V(0, i * 31, i * 17));
                    }
                    break;
                case "crystal":
                    for (int i = 0; i < 5; i++)
                    {
                        float h = i == 0 ? 0.95f : 0.6f - i * 0.06f;
                        var tilt = Quaternion.Euler(0, i * 90, 0) * Quaternion.Euler(i == 0 ? 0 : 32, 0, 0);
                        var c = Part(r, Shape.Cone, Glow(i % 2 == 0 ? "#8FA8FF" : "#B79CF2"), tilt * V(0, h * 0.48f, 0), V(0.24f, h, 0.24f));
                        c.localRotation = tilt;
                    }
                    break;
                case "lily":
                    Part(r, Shape.Cylinder, Lit("#4FA35B"), V(0, 0.02f, 0), V(0.85f, 0.015f, 0.85f));
                    Part(r, Shape.Cylinder, Lit("#5FB56B"), V(0.5f, 0.02f, 0.32f), V(0.5f, 0.015f, 0.5f));
                    for (int i = 0; i < 6; i++)
                    {
                        var q = Quaternion.Euler(0, i * 60, 0);
                        var p = Part(r, Shape.Sphere, Lit("#FFB9CF"), q * V(0, 0.12f, 0.1f), V(0.1f, 0.05f, 0.22f));
                        p.localRotation = q * Quaternion.Euler(-40, 0, 0);
                    }
                    Part(r, Shape.Sphere, Lit("#FFD84D"), V(0, 0.12f, 0), V(0.09f));
                    break;
                case "reed":
                    for (int i = 0; i < 5; i++)
                    {
                        var q = Quaternion.Euler(0, i * 72, 0) * V(0, 0, 0.15f); float h = 1.1f - (i % 3) * 0.2f;
                        Part(r, Shape.Cylinder, Lit("#7DAA4F"), V(q.x, h * 0.5f, q.z), V(0.035f, h * 0.5f, 0.035f), V(q.z * 30, 0, -q.x * 30));
                        if (i % 2 == 0) Part(r, Shape.Capsule, Lit("#8A5A3B"), V(q.x * 1.3f, h, q.z * 1.3f), V(0.1f, 0.15f, 0.1f));
                    }
                    break;
                case "weed":
                    for (int i = 0; i < 7; i++)
                    {
                        var q = Quaternion.Euler(0, i * 51, 0) * V(0, 0, i == 0 ? 0 : 0.18f); float h = 0.55f - (i % 3) * 0.1f;
                        Part(r, Shape.Sphere, Lit(i % 2 == 0 ? "#2F8F6B" : "#45AD7E"), V(q.x, h * 0.5f, q.z), V(0.1f, h, 0.05f), V(q.z * 60, i * 40, -q.x * 60));
                    }
                    break;
                case "coral":
                    foreach (var (x, h, t) in new[] { (0f, 0.55f, 0f), (0.16f, 0.4f, -28f), (-0.16f, 0.42f, 28f), (0.05f, 0.34f, -52f), (-0.06f, 0.3f, 54f) })
                    {
                        Part(r, Shape.Capsule, Lit("#FF7F6E"), V(x, h * 0.6f, 0), V(0.1f, h * 0.5f, 0.1f), V(x * 80, 0, t));
                        Part(r, Shape.Sphere, Lit("#FFB3A6"), V(x, h * 0.6f, 0) + Quaternion.Euler(x * 80, 0, t) * V(0, h * 0.48f, 0), V(0.13f));
                    }
                    break;
                case "shell":
                    Part(r, Shape.Sphere, Lit("#F7B7C5"), V(0, 0.08f, 0), V(0.5f, 0.15f, 0.44f));
                    Part(r, Shape.Sphere, Lit("#FAD4DC"), V(0, 0.24f, -0.16f), V(0.5f, 0.13f, 0.44f), V(-65, 0, 0));
                    Part(r, Shape.Sphere, Glow("#DDF3FF"), V(0, 0.19f, 0.03f), V(0.13f));
                    break;
                case "spring":
                    for (int i = 0; i < 6; i++)
                    {
                        var q = Quaternion.Euler(0, i * 60, 0) * V(0, 0, 0.3f);
                        Part(r, Shape.Sphere, Lit(i % 2 == 0 ? "#7F8B99" : "#98A3B0"), V(q.x, 0.12f, q.z), V(0.34f, 0.32f, 0.3f), V(0, i * 60, 0));
                    }
                    Part(r, Shape.Sphere, Glow("#5EC8F2"), V(0, 0.12f, 0), V(0.4f, 0.2f, 0.4f));
                    break;
                case "branch":
                    Part(r, Shape.Cylinder, Lit("#A9744F"), V(0, 0.08f, 0), V(0.11f, 0.42f, 0.11f), V(0, 0, 90));
                    Part(r, Shape.Cylinder, Lit("#A9744F"), V(0.14f, 0.14f, 0.1f), V(0.07f, 0.18f, 0.07f), V(50, 0, 50));
                    break;
                case "pearl": Part(r, Shape.Sphere, Glow("#B7E6FF"), V(0, 0.13f, 0), V(0.26f)); break;
                case "orb": Part(r, Shape.Sphere, Glow("#FFE24D"), V(0, 0.16f, 0), V(0.3f)); break;
            }
            return r;
        }

        static Transform Off(Transform r, float x, float z, float scale)
        {
            var o = Root(r, "Part"); o.localPosition = V(x, 0, z); o.localScale = V(scale); return o;
        }

        static void Flower(Transform r, string petal, string core, float h)
        {
            Part(r, Shape.Cylinder, Lit("#5E9E45"), V(0, h * 0.5f, 0), V(0.045f, h * 0.5f, 0.045f));
            Part(r, Shape.Sphere, Lit(core), V(0, h + 0.03f, 0), V(0.17f, 0.11f, 0.17f));
            for (int i = 0; i < 7; i++)
            {
                var q = Quaternion.Euler(0, i * 51.4f, 0);
                var p = Part(r, Shape.Sphere, Lit(petal), V(0, h, 0) + q * V(0, 0, 0.17f), V(0.12f, 0.035f, 0.24f));
                p.localRotation = q;
            }
        }

        static void Mushroom(Transform r, Vector3 p, float h, string cap)
        {
            Part(r, Shape.Cylinder, Lit("#F5E6CC"), p + V(0, h * 0.4f, 0), V(h * 0.26f, h * 0.4f, h * 0.26f));
            Part(r, Shape.Sphere, Lit(cap), p + V(0, h * 0.85f, 0), V(h * 0.95f, h * 0.55f, h * 0.95f));
            Part(r, Shape.Sphere, Lit("#FFF6E5"), p + V(h * 0.18f, h * 1.07f, h * 0.12f), V(h * 0.2f, h * 0.1f, h * 0.2f));
        }

        public static Transform PlayerBody(Transform parent)
        {
            var r = Root(parent, "Model_player");
            if (TryOverride("player", r)) return r;
            Part(r, Shape.Capsule, Lit("#3E7CB1"), V(0, 0.75f, 0), V(0.58f, 0.45f, 0.45f));
            Part(r, Shape.Sphere, Lit("#FFD9B8"), V(0, 1.42f, 0), V(0.58f));
            Part(r, Shape.Sphere, Lit("#F2C84B"), V(0, 1.62f, -0.02f), V(0.95f, 0.1f, 0.95f));
            Part(r, Shape.Sphere, Lit("#F2C84B"), V(0, 1.68f, -0.02f), V(0.55f, 0.4f, 0.55f));
            for (int s = -1; s <= 1; s += 2) // 비바리움을 멘 어깨끈
                Part(r, Shape.Cube, Lit("#8A5A3B"), V(s * 0.17f, 0.88f, 0.02f), V(0.08f, 0.62f, 0.5f));
            Eyes(r, 0.12f, 1.42f, 0.24f, 0.11f);
            for (int s = -1; s <= 1; s += 2)
            {
                var leg = Root(r, s < 0 ? "LegL" : "LegR");
                leg.localPosition = V(s * 0.15f, 0.45f, 0);
                Part(leg, Shape.Capsule, Lit("#5B4636"), V(0, -0.22f, 0), V(0.2f, 0.23f, 0.22f));
            }
            Part(r, Shape.Capsule, Lit("#FFD9B8"), V(-0.36f, 0.85f, 0.05f), V(0.15f, 0.25f, 0.15f), V(-15, 0, -15));
            Part(r, Shape.Capsule, Lit("#FFD9B8"), V(0.38f, 0.9f, 0.13f), V(0.15f, 0.24f, 0.15f), V(-50, 0, 12));
            return r;
        }
    }
}
