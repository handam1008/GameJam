using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using static TinyWorld.TinyWorldAssets;
using M = TinyWorld.PlaceholderModels;

namespace TinyWorld
{
    /// 임시 도형으로 모델, 데이터, 씬을 만든다.
    /// "씬 다시 만들기"는 이미 있는 모델, 재질, 수치를 건드리지 않고 씬만 새로 만든다.
    public static class TinyWorldBuilder
    {
        const string ScenePath = Root + "/Scenes/TinyWorld.unity";
        const string UiPath = Root + "/Prefabs/UI/UI.prefab";
        static System.Random random;

        [MenuItem("TinyWorld/씬 다시 만들기")]
        public static void Build()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            foreach (var folder in new[] { "Meshes", "Materials", "Models", "Prefabs", "Data", "Scenes" })
                if (!AssetDatabase.IsValidFolder($"{Root}/{folder}")) AssetDatabase.CreateFolder(Root, folder);

            KeepUiEdits();
            random = new System.Random(7);
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            BuildScene(BuildDatabase());
            EditorSceneManager.SaveScene(scene, ScenePath);

            var others = EditorBuildSettings.scenes.Where(s => s.path != ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) }.Concat(others).ToArray();
            AssetDatabase.SaveAssets();
            Debug.Log("TinyWorld 씬을 만들었습니다: " + ScenePath);
        }

        /// 하이어라키에서 고친 UI를 프리팹에 저장해, 새로 만든 씬에도 그대로 놓는다.
        static void KeepUiEdits()
        {
            if (!System.IO.File.Exists(ScenePath)) return;
            EditorSceneManager.OpenScene(ScenePath);
            var ui = Object.FindAnyObjectByType<GameUI>(FindObjectsInactive.Include);
            if (ui != null && PrefabUtility.IsPartOfPrefabInstance(ui)) PrefabUtility.ApplyPrefabInstance(ui.gameObject, InteractionMode.AutomatedAction);
        }

        [MenuItem("TinyWorld/임시 모델과 재질까지 다시 만들기")]
        public static void RebuildPlaceholders()
        {
            if (!Application.isBatchMode && !EditorUtility.DisplayDialog("TinyWorld", "Models, Materials, Prefabs의 임시 에셋을 처음 상태로 덮어씁니다. 직접 바꾼 모델도 사라집니다.", "덮어쓰기", "취소")) return;
            Overwrite = true;
            try { Build(); }
            finally { Overwrite = false; }
        }

        static GameDatabase BuildDatabase()
        {
            string[] propNames = { "화산석", "샘물", "바람개비나무", "거목" };

            // 속성마다 앞에 있는 종이 지역 수호자가 된다.
            var species = new[]
            {
                Snail("Volcano", "화산달팽이", Element.Fire, M.VolcanoSnail(), 100f, 14f, 3f, 3f, 1.6f),
                Snail("Desert", "사막달팽이", Element.Fire, M.DesertSnail(), 80f, 11f, 3.5f, 6f, 1.3f),
                Snail("Apple", "왕우렁이", Element.Water, M.AppleSnail(), 95f, 10f, 4f, 6f, 1.3f),
                Snail("Cone", "청자고둥", Element.Water, M.ConeSnail(), 50f, 16f, 4f, 9f, 2f),
                Snail("Violet", "보라고둥", Element.Wind, M.VioletSnail(), 60f, 11f, 4.5f, 8f, 1.3f),
                Snail("SeaButterfly", "바다나비", Element.Wind, M.SeaButterfly(), 45f, 10f, 7f, 7f, 0.9f),
                Snail("Swing", "휘두름달팽이", Element.Earth, M.SwingSnail(), 105f, 15f, 3.2f, 2.5f, 1.7f),
                Snail("Giant", "아프리카왕달팽이", Element.Earth, M.GiantSnail(), 130f, 9f, 3f, 4f, 1.5f),
            };
            var props = WorldLayout.Elements.Select((e, i) =>
            {
                var model = M.Prop(e);
                return Data<PropData>("Prop_" + e, p =>
                {
                    p.displayName = propNames[i];
                    p.element = e;
                    p.model = model;
                });
            }).ToArray();
            var boss = M.Boss();
            var projectile = M.Projectile();

            // 생물 목록은 처음 만들 때만 채운다. 나중에 추가한 종은 그대로 둔다.
            var database = Data<GameDatabase>("GameDatabase", d => { d.species = species; d.props = props; d.bossModel = boss; d.projectile = projectile; });
            database.net = M.ThrownNet();
            database.glowDot = Glow("GlowDot", 0);
            database.glowRing = Glow("GlowRing", 1);
            database.glowTrail = Glow("GlowTrail", 2);
            database.magicCircle = Glow("MagicCircle", 3);
            database.glowSpark = Glow("GlowSpark", 4, 1.6f, null, 1f, true);
            database.solidPiece = Toon("SolidPiece", Color.white);
            database.crystalMesh = Mesh("Crystal");
            database.dropMesh = Mesh("Drop");
            database.rockMesh = Mesh("Rock");
            EditorUtility.SetDirty(database);
            return database;
        }

        static SpeciesData Snail(string key, string name, Element element, GameObject model, float hp, float attack, float speed, float range, float interval) =>
            Data<SpeciesData>($"Snail_{key}", s =>
            {
                s.displayName = name;
                s.element = element;
                s.model = model;
                s.maxHp = hp;
                s.attack = attack;
                s.moveSpeed = speed;
                s.attackRange = range;
                s.attackInterval = interval;
            });

        // ── 씬 ───────────────────────────────────────────

        static float Next(float min, float max) => min + (float)random.NextDouble() * (max - min);

        static Transform Place(GameObject prefab, Transform parent, Vector3 position, float scale = 1f, float? yaw = null)
        {
            var t = ((GameObject)PrefabUtility.InstantiatePrefab(prefab, parent)).transform;
            t.localPosition = position;
            t.localRotation = Quaternion.Euler(0f, yaw ?? Next(0f, 360f), 0f);
            t.localScale = Vector3.one * scale;
            return t;
        }

        static void AddLabel(Transform parent, Vector3 position, string text, float size)
        {
            var label = Group("Label", parent, position).gameObject.AddComponent<WorldLabel>();
            label.text = text;
            label.size = size;
        }

        static void BuildScene(GameDatabase database)
        {
            var atmosphere = BuildAtmosphere();

            var camera = Group("Main Camera").gameObject.AddComponent<Camera>();
            camera.tag = "MainCamera";
            camera.clearFlags = CameraClearFlags.Skybox;
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 600f;
            camera.fieldOfView = 62f;
            camera.gameObject.AddComponent<AudioListener>();
            var data = camera.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            var view = camera.gameObject.AddComponent<ThirdPersonCamera>();

            var manager = Group("GameManager").gameObject.AddComponent<GameManager>();
            PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(UiPath));
            manager.gameObject.AddComponent<Feel>();
            manager.gameObject.AddComponent<Sfx>();
            manager.database = database;
            manager.view = view;
            manager.atmosphere = atmosphere;
            Group("Fx").gameObject.AddComponent<Fx>();

            var marker = Group("TargetMarker").gameObject.AddComponent<TargetMarker>();
            marker.aim = Decal(marker.transform, Vector3.zero, 1f, Glow("AimRing", 1, 1.5f, Palette.Danger)).GetComponent<Renderer>();
            marker.capturable = Decal(marker.transform, Vector3.zero, 1f, Glow("CaptureCircle", 3, 1.8f, Palette.Magic)).GetComponent<Renderer>();

            BuildField(manager);
            BuildPlayer(manager, view);
            BuildArena(manager);
            BuildRoom(manager);
        }

        static VolumeProfile Profile(string name, System.Action<VolumeProfile> setup)
        {
            string path = $"{Root}/Materials/{name}.asset";
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (profile != null) return profile;
            profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, path);
            setup(profile);
            foreach (var component in profile.components) AssetDatabase.AddObjectToAsset(component, profile);
            EditorUtility.SetDirty(profile);
            return profile;
        }

        static Volume GlobalVolume(string name, VolumeProfile profile, float priority)
        {
            var volume = Group(name).gameObject.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = priority;
            volume.sharedProfile = profile;
            return volume;
        }

        static Atmosphere BuildAtmosphere()
        {
            var sun = Group("Sun").gameObject.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 1f;
            RenderSettings.sun = sun;
            RenderSettings.skybox = Material("Sky", "Sky", m =>
            {
                m.SetColor("_TopColor", Palette.SkyTop);
                m.SetColor("_MidColor", Palette.SkyMid);
                m.SetColor("_HorizonColor", Palette.Horizon);
                m.SetColor("_CloudColor", Palette.Cream);
                m.SetColor("_CloudShade", Color.Lerp(Palette.Magic, Palette.Cream, 0.55f));
                m.SetColor("_SunColor", Palette.Sun.Bright(2.2f));
                // 화면에 잘 들어오도록 해는 북쪽 하늘에 그린다.
                m.SetVector("_SunDirection", V(-0.42f, 0.3f, 0.86f).normalized);
            });
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = Palette.SkyMid;
            RenderSettings.ambientEquatorColor = Palette.Horizon;
            RenderSettings.ambientGroundColor = Palette.Wood;

            GlobalVolume("Post Processing", Profile("PostProcessing", p =>
            {
                p.Add<Tonemapping>(true).mode.Override(TonemappingMode.Neutral);
                var bloom = p.Add<Bloom>(true);
                bloom.threshold.Override(1.05f);
                bloom.intensity.Override(0.38f);
                bloom.scatter.Override(0.62f);
                var vignette = p.Add<Vignette>(true);
                vignette.color.Override(Palette.Ink);
                vignette.intensity.Override(0.24f);
                vignette.smoothness.Override(0.45f);
                var color = p.Add<ColorAdjustments>(true);
                color.postExposure.Override(0.28f);
                color.saturation.Override(12f);
                color.contrast.Override(6f);
            }), 0f);
            var tilt = GlobalVolume("Tilt Shift", Profile("TiltShift", p =>
            {
                var depth = p.Add<DepthOfField>(true);
                depth.mode.Override(DepthOfFieldMode.Gaussian);
                depth.gaussianStart.Override(22f);
                depth.gaussianEnd.Override(62f);
                depth.gaussianMaxRadius.Override(1.1f);
                p.Add<Vignette>(true).intensity.Override(0.36f);
            }), 1f);

            var atmosphere = Group("Atmosphere").gameObject.AddComponent<Atmosphere>();
            atmosphere.sun = sun;
            atmosphere.tiltShift = tilt;
            atmosphere.SetIndoor(false);
            return atmosphere;
        }

        static void BuildField(GameManager manager)
        {
            var field = Group("Field");
            Part("Terrain", field, Vector3.zero, Vector3.one, Material("Ground", "Ground", m =>
            {
                m.SetColor("_BaseColor", Palette.Grass);
                m.SetColor("_DarkColor", Color.Lerp(Palette.Grass, Palette.GrassDark, 0.7f));
                m.SetColor("_PathColor", Palette.Path);
                m.SetColor("_ShadowTint", Color.Lerp(Palette.Shadow, Color.white, 0.12f));
                m.SetColor("_HillColor", Palette.Stone);
                m.SetColor("_ArenaColor", Color.Lerp(Palette.StoneDark, Palette.Magic, 0.2f));
                for (int i = 0; i < 4; i++)
                {
                    m.SetVector("_Zone" + i, new Vector4(WorldLayout.Zones[i].x, WorldLayout.Zones[i].y, WorldLayout.ZoneRadius));
                    m.SetColor("_ZoneColor" + i, GroundColor(WorldLayout.Elements[i]));
                }
                m.SetVector("_Arena", new Vector4(WorldLayout.Arena.x, WorldLayout.Arena.y, 27f));
                m.SetFloat("_BaseRadius", WorldLayout.BaseRadius);
                m.SetFloat("_PathWidth", WorldLayout.PathWidth);
            }));
            Box(field, V(0, -0.5f, 38f), V(180f, 1f, 220f));
            Box(field, V(-73, 5, 5), V(2, 20, 144));
            Box(field, V(73, 5, 5), V(2, 20, 144));
            Box(field, V(0, 5, -63), V(154, 20, 2));

            var grass = Group("Grass", field).gameObject.AddComponent<GrassField>();
            grass.material = Toon("GrassBlade", Color.white, null, 0f, 0f, 1f, false);

            for (int i = 0; i < 4; i++) BuildZone(field, i);
            ScatterDecor(field);
            BuildBase(manager, field);
            Ambient(field, V(0, 4, 5), V(110, 7, 100), Palette.Sun.Alpha(0.7f), 26f, 0.16f, V(0.5f, 0.12f, 0.25f), Glow("GlowDot", 0), 8f);
        }

        static Color GroundColor(Element e) =>
            e == Element.Fire ? Color.Lerp(Palette.StoneDark, Palette.Fire, 0.28f)
            : e == Element.Water ? Color.Lerp(Color.Lerp(Palette.Water, Palette.Wind, 0.45f), Palette.Cream, 0.18f)
            : e == Element.Wind ? Color.Lerp(Palette.Wind, Palette.GrassTip, 0.45f)
            : Color.Lerp(Palette.Earth, Palette.Path, 0.3f);

        static void BuildZone(Transform field, int index)
        {
            var element = WorldLayout.Elements[index];
            var at = WorldLayout.Zones[index];
            var root = Group("Zone " + element, field, V(at.x, 0, at.y));
            var zone = root.gameObject.AddComponent<WildZone>();
            zone.element = element;
            zone.guardianPoint = Group("GuardianPoint", root, V(at.x * 0.42f, 0.05f, at.y * 0.38f));
            Decal(root, zone.guardianPoint.localPosition + V(0, 0.03f, 0), 8f, Glow("GuardianCircle_" + element, 3, 1.1f, ElementChart.Color(element), 0.7f));
            AddLabel(root, V(0, 10f, 0), $"{ElementChart.Name(element)}의 땅", 0.32f);

            // 길에서도 어느 속성의 땅인지 보이는 큰 상징물
            Vector3 back = V(Mathf.Sign(at.x) * 26f, 0, Mathf.Sign(at.y) * -9f);
            var dot = Glow("GlowDot", 0);
            switch (element)
            {
                case Element.Fire:
                    Part("Volcano", root, back, V(17, 13, 17), M.DarkStone).gameObject.AddComponent<CapsuleCollider>().radius = 0.36f;
                    Part("Rod", root, back + V(0, 10.6f, 0), V(6f, 0.3f, 6f), M.Lava);
                    for (int i = 0; i < 5; i++) Part("Drop", root, back + Quaternion.Euler(0, i * 72 + 20, 0) * V(0, 2.2f, 7f), V(1.5f, 9.5f, 0.8f), M.Lava, V(-22, i * 72 + 20, 0));
                    foreach (var p in new[] { V(-10, 0.03f, 5), V(6, 0.03f, -9), V(3, 0.03f, 10) }) Pool(root, p, Next(2.2f, 3.4f), M.Lava, M.DarkStone);
                    Ambient(root, V(0, 1, 0), V(40, 1, 40), Palette.Fire, 30f, 0.24f, V(0.3f, 1.5f, 0.1f), dot, 5f);
                    Lamp(root, back + V(0, 12, 0), Palette.Fire, 26f, 12f);
                    break;
                case Element.Water:
                    Pool(root, back * 0.72f, 7.5f, M.Water, M.MossStone);
                    for (int i = 0; i < 9; i++) Part("Rod", root, back * 0.72f + V(Next(-5, 5), 0.17f, Next(-5, 5)), V(1.5f, 0.08f, 1.5f), M.Leaf);
                    foreach (var p in new[] { V(-10, 0.03f, 6), V(7, 0.03f, -10) }) Pool(root, p, Next(2.2f, 3.2f), M.Water, M.Stone);
                    for (int i = 0; i < 3; i++) Place(M.CrystalCluster(element), root, back + V(Next(-3, 3), 0, (i - 1) * 5f), 2.2f + i);
                    Ambient(root, V(0, 1, 0), V(40, 1, 40), Color.Lerp(Palette.Water, Palette.Cream, 0.5f), 18f, 0.36f, V(0.1f, 0.7f, 0.1f), Glow("Bubble", 1, 1.3f), 6f);
                    break;
                case Element.Wind:
                    for (int i = 0; i < 3; i++)
                    {
                        var mill = Place(M.Prop(element), root, back + V(-1.5f * i * Mathf.Sign(at.x), 0, (i - 1) * 9f), 4.2f - i * 0.9f, 180f + 40f * Mathf.Sign(at.x) + 180f);
                        mill.name = "Windmill";
                    }
                    for (int i = 0; i < 7; i++)
                    {
                        var rock = Part("Rock", root, V(Next(-18, 18), Next(4, 9), Next(-18, 18)), V(2.2f, 1.6f, 2.2f) * Next(0.6f, 1.3f), M.MossStone, V(0, Next(0, 360), 0));
                        Wobble(rock, 0.7f, V(3, 0, 3), V(0, 0.5f, 0), default, default, i);
                    }
                    Ambient(root, V(0, 2.5f, 0), V(44, 5, 44), Color.Lerp(Palette.Wind, Palette.Cream, 0.4f), 34f, 0.2f, V(3.2f, 0.2f, 1.2f), dot, 5f);
                    break;
                default:
                    Place(M.DecorTree, root, back, 4.6f);
                    Box(root, back + V(0, 4, 0), V(2.4f, 8, 2.4f));
                    for (int i = 0; i < 12; i++) Place(M.Mushroom, root, V(Next(-19, 19), 0, Next(-19, 19)), Next(0.8f, 2.4f));
                    for (int i = 0; i < 4; i++) Place(M.CrystalCluster(element), root, V(Next(-19, 19), 0, Next(-19, 19)), Next(1f, 1.8f));
                    Ambient(root, V(0, 1.5f, 0), V(40, 3, 40), Palette.Gold, 16f, 0.22f, V(0.2f, 0.25f, 0.1f), dot, 7f);
                    break;
            }
            // 구역 둘레의 바위
            for (int i = 0; i < 16; i++)
            {
                float a = Next(0, Mathf.PI * 2f);
                var edge = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * WorldLayout.ZoneRadius;
                if (WorldLayout.PathDistance(at + edge) < 2.5f) continue;
                Part(i % 2 == 0 ? "Rock" : "Boulder", root, V(edge.x, 0.2f, edge.y), V(1, Next(0.8f, 1.5f), 1) * Next(1f, 2.6f), element == Element.Fire ? M.DarkStone : M.MossStone, V(0, Next(0, 360), 0));
            }
        }

        static void Pool(Transform parent, Vector3 position, float radius, Material liquid, Material rim)
        {
            Part("Rod", parent, position + V(0, 0.03f, 0), V(radius * 2f, 0.1f, radius * 2f), liquid);
            int count = Mathf.CeilToInt(radius * 5f);
            for (int i = 0; i < count; i++)
                Part(i % 2 == 0 ? "Rock" : "Boulder", parent, position + Quaternion.Euler(0, i * 360f / count, 0) * V(0, 0.08f, radius), V(1.3f, Next(0.5f, 0.9f), 1.1f), rim, V(0, Next(0, 360), 0));
        }

        static void ScatterDecor(Transform field)
        {
            var decor = Group("Decor", field);
            var trees = new[] { M.DecorTree, M.DecorTree, M.Pine, M.BlossomTree };
            var used = new List<Vector2>();
            for (int i = 0; i < 900 && used.Count < 150; i++)
            {
                var p = new Vector2(Next(-92, 92), Next(-84, 72));
                bool hill = WorldLayout.Height(p.x, p.y) > 0.3f;
                if (WorldLayout.PathDistance(p) < 3.2f || WorldLayout.Zones.Any(z => Vector2.Distance(z, p) < WorldLayout.ZoneRadius + 2f)) continue;
                if (used.Any(u => Vector2.Distance(u, p) < (hill ? 6f : 7f))) continue;
                used.Add(p);
                var at = V(p.x, WorldLayout.Height(p.x, p.y) - 0.05f, p.y);
                int kind = random.Next(10);
                if (kind < 6 || hill)
                {
                    float scale = Next(1.1f, 1.9f) * (hill ? 1.5f : 1f);
                    var tree = Place(trees[random.Next(trees.Length)], decor, at, scale);
                    if (hill) continue;
                    var trunk = tree.gameObject.AddComponent<CapsuleCollider>();
                    trunk.radius = 0.28f;
                    trunk.height = 3f;
                    trunk.center = V(0, 1.5f, 0);
                }
                else if (kind < 8) Part("Boulder", decor, at + V(0, 0.3f, 0), V(1.4f, 1f, 1.2f) * Next(1f, 2f), M.MossStone, V(0, Next(0, 360), 0)).gameObject.AddComponent<SphereCollider>().radius = 0.4f;
                else for (int k = 0; k < 3; k++) Place(M.Mushroom, decor, at + V(Next(-1f, 1f), 0, Next(-1f, 1f)), Next(0.5f, 1.2f));
            }

            // 먼 풍경: 산과 떠 있는 섬
            var mountain = Toon("Mountain", Color.Lerp(Palette.Stone, Palette.SkyTop, 0.35f), Palette.Cream, 0.9f, 0f, 0f, false, new Vector2(0.5f, 0.56f));
            for (int i = 0; i < 18; i++)
            {
                float a = i * 20f + Next(-6, 6);
                float h = Next(45, 95);
                Part("Peak", decor, Quaternion.Euler(0, a, 0) * V(0, -4, Next(190, 230)) + V(0, 0, 30), V(Next(85, 130), h, Next(80, 110)), mountain, V(0, Next(0, 360), 0));
            }
            foreach (var p in new[] { V(-34, 30, 88), V(52, 36, 70), V(-78, 32, 8), V(82, 28, -22), V(18, 42, 160) })
            {
                var island = Group("Island", decor, p);
                Wobble(island, 0.35f, V(1, 0, 1), V(0, 1.4f, 0), default, default, p.x);
                Part("Dome", island, V(0, -0.4f, 0), V(15, 3.4f, 13), M.Leaf);
                Part("Peak", island, V(0, 0.4f, 0), V(17, 13, 15), M.Stone, V(180, 0, 0));
                Place(M.DecorTree, island, V(-2, 1.1f, 0), 1.8f);
                Place(M.Pine, island, V(3, 0.9f, 1.5f), 1.5f);
                Place(M.BlossomTree, island, V(0.6f, 1, -3), 1.4f);
            }
        }

        static void BuildBase(GameManager manager, Transform field)
        {
            var home = Group("Base", field);
            var table = Group("Table", home, V(0, 0, 2f));
            Box(table, V(0, 0.6f, 0), V(8f, 1.1f, 2.4f));
            for (int i = 0; i < 4; i++) Part("Box", table, V(0, 1.02f, -0.9f + i * 0.6f), V(8.2f, 0.24f, 0.58f), i % 2 == 0 ? M.Wood : M.WoodDark);
            foreach (float x in new[] { -3.5f, 3.5f })
                foreach (float z in new[] { -0.8f, 0.8f }) Part("Rod", table, V(x, 0.45f, z), V(0.34f, 0.95f, 0.34f), M.WoodDark);
            Part("Box", table, V(0, 1.16f, 0), V(7.4f, 0.05f, 1.3f), Toon("TableCloth", Color.Lerp(Palette.Magic, Palette.Shadow, 0.35f)));
            manager.table = table;
            manager.basePoint = Group("BasePoint", home, V(0, 0.05f, -3f));

            var jar = M.Jar();
            manager.tableJars = new JarView[5];
            for (int i = 0; i < 5; i++)
            {
                var instance = Place(jar, table, V(-3f + i * 1.5f, 1.18f, 0), 1.3f, 0f);
                manager.tableJars[i] = instance.GetComponent<JarView>();
            }

            Decal(home, V(0, 0.05f, -3f), 6.5f, Glow("BaseCircle", 3, 1.1f, Palette.Magic, 0.55f));
            var house = Place(M.MushroomHouse, home, V(-7.6f, 0, 6.5f), 1.15f, 140f);
            var wall = house.gameObject.AddComponent<CapsuleCollider>();
            wall.radius = 2.1f;
            wall.height = 6f;
            wall.center = V(0, 3, 0);
            foreach (var p in new[] { V(4.9f, 0, 3.6f), V(-5.8f, 0, 0.4f), V(6.6f, 0, -5f), V(-6.4f, 0, -5.6f) })
            {
                Place(M.Lantern, home, p, 1f);
                Lamp(home, p + V(0, 2.2f, 0), Palette.Gold, 7f, 5f);
            }
            for (int i = 0; i < 5; i++) Place(M.CrystalCluster(i % 2 == 0 ? Element.None : Element.Wind), home, Quaternion.Euler(0, 40 + i * 22, 0) * V(0, 0, 9f), Next(0.6f, 1.2f));
            // 이 게임이 무엇인지 한눈에 보여 주는 커다란 장식용 비바리움
            var monument = Group("Monument", home, V(6.4f, 0, 6.4f));
            Part("Rod", monument, V(0, 0.4f, 0), V(4.4f, 0.8f, 4.4f), M.Stone);
            Part("Torus", monument, V(0, 0.8f, 0), V(4.6f, 2.4f, 4.6f), M.Gold);
            Box(monument, V(0, 2, 0), V(3.6f, 4, 3.6f));
            var showcase = Place(jar, monument, V(0, 0.8f, 0), 3.7f, 0f);
            Object.DestroyImmediate(showcase.GetComponent<JarView>());
            Place(M.BlossomTree, showcase, V(0.06f, 0.09f, 0.05f), 0.19f, 0f);
            Place(M.Mushroom, showcase, V(-0.26f, 0.09f, -0.12f), 0.17f, 0f);
            Place(M.CrystalCluster(Element.Water), showcase, V(0.24f, 0.09f, -0.24f), 0.1f, 0f);
            Place(M.AppleSnail(), showcase, V(-0.08f, 0.09f, -0.29f), 0.13f, 200f);
            Lamp(monument, V(0, 3.4f, 0), Palette.Magic, 8f, 6f);
            Ambient(monument, V(0, 2.6f, 0), V(3.6f, 3, 3.6f), Palette.Magic, 9f, 0.2f, V(0, 0.4f, 0), Glow("GlowDot", 0), 4f);
            for (int i = 0; i < 3; i++) Part("Rod", home, V(-3.4f + i * 1.3f, 0.35f, 8f + i % 2), V(1.1f, 0.7f, 1.1f), M.Wood);
            Place(M.BlossomTree, home, V(-11f, 0, 9.5f), 1.7f);
        }

        static void BuildPlayer(GameManager manager, ThirdPersonCamera view)
        {
            var root = Group("Player", null, V(0, 0.05f, -3f));
            var body = root.gameObject.AddComponent<CharacterController>();
            body.radius = 0.4f;
            body.height = 1.8f;
            body.center = V(0, 0.9f, 0);
            var player = root.gameObject.AddComponent<PlayerController>();
            // 구를 때 몸 가운데를 축으로 돈다.
            var pivot = Group("Pivot", root, V(0, 0.9f, 0));
            var model = Group("Model", pivot);
            var offset = Group("Offset", model, V(0, -0.9f, 0));
            PrefabUtility.InstantiatePrefab(M.Collector(), offset);
            player.model = model;
            player.netTip = Group("NetTip", root, V(0.5f, 1.85f, 0.55f));
            var jar = Place(M.Jar(), offset, V(0, 0.42f, -0.66f), 0.72f, 0f);
            player.backJar = jar.GetComponent<JarView>();
            player.view = view;
            view.target = root;
            manager.player = player;
        }

        static void BuildArena(GameManager manager)
        {
            var arena = Group("Arena");
            var brick = Toon("ArenaWall", Color.Lerp(Palette.Stone, Palette.StoneDark, 0.6f), Palette.Leaf, 0.95f, 0f, 0f, true, new Vector2(0.4f, 0.43f));
            void Wall(Vector3 center, Vector3 size)
            {
                Box(arena, center, size);
                bool alongX = size.x > size.z;
                float length = alongX ? size.x : size.z;
                int count = Mathf.RoundToInt(length / 4.6f);
                for (int i = 0; i < count; i++)
                {
                    float offset = (i + 0.5f) * length / count - length / 2f, h = Next(6.5f, 11.5f);
                    Part("Box", arena, V(center.x + (alongX ? offset : 0), h / 2f - 0.6f, center.z + (alongX ? 0 : offset)), V(4.9f, h, 4.3f), brick, V(0, Next(-7, 7), Next(-2, 2)));
                }
            }
            foreach (float x in new[] { -42.5f, 42.5f }) Wall(V(x, 4, 77), V(73, 9, 3));
            foreach (float x in new[] { -31f, 31f }) Wall(V(x, 4, 109), V(3, 9, 66));
            Wall(V(0, 4, 141), V(65, 9, 3));

            for (int i = 0; i < 8; i++)
            {
                float a = 22.5f + i * 45f;
                var p = V(0, 0, 109) + Quaternion.Euler(0, a, 0) * V(0, 0, 26.5f);
                Part("Box", arena, p + V(0, 0.4f, 0), V(3, 0.9f, 3), M.DarkStone, V(0, a, 0));
                Part("Rod", arena, p + V(0, 3.6f, 0), V(1.7f, i % 3 == 0 ? 4f : 6.4f, 1.7f), M.Stone);
                if (i % 3 == 0) continue;
                Part("Box", arena, p + V(0, 7f, 0), V(2.6f, 0.7f, 2.6f), M.MossStone, V(0, a, 0));
                var flame = Part("Drop", arena, p + V(0, 7.3f, 0), V(1.2f, 1.9f, 1.2f), M.Bright(Element.None));
                Wobble(flame, 8f, default, default, V(0.08f, 0.16f, 0.08f), default, i);
                Lamp(arena, p + V(0, 7.6f, 0), Palette.Magic, 14f, 9f);
            }
            Decal(arena, V(0, 0.06f, 109), 46f, Glow("ArenaCircle", 3, 0.9f, Palette.Magic, 0.38f));
            Ambient(arena, V(0, 2, 109), V(50, 3, 50), Palette.Magic, 24f, 0.24f, V(0, 0.6f, 0), Glow("GlowDot", 0), 6f);

            var gate = Group("Gate", arena, V(0, 4, 76));
            gate.gameObject.AddComponent<BoxCollider>().size = V(12, 9, 2);
            foreach (int s in new[] { -1, 1 })
            {
                Part("Box", gate, V(3f * s, 0.6f, 0), V(6f, 10f, 1.5f), M.WoodDark);
                for (int i = 0; i < 3; i++) Part("Box", gate, V(3f * s, -2.6f + i * 3.2f, -0.75f), V(5.6f, 0.45f, 0.35f), M.Gold);
                Part("Boulder", arena, V(7.6f * s, 5.4f, 76), V(5.4f, 15f, 5.4f), brick);
            }
            var seal = Decal(gate, V(0, 0.8f, -1.15f), 7.5f, Glow("GateSeal", 3, 2f, Palette.Magic));
            seal.localRotation = Quaternion.identity;
            manager.gate = gate;
            var label = Group("GateLabel", arena, V(0, 13.5f, 73)).gameObject.AddComponent<WorldLabel>();
            label.size = 0.28f;
            manager.gateLabel = label;

            var root = Group("Boss", arena, V(0, 0.05f, 114), V(0, 180, 0));
            var body = root.gameObject.AddComponent<CharacterController>();
            body.radius = 1.6f;
            body.height = 6f;
            body.center = V(0, 3f, 0);
            var boss = root.gameObject.AddComponent<Boss>();
            boss.model = Group("Model", root);
            PrefabUtility.InstantiatePrefab(M.Boss(), boss.model);
            var shield = Part("Ball", root, V(0, 3.2f, 0), 9.6f, Material("Shield", "Glass", m => { m.SetFloat("_Hex", 1f); m.SetFloat("_Streak", 0f); m.SetFloat("_RimPower", 1.7f); }));
            boss.shieldRenderer = shield.GetComponent<Renderer>();
            boss.shieldRenderer.shadowCastingMode = ShadowCastingMode.Off;
            boss.arenaCenter = Group("ArenaCenter", arena, V(0, 0, 109));
            manager.boss = boss;
        }

        static void BuildRoom(GameManager manager)
        {
            var root = Group("VivariumRoom", null, V(1000, 0, 0));
            var room = root.gameObject.AddComponent<VivariumRoom>();
            // 흙을 쌓고 파고 물을 부을 수 있는 땅. 옆면은 따로 막는다.
            var soil = Toon("VivariumGround", Palette.Grass, null, 0f, 0f, 0f, false);
            Part("Tube", root, V(0, -1, 0), V(28, 1, 28), soil);
            Box(root, V(0, -1.6f, 0), V(32, 1, 32));
            Transform Layer(string name, Material material)
            {
                var layer = Group(name, root);
                layer.gameObject.AddComponent<MeshFilter>();
                layer.gameObject.AddComponent<MeshRenderer>().sharedMaterial = material;
                return layer;
            }
            var ground = Layer("Ground", soil);
            ground.gameObject.AddComponent<MeshCollider>();
            room.ground = ground.GetComponent<Renderer>();
            room.land = ground.gameObject.AddComponent<TerrariumView>();
            room.land.water = Layer("Water", M.Water).GetComponent<MeshFilter>();
            for (int i = 0; i < 24; i++)
            {
                float yaw = i * 15f;
                Box(root, Quaternion.Euler(0, yaw, 0) * V(0, 8, 13.8f), V(4.2f, 18, 0.6f), yaw);
            }

            // 유리병 안: 이끼 언덕, 조약돌, 버섯
            Part("Rod", root, V(0, -1.4f, 0), V(28.6f, 1.4f, 28.6f), M.WoodDark);
            Part("Rod", root, V(0, -2.2f, 0), V(28.4f, 1f, 28.4f), Toon("Pebble", Palette.Path));
            for (int i = 0; i < 26; i++)
            {
                float a = i * 360f / 26f;
                if (Mathf.Abs(Mathf.DeltaAngle(a, 180f)) < 40f) continue;
                var p = Quaternion.Euler(0, a, 0) * V(0, 0, Next(11.9f, 12.7f));
                switch (i % 4)
                {
                    case 0: Part("Dome", root, p, V(3.6f, Next(1.6f, 3f), 3f), M.Leaf, V(0, a, 0)); break;
                    case 1: Part("Rock", root, p + V(0, 0.3f, 0), Next(1.4f, 2.2f), M.MossStone, V(0, Next(0, 360), 0)); break;
                    case 2: Place(M.Mushroom, root, p, Next(1.2f, 2.8f)); break;
                    default: Place(M.CrystalCluster(Element.None), root, p, Next(0.7f, 1.2f)); break;
                }
            }
            var grass = Group("Grass", root).gameObject.AddComponent<GrassField>();
            grass.material = Toon("GrassBlade", Color.white, null, 0f, 0f, 1f, false);
            grass.discRadius = 13f;
            room.land.grass = grass;
            var tube = Part("Tube", root, V(0, -2.4f, 0), V(29.4f, 21f, 29.4f), M.Glass);
            room.glassRim = tube.GetComponent<Renderer>();
            Part("Torus", root, V(0, 18.5f, 0), V(31.5f, 12, 31.5f), M.Gold);
            Ambient(root, V(0, 4, 0), V(20, 7, 20), Palette.Gold, 16f, 0.22f, V(0, 0.2f, 0), Glow("GlowDot", 0), 7f);

            room.residents = Group("Residents", root);
            room.entry = Group("Entry", root, V(0, 0.05f, -9.5f));
            room.exit = Group("Exit", root, V(6.8f, 0.1f, -8.4f));
            Decal(room.exit, V(0, 0.05f, 0), 4f, Glow("ExitCircle", 3, 1.8f, Palette.Magic));
            var exitGem = Part("Crystal", room.exit, V(0, 0.8f, 0), V(1.1f, 1f, 1.1f), M.Magic);
            Wobble(exitGem, 1.8f, default, V(0, 0.2f, 0), default, V(0, 60, 0));
            Lamp(room.exit, V(0, 1.6f, 0), Palette.Magic, 7f, 6f);

            BuildDesk(root);
            manager.room = room;
        }

        /// 유리 밖의 거대한 책상. 내가 작아졌다는 것을 보여준다.
        static void BuildDesk(Transform root)
        {
            var desk = Group("GiantDesk", root);
            for (int i = -3; i <= 3; i++) Part("Box", desk, V(0, -4.8f, i * 24f), V(320, 4.2f, 23.7f), i % 2 == 0 ? M.Wood : Toon("WoodLight", Color.Lerp(Palette.Wood, Palette.Path, 0.25f)));
            Part("Box", desk, V(0, 55, 96), V(420, 150, 6), Toon("RoomWall", Color.Lerp(Palette.Wood, Palette.Shadow, 0.45f), null, 0f, 0f, 0f, false));

            // 늦은 오후 햇살이 드는 창문
            var window = Group("Window", desk, V(22, 72, 92));
            Part("Box", window, Vector3.zero, V(66, 78, 2), Toon("WindowLight", Color.Lerp(Palette.Horizon, Palette.Gold, 0.3f), null, 0f, 0.55f, 0f, false));
            foreach (float x in new[] { -34f, 0f, 34f }) Part("Box", window, V(x, 0, -2), V(4.5f, 84, 4), M.WoodDark);
            foreach (float y in new[] { -40f, 0f, 40f }) Part("Box", window, V(0, y, -2), V(72, 4.5f, 4), M.WoodDark);

            var paper = Toon("Paper", Color.Lerp(Palette.Cream, Palette.Path, 0.4f));
            var covers = new[] { Toon("BookRed", Color.Lerp(Palette.Danger, Palette.Ink, 0.25f)), Toon("BookBlue", Color.Lerp(Palette.SkyTop, Palette.Ink, 0.2f)), Toon("BookGreen", Color.Lerp(Palette.GrassDark, Palette.Ink, 0.15f)) };
            void Book(Vector3 p, Vector3 size, float yaw, int cover)
            {
                var book = Group("Book", desk, p, V(0, yaw, 0));
                Part("Box", book, V(1.2f, 0, 0), V(size.x - 2f, size.y * 0.78f, size.z - 2.4f), paper);
                Part("Box", book, V(0, size.y * 0.46f, 0), V(size.x, size.y * 0.16f, size.z), covers[cover]);
                Part("Box", book, V(0, -size.y * 0.46f, 0), V(size.x, size.y * 0.16f, size.z), covers[cover]);
                Part("Box", book, V(-size.x * 0.48f, 0, 0), V(2f, size.y, size.z), covers[cover]);
                foreach (float z in new[] { -0.3f, 0.3f }) Part("Box", book, V(-size.x * 0.49f, 0, size.z * z), V(2.2f, size.y * 1.03f, 2.4f), M.Gold);
            }
            Book(V(-58, 2, 30), V(52, 9, 68), 18, 0);
            Book(V(-55, 11, 28), V(46, 8, 60), -7, 1);
            Book(V(-57, 19, 30), V(38, 7, 50), 11, 2);

            // 촛대
            var candle = Group("Candle", desk, V(48, -2.7f, 40));
            Part("Rod", candle, V(0, 1, 0), V(34, 2.4f, 34), M.Gold);
            Part("Robe", candle, V(0, 1.6f, 0), V(17, 26, 17), M.White);
            var flame = Group("Flame", candle, V(0, 27.5f, 0));
            Wobble(flame, 7f, V(3, 0, 3), default, V(0.05f, 0.12f, 0.05f));
            Part("Drop", flame, Vector3.zero, V(6.5f, 13f, 6.5f), M.Bright(Element.Fire));
            Part("Drop", flame, V(0, 0.3f, -1.6f), V(3.8f, 8f, 3.8f), M.Flame);
            Lamp(candle, V(0, 34, -6), Color.Lerp(Palette.Gold, Palette.Horizon, 0.4f), 130f, 260f);

            // 깃펜과 물약병, 옆에 놓인 다른 비바리움
            Part("Rod", desk, V(44, -1.4f, -26), V(2.6f, 58, 2.6f), M.Gold, V(90, 38, 0));
            Part("Cone", desk, V(26.2f, -1.4f, -48.8f), V(2.6f, 6, 2.6f), M.WoodDark, V(90, 218, 0));
            void Potion(Vector3 p, float size, Element e)
            {
                var bottle = Group("Potion", desk, p);
                Part("Ball", bottle, V(0, size * 0.45f, 0), size * 0.92f, M.Of(e));
                Part("Rod", bottle, V(0, size, 0), V(0.36f, 0.5f, 0.36f) * size, M.Glass);
                Part("Ball", bottle, V(0, size * 0.45f, 0), size, M.Glass);
                Part("Rod", bottle, V(0, size * 1.28f, 0), V(0.4f, 0.22f, 0.4f) * size, M.Wood);
            }
            Potion(V(18, -2.7f, 58), 17, Element.Wind);
            Potion(V(-8, -2.7f, 64), 13, Element.Water);
            var other = Place(M.Jar(), desk, V(-30, -2.7f, -52), 26f, 0f);
            Object.DestroyImmediate(other.GetComponent<JarView>());
            Place(M.BlossomTree, other, V(0, 0.09f, 0), 0.16f, 0f);
        }
    }
}
