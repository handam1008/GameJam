using System.Collections.Generic;
using System.IO;
using System.Linq;
using TinyWorld;
using UnityEditor;
using UnityEngine;

namespace CJY.VivariumNature.Editor
{
    /// Quaternius Nature 팩으로 비바리움용 환경물 프리팹을 만든다. 메뉴: CJY > Vivarium > Build Nature Props
    /// 재질은 단색 Simple Lit이다. 툰 셰이더와 외곽선은 쓰지 않는다.
    public static class TankNatureBuilder
    {
        const string Root = "Assets/CJY/VivariumNature";
        const string Prefabs = Root + "/Resources/TankNature", Mats = Root + "/Materials";
        const string Pack = "Assets/CJY/Environment/Models/";

        class Part
        {
            public string model;
            public Vector3 at, turn;
            public Vector3 size = Vector3.one;
        }

        class Recipe
        {
            public string prop;
            public Part[] parts;
            /// 원래 모델의 높이나 너비에 맞춘 뒤 곱하는 값
            public float fit = 1f;
            public bool byWidth;
            /// 팩 재질 이름 -> 색
            public Dictionary<string, string> colors = new Dictionary<string, string>();
        }

        static readonly Dictionary<string, string> Palette = new Dictionary<string, string>
        {
            { "Wood", "9A6A48" }, { "LightWood", "D9B48A" }, { "Green", "7CBF5A" }, { "DarkGreen", "559A55" }, { "Leaves", "7CBF5A" },
            { "Rock", "A9B0B8" }, { "Berry", "E8584F" }, { "Pink", "F08BB4" }, { "Cyan", "FFFFFF" }, { "Yellow", "F6CB4E" },
            { "Mushroom_Top", "E2A05C" }, { "Mushroom_Bottom", "F3E2C4" }
        };

        static Part P(string model, float x = 0f, float y = 0f, float z = 0f, float yaw = 0f, float size = 1f) =>
            new Part { model = model, at = new Vector3(x, y, z), turn = new Vector3(0f, yaw, 0f), size = Vector3.one * size };

        static readonly Recipe[] Recipes =
        {
            new Recipe { prop = "Nature_Oak", parts = new[] { P("CommonTree_1") } },
            new Recipe { prop = "Nature_Pine", parts = new[] { P("PineTree_3") }, colors = { { "Green", "4F9A6B" } } },
            new Recipe { prop = "Nature_Willow", parts = new[] { P("Willow_3") }, colors = { { "DarkGreen", "8CC264" } } },
            new Recipe { prop = "Prop_Earth", parts = new[] { P("CommonTree_5") }, colors = { { "Green", "5FAE58" } } },
            new Recipe { prop = "Nature_Bush", parts = new[] { P("BushBerries_1") }, byWidth = true },
            new Recipe { prop = "Nature_Cactus", parts = new[] { P("CactusFlowers_2") }, colors = { { "Green", "5DB074" } } },
            new Recipe { prop = "Nature_Fern", parts = new[] { P("Plant_3") }, byWidth = true, colors = { { "DarkGreen", "4FA262" } } },
            new Recipe { prop = "Nature_Daisy", parts = new[] { P("Flowers"), P("Flowers", 0.3f, 0f, 0.05f, 140f, 0.8f) } },
            new Recipe { prop = "Nature_Tulip", parts = new[] { P("Flowers", yaw: 60f), P("Flowers", 0.25f, 0f, 0.1f, 200f, 0.85f) }, colors = { { "Cyan", "F0708F" }, { "Yellow", "FFD98A" } } },
            new Recipe { prop = "Nature_Reed", parts = new[] { P("Wheat"), P("Grass", 0.1f, 0f, 0.1f, 40f, 0.75f), P("Wheat", -0.2f, 0f, 0.12f, 130f, 0.85f) }, colors = { { "Yellow", "C58A4E" } } },
            new Recipe { prop = "Nature_Weed", parts = new[] { P("Grass_2"), P("Grass", 0.22f, 0f, 0.1f, 70f, 0.8f), P("Grass_2", -0.15f, 0f, 0.2f, 160f, 0.7f) }, colors = { { "Green", "45B08C" } } },
            new Recipe { prop = "Nature_Lily", parts = new[] { P("Lilypad") }, byWidth = true },
            new Recipe { prop = "Nature_Log", parts = new[] { P("WoodLog", yaw: 90f) }, byWidth = true },
            new Recipe { prop = "Nature_Branch", parts = new[] { new Part { model = "CommonTree_Dead_3", turn = new Vector3(0f, 0f, 84f) } }, byWidth = true },
            new Recipe { prop = "Nature_Boulder", parts = new[] { P("Rock_Moss_4", yaw: 90f) }, byWidth = true },
            new Recipe { prop = "Nature_SpringStone", parts = Enumerable.Range(0, 6).Select(i => P(i % 2 == 0 ? "Rock_Moss_4" : "Rock_4", Mathf.Cos(i * 1.047f) * 0.8f, 0f, Mathf.Sin(i * 1.047f) * 0.8f, 90f - i * 60f, 0.55f)).ToArray(), byWidth = true },
            new Recipe { prop = "Nature_Arch", byWidth = true, parts = new[]
            {
                P("Rock_1", -0.65f, 0f, 0f, 0f, 1.25f), P("Rock_1", 0.65f, 0f, 0f, 170f, 1.25f),
                new Part { model = "Rock_4", at = new Vector3(0f, 1.05f, 0f), turn = new Vector3(0f, 90f, 0f), size = new Vector3(0.8f, 0.7f, 1.45f) }
            } }
        };

        [MenuItem("CJY/Vivarium/Build Nature Props")]
        public static void Build()
        {
            Directory.CreateDirectory(Prefabs);
            Directory.CreateDirectory(Mats);
            AssetDatabase.Refresh();
            var props = AssetDatabase.LoadAssetAtPath<GameDatabase>("Assets/RYU/Data/GameDatabase.asset").props;
            foreach (var prop in props)
            {
                var recipe = Recipes.FirstOrDefault(r => r.prop == prop.name);
                var root = recipe != null ? FromPack(recipe, prop) : Flat(prop);
                root.name = prop.name;
                foreach (var c in root.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
                PrefabUtility.SaveAsPrefabAsset(root, $"{Prefabs}/{prop.name}.prefab");
                Object.DestroyImmediate(root);
            }
            AssetDatabase.SaveAssets();
        }

        static Bounds BoundsOf(GameObject go)
        {
            var all = go.GetComponentsInChildren<Renderer>();
            var b = all[0].bounds;
            foreach (var r in all) b.Encapsulate(r.bounds);
            return b;
        }

        static GameObject FromPack(Recipe recipe, PropData prop)
        {
            var root = new GameObject(prop.name);
            var body = new GameObject("Body").transform;
            body.SetParent(root.transform, false);
            foreach (var part in recipe.parts)
            {
                var asset = AssetDatabase.LoadAssetAtPath<GameObject>(Pack + part.model + ".fbx");
                var holder = new GameObject(part.model).transform;
                holder.SetParent(body, false);
                foreach (var source in asset.GetComponentsInChildren<MeshRenderer>())
                {
                    var piece = new GameObject("Mesh", typeof(MeshFilter), typeof(MeshRenderer)).transform;
                    piece.SetParent(holder, false);
                    piece.localPosition = source.transform.position;
                    piece.localRotation = source.transform.rotation;
                    piece.localScale = source.transform.lossyScale;
                    piece.GetComponent<MeshFilter>().sharedMesh = source.GetComponent<MeshFilter>().sharedMesh;
                    piece.GetComponent<MeshRenderer>().sharedMaterials = source.sharedMaterials.Select(m =>
                    {
                        string name = m.name.Split('.')[0];
                        if (!recipe.colors.TryGetValue(name, out var hex) && !Palette.TryGetValue(name, out hex)) { Debug.LogWarning($"색이 정해지지 않은 재질 {m.name}"); hex = "FFFFFF"; }
                        ColorUtility.TryParseHtmlString("#" + hex, out var color);
                        return Plain(name + "_" + hex, color, Color.black);
                    }).ToArray();
                }
                holder.localPosition = part.at;
                holder.localEulerAngles = part.turn;
                holder.localScale = part.size;
            }
            var before = Object.Instantiate(prop.model, Vector3.zero, Quaternion.identity);
            Bounds old = BoundsOf(before), now = BoundsOf(root);
            Object.DestroyImmediate(before);
            float scale = recipe.fit * (recipe.byWidth ? Mathf.Max(old.size.x, old.size.z) / Mathf.Max(now.size.x, now.size.z) : old.size.y / now.size.y);
            body.localScale = Vector3.one * scale;
            // 나무는 줄기가 원점에 있어야 하고, 나머지는 가운데를 원점에 맞춘다. 바닥은 원래 모델처럼 발밑에 둔다.
            float ground = prop.floats ? old.min.y : 0f;
            body.localPosition = new Vector3(prop.tree ? 0f : -now.center.x * scale, ground - Mathf.Max(now.min.y, -0.1f) * scale, prop.tree ? 0f : -now.center.z * scale);
            Debug.Log($"[TankNature] {prop.name} old {old.size} min {old.min.y:0.00} new {now.size * scale}");
            return root;
        }

        /// 팩에 없는 것(버섯, 수정, 조개 등)은 모양을 그대로 두고 재질만 같은 단색으로 맞춘다.
        static GameObject Flat(PropData prop)
        {
            var root = Object.Instantiate(prop.model);
            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
                r.sharedMaterials = r.sharedMaterials.Select(m =>
                    m == null || m.shader.name != "TinyWorld/Toon" ? Report(prop, m) : Plain("Own_" + m.name, m.GetColor("_BaseColor"), m.GetColor("_EmissionColor"))).ToArray();
            return root;
        }

        static Material Report(PropData prop, Material m)
        {
            Debug.Log($"[TankNature] {prop.name} 그대로 둔 재질 {(m == null ? "없음" : m.name + " / " + m.shader.name)}");
            return m;
        }

        static Material Plain(string name, Color color, Color glow)
        {
            string path = $"{Mats}/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) AssetDatabase.CreateAsset(m = new Material(Shader.Find("Universal Render Pipeline/Simple Lit")), path);
            m.SetColor("_BaseColor", color);
            m.SetColor("_SpecColor", Color.black);
            m.SetFloat("_SpecularHighlights", 0f);
            m.DisableKeyword("_SPECGLOSSMAP");
            m.DisableKeyword("_SPECULAR_COLOR");
            m.enableInstancing = true;
            bool glows = glow.maxColorComponent > 0.001f;
            m.SetColor("_EmissionColor", glow);
            m.globalIlluminationFlags = glows ? MaterialGlobalIlluminationFlags.BakedEmissive : MaterialGlobalIlluminationFlags.EmissiveIsBlack;
            if (glows) m.EnableKeyword("_EMISSION"); else m.DisableKeyword("_EMISSION");
            EditorUtility.SetDirty(m);
            return m;
        }
    }
}
