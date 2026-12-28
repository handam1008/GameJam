using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using static TinyWorld.TinyWorldAssets;
using M = TinyWorld.PlaceholderModels;

namespace TinyWorld
{
    static class FloraBuilder
    {
        const float NearRange = 55f;

        static readonly Dictionary<string, (string root, string tip)> Leaves = new Dictionary<string, (string, string)>
        {
            { "Lime", ("4f9f5e", "a4dc72") }, { "Green", ("3f8f52", "7cc46f") }, { "Teal", ("3d8f86", "84d3bb") }, { "Mint", ("4fb788", "a5ecc2") },
            { "Pink", ("e588aa", "ffd3de") }, { "Sky", ("78b8dc", "cfeefa") }, { "Orange", ("b2542a", "f3a24c") }, { "Gold", ("a9812c", "f0d062") },
            { "Red", ("9a2f33", "ea6a48") }, { "Swamp", ("3a6652", "7da574") }, { "Purple", ("7a5ab4", "cbb4f0") }, { "Pine", ("2c6a55", "5fae7c") },
            { "Frost", ("4a7f78", "e4f3f5") }, { "Ember", ("93382f", "ffa25a") }
        };

        static Color Hex(string code)
        {
            ColorUtility.TryParseHtmlString("#" + code, out var color);
            return color;
        }

        static Texture Picture(string name) => AssetDatabase.LoadAssetAtPath<Texture>($"{Root}/Nature/Textures/{name}.png");

        static Material Paint(string name, string picture, Color color, bool cutout, bool outline, System.Action<Material> more = null) => Material("Nature_" + name, "Toon", m =>
        {
            m.SetTexture("_BaseMap", Picture(picture));
            m.SetColor("_BaseColor", color);
            m.SetColor("_ShadowTint", Color.Lerp(Palette.Shadow, Color.white, 0.2f));
            m.SetColor("_OutlineColor", Palette.Outline);
            m.SetFloat("_Rim", cutout ? 0f : 0.3f);
            m.EnableKeyword("_NEARCUT");
            if (cutout) m.EnableKeyword("_CUTOUT");
            m.SetShaderPassEnabled("SRPDefaultUnlit", outline);
            m.enableInstancing = true;
            more?.Invoke(m);
        });

        static Material Leaf(string shape, string palette, float low, float high)
        {
            var (root, tip) = Leaves[palette];
            string picture = shape == "Pine" ? "Leaf_Pine" : shape == "Common" ? "Leaves_NormalTree" : "Leaves_TwistedTree";
            return Paint($"{shape}_{palette}", picture, Hex(root), true, false, m =>
            {
                m.SetColor("_TopColor", Hex(tip).Alpha(0.92f));
                m.SetVector("_TopRange", new Vector4(low, high));
            });
        }

        static Material Bark(string name, string picture, Color color) => Paint("Bark_" + name, picture, color, false, true);
        static Material Greens => Paint("Leaves", "Leaves", Color.white, true, false, m => m.SetFloat("_Sway", 0.12f));
        static Material Petals => Paint("Flowers", "Flowers", Color.white, true, false, m => m.SetFloat("_Sway", 0.12f));

        static Mesh Shape(string model) => AssetDatabase.LoadAllAssetsAtPath($"{Root}/Nature/Models/{model}.fbx").OfType<Mesh>().First();

        public static WorldFlora.Kind KindOf(string name)
        {
            if (name == "Lantern") return Built(name, 0.3f, M.Lantern, t => { });
            if (name == "Fence") return Built(name, 1.3f, null, Fence);
            string model = name.Split('/')[0], look = name.Split('/')[1], family = model.Split('_')[0];
            var mesh = Shape(model);
            var kind = new WorldFlora.Kind { name = name, mesh = mesh, range = NearRange };
            switch (family)
            {
                case "CommonTree":
                    kind.materials = new[] { Bark("Common", "Bark_NormalTree", Color.white), Leaf("Common", look, 2.2f, 7.5f) };
                    kind.foot = 0.45f; kind.trunk = 0.28f; kind.farMesh = Far(model, mesh, true);
                    break;
                case "Pine":
                    kind.materials = new[] { Bark("Common", "Bark_NormalTree", Color.white), Leaf("Pine", look, 1f, 9f) };
                    kind.foot = 0.4f; kind.trunk = 0.28f; kind.farMesh = Far(model, mesh, true);
                    break;
                case "TwistedTree":
                    kind.materials = new[] { Bark("Twisted", "Bark_TwistedTree", new Color(1.35f, 1.25f, 1.2f)), Leaf("Twisted", look, 5f, 16f) };
                    kind.foot = 1f; kind.trunk = 0.75f; kind.farMesh = Far(model, mesh, true); kind.range = 70f;
                    break;
                case "DeadTree":
                    kind.materials = new[] { Bark(look, "Bark_DeadTree", look == "Ash" ? new Color(1.2f, 1f, 1.25f) : new Color(2.6f, 2.2f, 1.9f)) };
                    kind.foot = 0.6f; kind.trunk = 0.45f; kind.farMesh = Far(model, mesh, false);
                    break;
                case "Bush":
                    kind.materials = mesh.subMeshCount == 2 ? new[] { Leaf("Bush", look, -0.3f, 1.3f), Petals } : new[] { Leaf("Bush", look, -0.3f, 1.3f) };
                    kind.foot = 0.6f; kind.range = 130f;
                    break;
                case "Rock":
                    kind.materials = new[] { Paint("Rock_" + look, look == "Desert" ? "Rocks_Desert_Diffuse" : "Rocks_Diffuse", look == "Dark" ? new Color(0.62f, 0.5f, 0.66f) : new Color(1.3f, 1.3f, 1.3f), false, true) };
                    kind.foot = 1.1f; kind.rock = true; kind.farMesh = mesh;
                    break;
                case "Pebble":
                    kind.materials = new[] { Paint("Path", "PathRocks_Diffuse", new Color(1.3f, 1.3f, 1.3f), false, true) };
                    kind.foot = 0.2f;
                    break;
                case "Mushroom":
                    kind.materials = new[] { Paint("Mushroom", "Mushrooms", new Color(1.15f, 1.15f, 1.15f), false, true) };
                    kind.foot = 0.25f;
                    break;
                default:
                    kind.materials = mesh.subMeshCount == 1 ? new[] { Greens } : model.StartsWith("Flower_3") ? new[] { Petals, Greens } : new[] { Greens, Petals };
                    kind.foot = 0.35f;
                    if (model == "Plant_1_Big") kind.range = 160f;
                    if (model.StartsWith("Fern")) { kind.foot = 2.5f; kind.range = 80f; }
                    break;
            }
            return kind;
        }

        static void Fence(Transform t)
        {
            for (int i = -1; i <= 1; i++) Part("Rod", t, V(i * 1.7f, 0.45f, 0), V(0.24f, 1.5f, 0.24f), M.WoodDark, V(0, i * 40, i * 3));
            foreach (float y in new[] { 0.5f, 0.95f }) Part("Box", t, V(0, y, 0.1f), V(4.1f, 0.18f, 0.1f), M.Wood, V(0, 0, y < 0.6f ? 1.5f : -1f));
        }

        static WorldFlora.Kind Built(string name, float foot, GameObject prefab, System.Action<Transform> build)
        {
            var root = prefab != null ? Object.Instantiate(prefab) : new GameObject(name);
            build(root.transform);
            MeshMerge.Merge(root.transform);
            var renderers = root.GetComponentsInChildren<MeshRenderer>();
            var materials = renderers.Select(r => r.sharedMaterial).Distinct().ToArray();
            var mesh = Mesh("Set_" + name, () =>
            {
                var parts = materials.Select(material =>
                {
                    var part = new Mesh { indexFormat = IndexFormat.UInt32 };
                    part.CombineMeshes(renderers.Where(r => r.sharedMaterial == material).Select(r => new CombineInstance { mesh = r.GetComponent<MeshFilter>().sharedMesh, transform = r.localToWorldMatrix }).ToArray(), true);
                    return new CombineInstance { mesh = part };
                }).ToArray();
                var whole = new Mesh { indexFormat = IndexFormat.UInt32 };
                whole.CombineMeshes(parts, false, false);
                return whole;
            });
            Object.DestroyImmediate(root);
            foreach (var material in materials)
            {
                material.enableInstancing = true;
                EditorUtility.SetDirty(material);
            }
            return new WorldFlora.Kind { name = name, mesh = mesh, farMesh = mesh, materials = materials, foot = foot, rock = name == "Fence", trunk = name == "Fence" ? 0f : 0.25f, range = 45f };
        }

        static Mesh Far(string model, Mesh near, bool leaves) => Mesh("Far_" + model, () =>
        {
            var wood = new Mesh { vertices = near.vertices, normals = near.normals, uv = near.uv, colors = near.colors };
            wood.SetTriangles(near.GetTriangles(0), 0);
            wood.Optimize();
            MeshLodUtility.GenerateMeshLods(wood, 8);
            var lods = wood.GetLods(0);
            var lod = lods.FirstOrDefault(l => l.indexCount < 900);
            if (lod.indexCount == 0) lod = lods[lods.Length - 1];

            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var uvs = new List<Vector2>();
            var colors = new List<Color>();
            var kept = new Dictionary<int, int>();
            var trunk = new List<int>();
            var crown = new List<int>();
            Vector3[] v = wood.vertices, n = wood.normals;
            var u = wood.uv;
            var c = wood.colors;
            foreach (int i in wood.triangles.Length > 0 ? AllIndices(wood).Skip((int)lod.indexStart).Take((int)lod.indexCount) : Enumerable.Empty<int>())
            {
                if (!kept.TryGetValue(i, out int at))
                {
                    kept[i] = at = vertices.Count;
                    vertices.Add(v[i]); normals.Add(n[i]); uvs.Add(u[i]); colors.Add(c[i]);
                }
                trunk.Add(at);
            }
            if (leaves) AddLeaves(near, vertices, normals, uvs, colors, crown);
            var mesh = new Mesh();
            mesh.SetVertices(vertices); mesh.SetNormals(normals); mesh.SetUVs(0, uvs); mesh.SetColors(colors);
            mesh.subMeshCount = leaves ? 2 : 1;
            mesh.SetTriangles(trunk, 0);
            if (leaves) mesh.SetTriangles(crown, 1);
            return mesh;
        });

        static int[] AllIndices(Mesh mesh)
        {
            using (var data = UnityEngine.Mesh.AcquireReadOnlyMeshData(mesh))
                return data[0].indexFormat == IndexFormat.UInt16 ? data[0].GetIndexData<ushort>().Select(i => (int)i).ToArray() : data[0].GetIndexData<int>().ToArray();
        }

        static void AddLeaves(Mesh near, List<Vector3> vertices, List<Vector3> normals, List<Vector2> uvs, List<Color> colors, List<int> crown)
        {
            const int keepOneOf = 4;
            const float grow = 1.75f;
            Vector3[] v = near.vertices, n = near.normals;
            var u = near.uv;
            var index = near.GetTriangles(1);
            var owner = Enumerable.Range(0, v.Length).ToArray();
            int Find(int i) { while (owner[i] != i) i = owner[i] = owner[owner[i]]; return i; }
            for (int i = 0; i < index.Length; i += 3) { owner[Find(index[i])] = Find(index[i + 1]); owner[Find(index[i + 2])] = Find(index[i + 1]); }
            int card = 0;
            foreach (var group in Enumerable.Range(0, index.Length / 3).GroupBy(t => Find(index[t * 3])))
            {
                if (card++ % keepOneOf != 0) continue;
                var corners = group.SelectMany(t => new[] { index[t * 3], index[t * 3 + 1], index[t * 3 + 2] }).ToArray();
                var distinct = corners.Distinct().ToList();
                var center = distinct.Aggregate(Vector3.zero, (sum, i) => sum + v[i]) / distinct.Count;
                int start = vertices.Count;
                foreach (int i in distinct)
                {
                    vertices.Add(center + (v[i] - center) * grow); normals.Add(n[i]); uvs.Add(u[i]); colors.Add(Color.white);
                }
                crown.AddRange(corners.Select(i => start + distinct.IndexOf(i)));
            }
        }
    }
}
