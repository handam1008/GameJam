using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using static TinyWorld.TinyWorldAssets;
using M = TinyWorld.PlaceholderModels;
using Object = UnityEngine.Object;

namespace TinyWorld
{
    /// <summary>기획한 큰 맵을 BigMapTinyWorld 씬에 짓는다. 지형 자료는 Assets/CHO/Asset/BigMap에 있다.</summary>
    static partial class BigMapBuilder
    {
        const string ScenePath = "Assets/CHO/Scene/BigMapTinyWorld.unity";
        const float U = 1320f / 1150f;

        static Transform field, places;
        static GameManager manager;
        static System.Random dice;

        static float Next(float min, float max) => Mathf.Lerp(min, max, (float)dice.NextDouble());

        // 기획 지도의 좌표(0~1150, 버섯마을 광장 = 700,825)를 게임 좌표로 바꾼다
        static Vector2 P(float x, float y) => new Vector2((x - 700f) * U, (825f - y) * U);
        static Vector3 G(float x, float y, float lift = 0f) => WorldLayout.OnGround(P(x, y), lift);
        static float H(float x, float y) { var p = P(x, y); return WorldLayout.Height(p.x, p.y); }

        [MenuItem("TinyWorld/큰 맵 다시 짓기")]
        static void BuildMenu() { if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) Build(""); }

        static (string name, Action build)[] Parts => new (string, Action)[]
        {
            ("Land", Land), ("Water", Water), ("Lava", Lava), ("Swamp Water", SwampWater), ("Volcano", Volcano), ("Green", Green), ("Sky", Sky), ("Ways", Ways), ("Home", HomeBase), ("Mushroom Village", MushroomVillage), ("Fire Village", FireVillage), ("Lantern Village", LanternVillage),
            ("Shell City", ShellCity), ("Shell Mountain", () => ShellMountain(places)), ("Summit", Summit), ("Marks", Marks), ("Lands", Lands), ("Sea", SeaPlaces), ("Undersea", Undersea), ("Weather", Weather), ("Map Picture", MapPicture)
        };

        // what: 비우면 전부, 이름을 쉼표로 적으면 그 부분만 다시 짓는다
        static void Build(string what)
        {
            var only = what.Split(',').Select(n => n.Trim()).Where(n => n != "" && n != "all").ToArray();
            Big.Begin();
            var scene = EditorSceneManager.OpenScene(ScenePath);
            var roots = scene.GetRootGameObjects();
            GameObject Root(string name) => roots.FirstOrDefault(r => r.name == name);
            field = Root("Field").transform;
            manager = Root("GameManager").GetComponent<GameManager>();

            var map = AssetDatabase.LoadAssetAtPath<TextAsset>(Big.Assets + "/BigWorldMap.bytes");
            if (Root("Big Map Data") is GameObject before) Object.DestroyImmediate(before);
            var data = new GameObject("Big Map Data");
            data.SetActive(false);
            data.AddComponent<BigMapData>().map = map;
            data.SetActive(true);
            data.transform.SetAsFirstSibling();
            WorldLayout.Load(map);

            if (only.Length == 0) foreach (var old in field.Cast<Transform>().Where(t => t.name != "Base").ToArray()) Object.DestroyImmediate(old.gameObject);
            var spent = new System.Text.StringBuilder();
            foreach (var part in Parts)
            {
                if (only.Length > 0 && !only.Contains(part.name)) continue;
                if (field.Find(part.name) is Transform old) Object.DestroyImmediate(old.gameObject);
                var watch = System.Diagnostics.Stopwatch.StartNew();
                dice = new System.Random(Seed(part.name));
                places = Group(part.name, field);
                part.build();
                if (places.childCount == 0 && places.GetComponents<Component>().Length == 1) Object.DestroyImmediate(places.gameObject);
                spent.Append($" {part.name} {watch.ElapsedMilliseconds / 1000f:0.0}초");
            }

            var saving = System.Diagnostics.Stopwatch.StartNew();
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log($"큰 맵 지음:{spent} 저장 {saving.ElapsedMilliseconds / 1000f:0.0}초");
        }

        static Vector4 Rect => new Vector4(WorldLayout.Origin.x, WorldLayout.Origin.y, WorldLayout.Size.x, WorldLayout.Size.y);
        static Vector2 Middle => WorldLayout.Origin + WorldLayout.Size / 2f;

        static void Land()
        {
            var city = P(992, 100);
            places.gameObject.AddComponent<WorldTerrain>().material = Big.Material("BigGround", "BigGround", m =>
            {
                m.SetTexture("_GroundMap", Big.Map("BigGround", true));
                m.SetTexture("_SplatMap", Big.Map("BigSplat", false));
                m.SetTexture("_BiomeMap", Big.Map("BigBiome", false));
                m.SetTexture("_FeatureMap", Big.Map("BigFeature", false));
                m.SetTexture("_ShoreMap", Big.Map("BigShore", false));
                m.SetTexture("_FoamMap", Big.Picture("SeaFoam"));
                m.SetTexture("_DetailMap", Big.Picture("GroundColor"));
                m.SetTexture("_DetailNormal", Big.Picture("GroundNormal"));
                m.SetVector("_MapRect", Rect);
                m.SetColor("_RockColor", new Color(1.1f, 1.05f, 1f, 0.18f));
                m.SetColor("_LavaColor", new Color(1.5f, 0.3f, 0.03f));
                m.SetVector("_City", new Vector4(city.x, city.y, 38f));
                m.SetFloat("_WaterLevel", WorldLayout.WaterLevel);
            });
            Restart(places.GetComponent<WorldTerrain>());
        }

        static void Restart(Behaviour behaviour)
        {
            behaviour.enabled = false;
            behaviour.enabled = true;
        }

        static void Water()
        {
            var sea = Decal(places, new Vector3(Middle.x, WorldLayout.WaterLevel, Middle.y), 4400f, Big.Material("BigSea", "BigSea", m =>
            {
                m.SetTexture("_DepthMap", Big.Map("BigDepth", false));
                m.SetTexture("_ShoreMap", Big.Map("BigShore", false));
                m.SetTexture("_WaveMap", Big.Picture("SeaWaves"));
                m.SetTexture("_FoamMap", Big.Picture("SeaFoam"));
                m.SetVector("_MapRect", Rect);
                m.SetColor("_ShallowColor", new Color(0.1f, 0.42f, 0.42f));
                m.SetColor("_DeepColor", new Color(0.015f, 0.14f, 0.24f));
                m.SetColor("_SwampColor", new Color(0.09f, 0.13f, 0.08f));
                m.SetColor("_FoamColor", new Color(0.93f, 0.96f, 0.97f));
            }));
            sea.name = "Sea";

            // 격자 바깥의 바다 밑바닥. 물속에서 볼 때 끝이 뚫려 보이지 않게 한다
            const float deep = -27f, far = 2165f;
            Vector2 a = WorldLayout.Origin - Vector2.one * 0.5f, b = WorldLayout.Origin + WorldLayout.Size + Vector2.one * 0.5f, c = Middle;
            var basin = Part(Big.Mesh("BigSeaBasin", () =>
            {
                Vector3 At(float x, float z, float y) => new Vector3(x, y, z);
                // 격자 끝 → 먼바다 바닥 → 수면까지 올라오는 테두리. 바닥 끝 너머로 하늘이 보이지 않게 막는다
                Vector3[] Loop(float x0, float z0, float x1, float z1, float y) => new[] { At(x0, z0, y), At(x1, z0, y), At(x1, z1, y), At(x0, z1, y) };
                var rings = new[] { Loop(a.x, a.y, b.x, b.y, deep), Loop(c.x - far, c.y - far, c.x + far, c.y + far, deep - 8f), Loop(c.x - far - 20f, c.y - far - 20f, c.x + far + 20f, c.y + far + 20f, WorldLayout.WaterLevel - 0.1f) };
                var triangles = new System.Collections.Generic.List<int>();
                for (int r = 0; r < 2; r++) for (int i = 0; i < 4; i++) { int j = (i + 1) % 4, k = r * 4; triangles.AddRange(new[] { k + j, k + i + 4, k + i, k + j + 4, k + i + 4, k + j }); }
                var mesh = new Mesh { vertices = rings.SelectMany(q => q).ToArray(), triangles = triangles.ToArray() };
                mesh.RecalculateNormals();
                if (mesh.normals[0].y < 0f) { triangles.Reverse(); mesh.triangles = triangles.ToArray(); mesh.RecalculateNormals(); }
                return mesh;
            }), places, Vector3.zero, Vector3.one, Big.Toon("BigSeaFloor", "7F9A92", null, 0f, 0f, 2f, 0.1f));
            basin.name = "Sea Basin";
            basin.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
        }

        static void Green()
        {
            var flora = Group("Flora", places);
            flora.gameObject.SetActive(false);
            flora.gameObject.AddComponent<WorldFlora>().kinds = WorldLayout.PlantKinds.Select(name => name == "Kelp_1" ? Kelp() : name == "SeaGrass_1" ? SeaGrass() : FloraBuilder.KindOf(name)).ToArray();
            flora.gameObject.SetActive(true);

            var grass = Group("Grass", places).gameObject.AddComponent<GrassField>();
            grass.material = Big.Material("BigGrass", "Grass", m =>
            {
                m.SetTexture("_GroundMap", Big.Map("BigGround", true));
                m.SetTexture("_SplatMap", Big.Map("BigSplat", false));
                m.SetTexture("_BiomeMap", Big.Map("BigBiome", false));
                m.SetVector("_MapRect", Rect);
            });
            Restart(grass);
            Group("Berries", places).gameObject.AddComponent<BerryField>();
        }

        // 물결을 따라 흔들리는 띠 모양 잎 묶음
        static Mesh Ribbons(int count, float spread, float low, float high, float width, int steps, float curl, int seed)
        {
            var random = new System.Random(seed);
            float R(float from, float to) => Mathf.Lerp(from, to, (float)random.NextDouble());
            var points = new System.Collections.Generic.List<Vector3>();
            var normals = new System.Collections.Generic.List<Vector3>();
            var colors = new System.Collections.Generic.List<Color>();
            var uvs = new System.Collections.Generic.List<Vector2>();
            var triangles = new System.Collections.Generic.List<int>();
            for (int n = 0; n < count; n++)
            {
                float around = n * 360f / count + R(-24f, 24f), tall = R(low, high), wide = width * R(0.7f, 1.25f), phase = R(0f, 6f), tint = R(0f, 1f);
                var root = Quaternion.Euler(0f, around, 0f) * new Vector3(0f, 0f, R(0.1f, spread));
                var outward = Quaternion.Euler(0f, around + R(-40f, 40f), 0f);
                int start = points.Count;
                for (int i = 0; i <= steps; i++)
                {
                    float t = i / (float)steps, half = wide * Mathf.Sin(Mathf.PI * Mathf.Lerp(0.16f, 1f, t)) * 0.5f + 0.01f;
                    var middle = root + outward * new Vector3(Mathf.Sin(t * 5.2f + phase) * curl * t, tall * t, Mathf.Cos(t * 4.1f + phase) * curl * t);
                    var side = outward * Quaternion.Euler(0f, 70f * Mathf.Sin(t * 3f + phase), 0f) * Vector3.right;
                    var face = (Vector3.Cross(side, Vector3.up) + Vector3.up * 0.7f).normalized;
                    foreach (int s in new[] { -1, 1 })
                    {
                        points.Add(middle + side * half * s);
                        normals.Add(face);
                        colors.Add(new Color(Mathf.Lerp(0.15f, 1f, t), t, tint, 1f));
                        uvs.Add(new Vector2(0.5f + s * 0.2f, 0.5f));
                    }
                    if (i == steps) continue;
                    int k = start + i * 2;
                    triangles.AddRange(new[] { k, k + 2, k + 1, k + 1, k + 2, k + 3 });
                }
            }
            var mesh = new Mesh();
            mesh.SetVertices(points);
            mesh.SetNormals(normals);
            mesh.SetColors(colors);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        static WorldFlora.Kind Kelp()
        {
            var mesh = Big.Mesh("Kelp", () => Ribbons(9, 0.9f, 5.4f, 8f, 0.62f, 12, 0.55f, 3));
            var far = Big.Mesh("Kelp_Far", () => Ribbons(6, 0.9f, 5.6f, 8f, 0.8f, 5, 0.5f, 3));
            return new WorldFlora.Kind { name = "Kelp_1", mesh = mesh, farMesh = far, foot = 0.5f, range = 45f, reach = 220f, materials = new[] { Big.Leaf("Kelp", "Plain", "1D5A40", "8FB64E", 1.1f, 0.5f) } };
        }

        static WorldFlora.Kind SeaGrass()
        {
            var mesh = Big.Mesh("SeaGrass", () => Ribbons(16, 0.55f, 0.55f, 1.25f, 0.13f, 4, 0.14f, 8));
            return new WorldFlora.Kind { name = "SeaGrass_1", mesh = mesh, farMesh = mesh, foot = 0.3f, range = 30f, reach = 90f, materials = new[] { Big.Leaf("SeaGrass", "Plain", "1F6A52", "86CF8A", 0.5f, 0.5f) } };
        }

        static void Sky()
        {
            var vista = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/RYU/Meshes/Vista.asset");
            var hills = Part(vista, places, new Vector3(Middle.x, 0f, Middle.y), Vector3.one, AssetDatabase.LoadAssetAtPath<Material>("Assets/RYU/Materials/Vista.mat"));
            hills.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            var home = field.Find("Base");
            home.position = new Vector3(0f, WorldLayout.Height(0f, 0f), 0f);
            var player = Object.FindAnyObjectByType<PlayerController>().transform;
            player.position = new Vector3(player.position.x, WorldLayout.Height(player.position.x, player.position.z) + 0.05f, player.position.z);
        }

        public static Material BubbleSkin => Big.Material("Bubble", "BigClear", m =>
        {
            m.SetColor("_BaseColor", Kit.Hex("BFF2FF").Alpha(0.05f));
            m.SetColor("_LowColor", Kit.Hex("9FE6F2").Alpha(0.1f));
            m.SetColor("_RimColor", new Color(0.75f, 1.05f, 1.15f, 0.75f));
            m.SetFloat("_RimPower", 2.1f);
            m.SetVector("_Range", new Vector2(0f, 16f));
            m.SetFloat("_Film", 0.35f);
            m.SetFloat("_Deep", 1f);
            m.SetFloat("_Shine", 0.12f);
            m.SetFloat("_Cull", 0f);
        });

        public static Material DropSkin => Big.Material("Drop", "BigClear", m =>
        {
            m.SetColor("_BaseColor", Kit.Hex("8FE0EE").Alpha(0.42f));
            m.SetColor("_LowColor", Kit.Hex("E6FFFF").Alpha(0.62f));
            m.SetColor("_RimColor", new Color(0.8f, 1.05f, 1.1f, 0.85f));
            m.SetFloat("_RimPower", 2f);
            m.SetVector("_Range", new Vector2(0f, 3.4f));
            m.SetFloat("_Shine", 1.4f);
        });

        public static Material PoolSkin(string hex) => Big.Material("Pool_" + hex, "Water", m =>
        {
            m.SetColor("_BaseColor", Kit.Hex(hex));
            m.SetColor("_LineColor", Color.Lerp(Kit.Hex(hex), Color.white, 0.65f));
            m.SetFloat("_Scale", 0.8f);
        });

        static void Undersea()
        {
            var root = places;
            root.gameObject.AddComponent<UnderwaterView>().far = field.Find("Sky").GetComponentsInChildren<Renderer>();
            var surface = Decal(root, new Vector3(Middle.x, WorldLayout.WaterLevel - 0.06f, Middle.y), 6000f, Big.Material("Underside", "BigUnderside", m => { }));
            surface.name = "Water From Below";
            surface.localRotation = Quaternion.Euler(-90f, 0f, 0f);
        }
    }
}
