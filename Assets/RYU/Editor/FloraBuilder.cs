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
        static readonly Dictionary<string, (string root, string tip)> Leaves = new Dictionary<string, (string, string)>
        {
            { "Lime", ("386027", "92b243") }, { "Green", ("305829", "7da53e") }, { "Teal", ("2d5534", "75a659") }, { "Mint", ("36663a", "8eb761") },
            { "Pink", ("b4567e", "ffc4d4") }, { "White", ("b7a0b4", "fff6ee") }, { "Sky", ("5a86b8", "d4ecfa") }, { "Orange", ("96401c", "f4a044") },
            { "Gold", ("8a661c", "efc850") }, { "Red", ("7c2026", "e8623c") }, { "Swamp", ("314d2a", "7e9a45") }, { "Purple", ("574490", "b8a2e6") },
            { "Pine", ("23432b", "5e8851") }, { "Frost", ("35625f", "e8f4f8") }, { "Ember", ("5e2220", "f2883e") }, { "Palm", ("3d672a", "9eb94b") },
            { "Stem", ("325c27", "82ab42") }, { "Fern", ("6f8f78", "f2ffe0") }, { "Herb", ("7c9478", "fff8e0") }, { "Dry", ("a08058", "ffe2a8") },
            { "Rose", ("c85a86", "ffb0c8") }, { "Blue", ("5470c8", "b0ccff") }, { "Berry", ("4a6b45", "a9c48c") }
        };

        static readonly Dictionary<string, (string color, string cap, float amount, float edge)> Stones = new Dictionary<string, (string, string, float, float)>
        {
            { "Moss", ("8f8f86", "6c9640", 0.95f, 0.6f) }, { "Dark", ("5c5056", "332a30", 0.6f, 0.66f) }, { "Desert", ("cc9c68", "ecca92", 0.85f, 0.62f) },
            { "Snow", ("878da0", "eff5ff", 1f, 0.45f) }, { "Ash", ("57494a", "2e2628", 0.6f, 0.6f) }
        };

        static readonly Dictionary<string, (string color, float moss)> Barks = new Dictionary<string, (string, float)>
        {
            { "Oak", ("76583f", 0.25f) }, { "Birch", ("ddd4c4", 0f) }, { "Cherry", ("6e4c48", 0f) }, { "Giant", ("7a6048", 0.8f) }, { "Pine", ("6a4836", 0.1f) },
            { "Willow", ("5c5240", 0.6f) }, { "Palm", ("a88a64", 0f) }, { "Cactus", ("5f9150", 0f) }, { "Ash", ("463c42", 0f) }, { "Pale", ("b8a287", 0f) }
        };

        static readonly Dictionary<string, (string mesh, string picture, float foot)> Scans = new Dictionary<string, (string, string, float)>
        {
            { "Boulder_1", ("boulder_01_0", "boulder_01", 0.6f) }, { "Boulder_2", ("namaqualand_boulder_02_0", "namaqualand_boulder_02", 0.8f) }, { "Boulder_3", ("namaqualand_boulder_03_0", "namaqualand_boulder_03", 0.8f) },
            { "Moss_1", ("rock_moss_set_01_0", "rock_moss_set_01", 0.8f) }, { "Moss_2", ("rock_moss_set_01_1", "rock_moss_set_01", 0.8f) }, { "Moss_3", ("rock_moss_set_01_4", "rock_moss_set_01", 0.8f) },
            { "Stone_1", ("rock_moss_set_02_3", "rock_moss_set_02", 0.4f) }, { "Stone_2", ("rock_moss_set_02_0", "rock_moss_set_02", 0.4f) }, { "Stone_3", ("rock_moss_set_02_4", "rock_moss_set_02", 0.4f) },
            { "Crag_1", ("rock_face_01_0", "rock_face_01", 1.8f) }, { "Crag_2", ("rock_face_02_0", "rock_face_02", 1.8f) }, { "Cliff_1", ("namaqualand_cliff_02_0", "namaqualand_cliff_02", 5f) },
            { "Log_1", ("dead_tree_trunk_02_0", "dead_tree_trunk_02", 0.8f) }, { "Stump_1", ("tree_stump_01_0", "tree_stump_01", 0.6f) },
            { "Fern_1", ("fern_02_0", "fern_02", 0.4f) }, { "Fern_2", ("fern_02_1", "fern_02", 0.4f) }, { "Shrub_1", ("shrub_02_0", "shrub_02", 0.4f) }, { "Shrub_2", ("shrub_02_1", "shrub_02", 0.4f) },
            { "Herb_1", ("shrub_03_0", "shrub_03", 0.2f) }, { "Herb_2", ("shrub_03_1", "shrub_03", 0.2f) }, { "Weed_1", ("weed_plant_02_0", "weed_plant_02", 0.15f) }, { "Weed_2", ("weed_plant_02_1", "weed_plant_02", 0.15f) }
        };

        static Color Hex(string code)
        {
            ColorUtility.TryParseHtmlString("#" + code, out var color);
            return color;
        }

        static Texture Picture(string name) => AssetDatabase.LoadAssetAtPath<Texture>($"{Root}/Nature/Textures/{name}.png");
        static Mesh Tree(string name) => AssetDatabase.LoadAssetAtPath<Mesh>($"{Root}/Nature/Trees/{name}.tree");
        static Mesh Scan(string name) => AssetDatabase.LoadAssetAtPath<Mesh>($"{Root}/Nature/Scans/{name}.asset");

        static Material Leaf(string picture, string look, float sway = 0.1f, float glow = 0.6f) => Material($"Flora_{picture}_{look}", "Leaf", m =>
        {
            m.SetTexture("_BaseMap", Picture(picture));
            m.SetColor("_RootColor", Hex(Leaves[look].root));
            m.SetColor("_TipColor", Hex(Leaves[look].tip));
            m.SetFloat("_Sway", sway);
            m.SetFloat("_Glow", glow);
            m.enableInstancing = true;
        });

        static Material Stone(string name, string picture, Color color, Color cap, float edge) => Material("Flora_" + name, "Rock", m =>
        {
            m.SetTexture("_BaseMap", Picture(picture));
            m.SetTexture("_BumpMap", Picture(picture + "_Normal"));
            m.SetColor("_BaseColor", color);
            m.SetColor("_CapColor", cap);
            m.SetFloat("_CapEdge", edge);
            m.enableInstancing = true;
        });

        static Material Fruit => Material("BerryFruit", "Toon", m =>
        {
            m.SetColor("_BaseColor", Hex("8c0c18"));
            m.SetFloat("_Smooth", 0.85f);
        });

        static Material Bark(string look) => Stone("Bark_" + look, "Bark", Hex(Barks[look].color), Hex("6c9640").Alpha(Barks[look].moss), 0.35f);

        // 큰 바위는 사방이 막힌 작은 바위 스캔을 겹쳐 만든 더미라 그 스캔의 그림을 입는다
        static readonly Dictionary<string, string> Skins = new Dictionary<string, string>
        {
            { "namaqualand_cliff_02", "namaqualand_boulder_03" }, { "rock_face_01", "rock_moss_set_01" }, { "rock_face_02", "rock_moss_set_01" }
        };

        public static Material Rock(string picture, string look)
        {
            var (color, cap, amount, edge) = Stones[look];
            return Stone(picture + "_" + look, "Scan_" + (Skins.TryGetValue(picture, out var skin) ? skin : picture), Hex(color), Hex(cap).Alpha(amount), edge);
        }

        public static void Boulder(string model, string look, Transform parent, Vector3 center, Vector3 size, Vector3 euler = default)
        {
            var scan = Scans[model];
            var mesh = Scan(scan.mesh);
            var scale = new Vector3(size.x / mesh.bounds.size.x, size.y / mesh.bounds.size.y, size.z / mesh.bounds.size.z);
            Part(mesh, parent, center - Quaternion.Euler(euler) * Vector3.Scale(scale, mesh.bounds.center), scale, Rock(scan.picture, look), euler);
        }

        public static void Plant(string name, Transform parent, float size)
        {
            var kind = KindOf(name);
            Part(kind.mesh, parent, Vector3.zero, Vector3.one * size, kind.materials[0]).GetComponent<MeshRenderer>().sharedMaterials = kind.materials;
        }

        static WorldFlora.Kind Kind(string name, Mesh mesh, Mesh farMesh, float foot, float trunk, float range, float reach, params Material[] materials) =>
            new WorldFlora.Kind { name = name, mesh = mesh, farMesh = farMesh, foot = foot, trunk = trunk, range = range, reach = reach, materials = materials };

        public static WorldFlora.Kind KindOf(string name)
        {
            if (name == "Lantern") return Built(name, 0.3f, M.Lantern, t => { });
            if (name == "Fence") return Built(name, 1.3f, null, MeadowProps.Fence);
            string model = name.Split('/')[0], look = name.Split('/')[1], family = model.Split('_')[0];
            Mesh mesh = Tree(model), far = Tree(model + "_Far");
            switch (family)
            {
                case "Oak": case "Birch": return Kind(name, mesh, far, 0.45f, 0.34f, 48f, 1600f, Bark(family), Leaf("Leaf_Broad", look));
                case "Cherry": return Kind(name, mesh, far, 0.4f, 0.3f, 48f, 1600f, Bark(family), Leaf("Leaf_Blossom", look));
                case "Giant": return Kind(name, mesh, far, 1.4f, 1f, 75f, 1600f, Bark(family), Leaf("Leaf_Broad", look));
                case "Pine": return Kind(name, mesh, far, 0.4f, 0.3f, 48f, 1600f, Bark(family), Leaf("Leaf_Needle", look, 0.05f, 0.35f));
                case "Willow": return Kind(name, mesh, far, 0.6f, 0.5f, 55f, 1600f, Bark(family), Leaf("Leaf_Strand", look, 0.16f), Leaf("Leaf_Broad", look));
                case "Palm": return Kind(name, mesh, far, 0.3f, 0.25f, 48f, 1600f, Bark(family), Leaf("Leaf_Frond", look));
                case "Dead": return Kind(name, mesh, far, 0.45f, 0.36f, 48f, 1600f, Bark(look));
                case "Bush": return model == "Bush_1" ? Kind(name, mesh, far, 0.6f, 0f, 40f, 260f, Leaf("Leaf_Broad", look)) : Kind(name, mesh, far, 0.6f, 0f, 40f, 260f, Leaf("Leaf_Broad", look), Leaf("Leaf_Blossom", "White"));
                case "BerryShrub": return Kind(name, mesh, null, 0.4f, 0f, 60f, 60f, Leaf("Plain", "Stem"), Leaf("Leaf_Shrub", look), Fruit);
                case "Bloom": return Kind(name, mesh, null, 0.4f, 0f, 60f, 60f, Leaf("Plain", "Stem"), Leaf("Leaf_Flower", look));
                case "Cactus": return Kind(name, mesh, far, 0.4f, model == "Cactus_2" ? 0f : 0.34f, 45f, 900f, Bark(family), Leaf("Leaf_Flower", "Rose", 0f));
                case "Tuft": return Kind(name, mesh, null, 0.3f, 0f, 55f, 55f, Leaf("Plain", look, 0.3f));
                case "Agave": return Kind(name, mesh, null, 0.4f, 0f, 90f, 90f, Leaf("Plain", look, 0.02f));
                case "Reed": return Kind(name, mesh, null, 0.4f, 0f, 90f, 90f, Leaf("Plain", look, 0.3f), Bark("Oak"));
                case "Mushroom": return Kind(name, mesh, null, 0.3f, 0f, 60f, 60f, Leaf("Plain", "White", 0f, 0.2f), Leaf("Plain", look, 0f, 0.3f), Leaf("Plain", "White", 0f, 0.2f));
                case "Coral": return Kind(name, mesh, far, 0.3f, 0f, 35f, 110f, Leaf("Plain", look, 0f, 0.4f));
                case "Branch": return Kind(name, mesh, null, 0.5f, 0f, 55f, 55f, Bark(look));
                case "Lily":
                    var lily = Kind(name, mesh, null, 0.5f, 0f, 90f, 90f, Leaf("Plain", look, 0f, 0.3f), Leaf("Leaf_Flower", "Rose", 0f));
                    lily.floats = true;
                    return lily;
            }
            var scan = Scans[model];
            mesh = Scan(scan.mesh);
            far = Scan(scan.mesh + "_Far");
            bool leafy = family == "Fern" || family == "Shrub" || family == "Herb" || family == "Weed";
            if (leafy) return Kind(name, mesh, far, scan.foot, 0f, far != null ? 32f : 50f, far != null ? 110f : 50f, Leaf("Scan_" + scan.picture, look));
            var kind = Kind(name, mesh, far, scan.foot, 0f, family == "Cliff" ? 110f : 50f, family == "Stone" ? 140f : 1600f, Rock(scan.picture, look));
            kind.rock = true;
            return kind;
        }

        static WorldFlora.Kind Built(string name, float foot, GameObject prefab, System.Action<Transform> build)
        {
            var root = prefab != null ? Object.Instantiate(prefab) : new GameObject(name);
            build(root.transform);
            MeshMerge.Merge(root.transform);
            var renderers = root.GetComponentsInChildren<MeshRenderer>();
            var pieces = renderers.SelectMany(r => r.sharedMaterials.Select((material, part) => (r, material, part))).ToArray();
            var materials = pieces.Select(q => q.material).Distinct().ToArray();
            var mesh = Mesh("Meadow_" + name, () =>
            {
                // 재질마다 한 묶음으로 모은다
                var points = new List<Vector3>(); var normals = new List<Vector3>(); var tones = new List<Color>(); var smooth = new List<Vector4>();
                var faces = materials.Select(m => new List<int>()).ToArray();
                foreach (var (r, material, part) in pieces)
                {
                    var from = r.GetComponent<MeshFilter>().sharedMesh;
                    var place = r.transform.localToWorldMatrix; var turn = place.inverse.transpose;
                    int start = points.Count;
                    var ns = from.normals; var cs = from.colors; var outline = new List<Vector4>(); from.GetUVs(3, outline);
                    points.AddRange(from.vertices.Select(v => place.MultiplyPoint3x4(v)));
                    normals.AddRange(ns.Select(n => turn.MultiplyVector(n).normalized));
                    tones.AddRange(cs.Length > 0 ? cs : Enumerable.Repeat(Color.white, ns.Length));
                    smooth.AddRange((outline.Count == ns.Length ? outline.Select(o => (Vector3)o) : ns).Select(n => (Vector4)turn.MultiplyVector(n).normalized));
                    faces[System.Array.IndexOf(materials, material)].AddRange(from.GetTriangles(part).Select(k => start + k));
                }
                // 쓰는 점만 남긴다
                var kept = new Dictionary<int, int>(); var order = new List<int>();
                foreach (var list in faces) for (int k = 0; k < list.Count; k++) { if (!kept.TryGetValue(list[k], out int at)) { at = kept[list[k]] = order.Count; order.Add(list[k]); } list[k] = at; }
                var whole = new Mesh { indexFormat = order.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16, subMeshCount = materials.Length };
                whole.SetVertices(order.Select(k => points[k]).ToList());
                whole.SetNormals(order.Select(k => normals[k]).ToList());
                whole.SetColors(order.Select(k => tones[k]).ToList());
                whole.SetUVs(3, order.Select(k => smooth[k]).ToList());
                for (int k = 0; k < faces.Length; k++) whole.SetTriangles(faces[k], k);
                whole.RecalculateBounds();
                return whole;
            });
            Object.DestroyImmediate(root);
            foreach (var material in materials)
            {
                material.enableInstancing = true;
                EditorUtility.SetDirty(material);
            }
            return new WorldFlora.Kind { name = name, mesh = mesh, farMesh = mesh, materials = materials, foot = foot, rock = name == "Fence", trunk = name == "Fence" ? 0f : 0.25f, range = 45f, reach = 260f };
        }
    }
}
