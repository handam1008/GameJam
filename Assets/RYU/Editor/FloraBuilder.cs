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
            { "Lime", ("3c7434", "aecf56") }, { "Green", ("2a6238", "7eb24a") }, { "Teal", ("245c52", "6cb486") }, { "Mint", ("37805f", "a4da98") },
            { "Pink", ("b4567e", "ffc4d4") }, { "White", ("b7a0b4", "fff6ee") }, { "Sky", ("5a86b8", "d4ecfa") }, { "Orange", ("96401c", "f4a044") },
            { "Gold", ("8a661c", "efc850") }, { "Red", ("7c2026", "e8623c") }, { "Swamp", ("2c4a3a", "80995a") }, { "Purple", ("574490", "b8a2e6") },
            { "Pine", ("1c463a", "62a066") }, { "Frost", ("35625f", "e8f4f8") }, { "Ember", ("5e2220", "f2883e") }, { "Palm", ("356f36", "b0ce58") },
            { "Stem", ("2f6a35", "8abf52") }, { "Fern", ("6f8f78", "f2ffe0") }, { "Herb", ("7c9478", "fff8e0") }, { "Dry", ("a08058", "ffe2a8") },
            { "Rose", ("c85a86", "ffb0c8") }, { "Blue", ("5470c8", "b0ccff") }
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
            m.SetColor("_ShadowTint", Color.Lerp(Palette.Shadow, Color.white, 0.2f));
            m.enableInstancing = true;
        });

        static Material Bark(string look) => Stone("Bark_" + look, "Bark", Hex(Barks[look].color), Hex("6c9640").Alpha(Barks[look].moss), 0.35f);

        public static Material Rock(string picture, string look)
        {
            var (color, cap, amount, edge) = Stones[look];
            return Stone(picture + "_" + look, "Scan_" + picture, Hex(color), Hex(cap).Alpha(amount), edge);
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
            if (name == "Fence") return Built(name, 1.3f, null, Fence);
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
            return new WorldFlora.Kind { name = name, mesh = mesh, farMesh = mesh, materials = materials, foot = foot, rock = name == "Fence", trunk = name == "Fence" ? 0f : 0.25f, range = 45f, reach = 260f };
        }
    }
}
