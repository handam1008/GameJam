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

        [MenuItem("TinyWorld/지도만 다시 만들기")]
        public static void RebuildMap()
        {
            var manager = Object.FindAnyObjectByType<GameManager>();
            random = new System.Random(7);
            var field = GameObject.Find("Field").transform;
            for (int i = field.childCount - 1; i >= 0; i--)
                if (field.GetChild(i).name != "Base") Object.DestroyImmediate(field.GetChild(i).gameObject);
            Object.DestroyImmediate(GameObject.Find("Arena"));
            WorldMapBuilder.Build(field, manager.database);
            WorldMapBuilder.BuildArena(manager);
            EditorUtility.SetDirty(manager);
            EditorSceneManager.MarkSceneDirty(manager.gameObject.scene);
        }

        internal static GameDatabase BuildDatabase()
        {
            var species = new[]
            {
                Snail("Volcano", "화산달팽이", "불타는 땅과 산기슭", "몸 옆에 쇳빛 비늘을 두르고 뜨거운 바위틈에서 삽니다. 화가 나면 껍데기 틈이 붉게 달아오릅니다.", Element.Fire, M.VolcanoSnail(), 100f, 14f, 3f, 3f, 1.6f, Habitat.Rocks, 3f, false, Mat.Stone, Mat.Glow),
                Snail("Desert", "사막달팽이", "모래바람 부는 땅", "비가 올 때까지 몇 해고 잠을 잡니다. 모래색 껍데기가 햇볕을 튕겨 냅니다.", Element.Fire, M.DesertSnail(), 80f, 11f, 3.5f, 6f, 1.3f, Habitat.Sand, 0.2f, false, Mat.Sand, Mat.Stone),
                Snail("Apple", "왕우렁이", "초원의 물가와 늪", "물가 풀줄기에 분홍빛 알을 붙입니다. 느긋해서 처음 사귀기 좋습니다.", Element.Water, M.AppleSnail(), 95f, 10f, 4f, 6f, 1.3f, Habitat.Water, 0.12f, true, Mat.Water, Mat.Pearl),
                Snail("Cone", "청자고둥", "거울 바다와 산호 해안", "예쁜 무늬에 속으면 안 됩니다. 멀리서 작살 같은 이빨을 쏩니다.", Element.Water, M.ConeSnail(), 50f, 16f, 4f, 9f, 2f, Habitat.Water, 0.25f, true, Mat.Pearl, Mat.Water),
                Snail("Violet", "보라고둥", "바람 부는 언덕", "거품으로 뗏목을 엮어 떠다닙니다. 바람이 부는 쪽으로만 여행합니다.", Element.Wind, M.VioletSnail(), 60f, 11f, 4.5f, 8f, 1.3f, Habitat.Water, 0.12f, true, Mat.Water, Mat.Honey),
                Snail("SeaButterfly", "바다나비", "언덕 하늘과 먼 섬", "발이 날개로 변한 작은 고둥입니다. 헤엄이라기보다 날갯짓에 가깝습니다.", Element.Wind, M.SeaButterfly(), 45f, 10f, 7f, 7f, 0.9f, Habitat.Water, 0.2f, true, Mat.Glow, Mat.Pearl),
                Snail("Swing", "휘두름달팽이", "숲과 이끼 땅", "위험하면 껍데기를 몽둥이처럼 휘두릅니다. 도망칠 생각이 별로 없습니다.", Element.Earth, M.SwingSnail(), 105f, 15f, 3.2f, 2.5f, 1.7f, Habitat.Trees, 3f, false, Mat.Wood, Mat.Soil),
                Snail("Giant", "아프리카왕달팽이", "숲 깊은 곳과 늪", "무엇이든 잘 먹고 끝없이 자랍니다. 비바리움 풀이 자주 사라집니다.", Element.Earth, M.GiantSnail(), 130f, 9f, 3f, 4f, 1.5f, Habitat.Grass, 0.25f, false, Mat.Soil, Mat.Fiber),
                Snail("Firefly", "반딧불달팽이", "산기슭과 식은 용암 둘레", "어두워지면 껍데기 점이 하나씩 켜집니다. 친구가 많을수록 더 밝게 깜박입니다.", Element.Fire, M.FireflySnail(), 70f, 12f, 4.2f, 7f, 1.2f, Habitat.Flowers, 3f, false, Mat.Glow, Mat.Honey),
                Snail("Turban", "뿔소라", "산호 해안과 거울 바다", "뿔을 세우고 바위에 붙으면 파도도 떼어 내지 못합니다. 걸음은 아주 느립니다.", Element.Water, M.TurbanSnail(), 125f, 11f, 2.8f, 3f, 1.5f, Habitat.Rocks, 2f, false, Mat.Pearl, Mat.Stone),
                Snail("Glaucus", "푸른갯민숭이", "언덕 벼랑과 바다 위", "껍데기를 버리고 하늘빛 깃을 얻었습니다. 등을 아래로 하고 떠서 새를 속입니다.", Element.Wind, M.GlaucusSnail(), 55f, 14f, 6f, 6f, 1.1f, Habitat.Water, 0.2f, true, Mat.Water, Mat.Glow),
                Snail("Slug", "민달팽이", "늪과 비 온 뒤의 초원", "집이 없어 어디든 갑니다. 등에 새싹을 하나 키우는데 누가 심었는지는 모릅니다.", Element.Earth, M.SlugSnail(), 75f, 12f, 5f, 2.5f, 1f, Habitat.WetSoil, 0.2f, false, Mat.Soil, Mat.Honey),
            };
            var props = new[]
            {
                Great("화산석", Element.Fire, p => { p.rock = true; p.solids = new[] { Solid(0, 0.7f, 0, 1.1f, 0.9f, 1.1f) }; p.gift = Mat.Stone; p.giftCount = 4; }),
                Great("샘물", Element.Water, p => { p.pumps = true; p.gift = Mat.Water; p.giftCount = 6; }),
                Great("바람개비나무", Element.Wind, p => { p.tree = true; p.gift = Mat.Honey; p.giftCount = 2; }),
                Great("거목", Element.Earth, p => { p.tree = true; p.gift = Mat.Wood; p.giftCount = 4; }),
                Nature("Cactus", "선인장", Element.Fire, 4, Mat.Water, 2, p => p.grows = p.growsDry = true),
                Nature("Boulder", "바위", Element.Fire, 4, Mat.Stone, 3, p => { p.rock = true; p.solids = new[] { Solid(0, 0.3f, 0, 0.5f, 0.37f, 0.43f), Solid(0.38f, 0.16f, 0.22f, 0.25f, 0.2f, 0.25f) }; }),
                Nature("Arch", "바위 아치", Element.Fire, 2, Mat.Stone, 3, p => { p.rock = true; p.solids = new[] { Solid(0.65f, 0.55f, 0, 0.25f, 0.3f, 0.23f), Solid(-0.65f, 0.55f, 0, 0.25f, 0.3f, 0.23f) }; }),
                Nature("Crystal", "수정", Element.Ice, 2, Mat.Glow, 2, p => { p.rock = true; p.solids = new[] { Solid(0, 0.3f, 0, 0.24f, 0.35f, 0.24f) }; }),
                Nature("Willow", "버드나무", Element.Water, 2, Mat.Wood, 2, p => p.grows = p.tree = true),
                Nature("Lily", "연잎", Element.Water, 2, Mat.Fiber, 1, p => p.floats = true),
                Nature("Reed", "부들", Element.Water, 2, Mat.Fiber, 1, p => p.grows = true),
                Nature("Weed", "물풀", Element.Water, 2, Mat.Fiber, 1, p => p.grows = true),
                Nature("Coral", "산호", Element.Water, 2, Mat.Pearl, 1),
                Nature("Shell", "조개", Element.Water, 2, Mat.Pearl, 1),
                Nature("SpringStone", "샘돌", Element.Water, 1, Mat.Stone, 2, p => p.rock = p.pumps = true),
                Nature("Bush", "덤불", Element.Wind, 4, Mat.Fiber, 2, p => p.grows = true),
                Nature("Daisy", "데이지", Element.Wind, 4, Mat.Honey, 1, p => p.grows = p.flower = true),
                Nature("Tulip", "튤립", Element.Wind, 4, Mat.Honey, 1, p => p.grows = p.flower = true),
                Nature("Oak", "참나무", Element.Earth, 3, Mat.Wood, 2, p => p.grows = p.tree = true),
                Nature("Pine", "소나무", Element.Ice, 3, Mat.Wood, 2, p => p.grows = p.tree = true),
                Nature("Fern", "고사리", Element.Grass, 2, Mat.Fiber, 1, p => p.grows = true),
                Nature("Mushroom", "버섯", Element.Grass, 2, Mat.Soil, 2, p => p.grows = true),
                Nature("Log", "통나무", Element.Earth, 2, Mat.Wood, 1, p => { p.floats = true; p.draft = 0.12f; }),
                FromMaterial("Branch", "나뭇가지", Mat.Wood, p => { p.floats = true; p.draft = 0.12f; }),
                FromMaterial("Pearl", "물방울구슬", Mat.Pearl),
                FromMaterial("Orb", "빛구슬", Mat.Glow),
            };
            var boss = M.Boss();
            var projectile = M.Projectile();

            var database = Data<GameDatabase>("GameDatabase", d => { d.species = species; d.props = props; d.bossModel = boss; d.projectile = projectile; });
            database.species = species.Concat(database.species.Except(species)).ToArray();
            database.netCover = M.NetCover();
            database.crown = M.Crown();
            database.saddle = M.Saddle();
            database.egg = M.Egg();
            database.berry = M.Berry();
            database.cake = M.Cake();
            database.glowDot = Glow("GlowDot", 0);
            database.glowRing = Glow("GlowRing", 1);
            database.glowTrail = Glow("GlowTrail", 2);
            database.magicCircle = Glow("MagicCircle", 3);
            database.glowSpark = Glow("GlowSpark", 4, 1.6f, null, 1f, true);
            database.solidPiece = Toon("SolidPiece", Color.white);
            database.crystalMesh = Mesh("Crystal");
            database.dropMesh = Mesh("Drop");
            database.rockMesh = Mesh("Rock");
            database.blobMesh = Mesh("Ball");
            EditorUtility.SetDirty(database);
            return database;
        }

        static SpeciesData Snail(string key, string name, string home, string story, Element element, GameObject model, float hp, float attack, float speed, float range, float interval, Habitat habitat, float need, bool swims, params Mat[] gathers) =>
            Data<SpeciesData>($"Snail_{key}", s =>
            {
                s.displayName = name;
                s.home = home;
                s.story = story;
                s.element = element;
                s.model = model;
                s.maxHp = hp;
                s.attack = attack;
                s.moveSpeed = speed;
                s.attackRange = range;
                s.attackInterval = interval;
                s.habitat = habitat;
                s.habitatNeed = need;
                s.swims = swims;
                s.gathers = gathers;
            });

        static Solid Solid(float x, float y, float z, float rx, float ry, float rz) => new Solid { center = V(x, y, z), radius = V(rx, ry, rz) };

        static PropData Great(string name, Element element, System.Action<PropData> setup)
        {
            var model = M.Prop(element);
            return Data<PropData>("Prop_" + element, p =>
            {
                p.displayName = name;
                p.element = element;
                p.model = model;
                p.bonus = 0.25f;
                p.population = 2;
                p.fieldScale = 1f;
                p.tankScale = 0.5f;
                setup(p);
            });
        }

        static PropData Nature(string key, string name, Element element, int population, Mat gift, int count, System.Action<PropData> setup = null)
        {
            var model = M.Nature(key);
            return Data<PropData>("Nature_" + key, p =>
            {
                p.displayName = name;
                p.element = element;
                p.model = model;
                p.population = population;
                p.gift = gift;
                p.giftCount = count;
                setup?.Invoke(p);
            });
        }

        static PropData FromMaterial(string key, string name, Mat material, System.Action<PropData> setup = null) =>
            Nature(key, name, Element.None, 0, material, 0, p =>
            {
                p.fromMaterial = true;
                p.material = material;
                setup?.Invoke(p);
            });

        internal static float Next(float min, float max) => min + (float)random.NextDouble() * (max - min);

        internal static Transform Place(GameObject prefab, Transform parent, Vector3 position, float scale = 1f, float? yaw = null)
        {
            var t = ((GameObject)PrefabUtility.InstantiatePrefab(prefab, parent)).transform;
            t.localPosition = position;
            t.localRotation = Quaternion.Euler(0f, yaw ?? Next(0f, 360f), 0f);
            t.localScale = Vector3.one * scale;
            return t;
        }

        static void BuildScene(GameDatabase database)
        {
            var atmosphere = BuildAtmosphere();

            var camera = Group("Main Camera").gameObject.AddComponent<Camera>();
            camera.tag = "MainCamera";
            camera.clearFlags = CameraClearFlags.Skybox;
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = Atmosphere.FarView;
            camera.fieldOfView = 62f;
            camera.gameObject.AddComponent<AudioListener>();
            var data = camera.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            var view = camera.gameObject.AddComponent<ThirdPersonCamera>();

            var manager = Group("GameManager").gameObject.AddComponent<GameManager>();
            PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(UiPath));
            manager.gameObject.AddComponent<Feel>();
            manager.gameObject.AddComponent<Hazards>();
            manager.gameObject.AddComponent<Sfx>();
            manager.database = database;
            manager.view = view;
            manager.atmosphere = atmosphere;
            Group("Fx").gameObject.AddComponent<Fx>();

            var marker = Group("TargetMarker").gameObject.AddComponent<TargetMarker>();
            marker.aim = Decal(marker.transform, Vector3.zero, 1f, Glow("AimRing", 1, 1.5f, Palette.Danger)).GetComponent<Renderer>();
            marker.capturable = Decal(marker.transform, Vector3.zero, 1f, Glow("CaptureCircle", 3, 1.8f, Palette.Slime)).GetComponent<Renderer>();

            var field = Group("Field");
            WorldMapBuilder.Build(field, database);
            BuildBase(manager, field);
            BuildPlayer(manager, view);
            WorldMapBuilder.BuildArena(manager);
            BuildStudio(manager);
        }

        internal static VolumeProfile Profile(string name, System.Action<VolumeProfile> setup)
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
                m.SetTexture("_CloudMap", AssetDatabase.LoadAssetAtPath<Texture>($"{Root}/Nature/Textures/SkyClouds.png"));
                m.SetColor("_TopColor", Palette.SkyTop);
                m.SetColor("_MidColor", Palette.SkyMid);
                m.SetColor("_HorizonColor", Palette.Horizon);
                m.SetColor("_CloudColor", Palette.Cream);
                m.SetColor("_CloudShade", Color.Lerp(Palette.Magic, Palette.Cream, 0.55f));
                m.SetColor("_SunColor", Palette.Sun.Bright(2.2f));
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
                depth.gaussianStart.Override(45f);
                depth.gaussianEnd.Override(120f);
                depth.gaussianMaxRadius.Override(1.1f);
                p.Add<Vignette>(true).intensity.Override(0.36f);
            }), 1f);

            var atmosphere = Group("Atmosphere").gameObject.AddComponent<Atmosphere>();
            atmosphere.sun = sun;
            atmosphere.tiltShift = tilt;
            atmosphere.moods = MoodBuilder.Build(atmosphere.transform);
            atmosphere.enabled = false;
            atmosphere.enabled = true;
            return atmosphere;
        }

        static void BuildBase(GameManager manager, Transform field)
        {
            var home = Group("Base", field);
            home.gameObject.AddComponent<Merged>();
            var table = Group("Table", home, V(0, 0, 2f));
            Box(table, V(0, 0.6f, 0), V(8f, 1.1f, 2.4f));
            for (int i = 0; i < 4; i++) Part("Box", table, V(0, 1.02f, -0.9f + i * 0.6f), V(8.2f, 0.24f, 0.58f), i % 2 == 0 ? M.Timber : M.DarkTimber);
            foreach (float x in new[] { -3.5f, 3.5f })
                foreach (float z in new[] { -0.8f, 0.8f }) Part("Rod", table, V(x, 0.45f, z), V(0.34f, 0.95f, 0.34f), M.DarkTimber);
            Part("Box", table, V(0, 1.16f, 0), V(7.4f, 0.05f, 1.3f), Toon("TableCloth", Color.Lerp(Palette.Leaf, Palette.Cream, 0.45f)));
            manager.basePoint = Group("BasePoint", home, V(0, 0.05f, -3f));

            Place(M.Nature("Tulip"), table, V(-2.8f, 1.18f, 0.1f), 1.1f, 20f);
            Place(M.Nature("Shell"), table, V(-1.5f, 1.18f, -0.2f), 1.1f, 200f);
            Place(M.Nature("Crystal"), table, V(0.1f, 1.18f, 0.15f), 0.9f, 0f);
            Place(M.Nature("Coral"), table, V(1.6f, 1.18f, -0.1f), 1.1f, 160f);
            Place(M.Nature("Cactus"), table, V(2.9f, 1.18f, 0.1f), 0.8f, 10f);

            Decal(home, V(0, 0.05f, -3f), 6.5f, Glow("BaseCircle", 3, 1.1f, Palette.Slime, 0.55f));
            var house = Place(M.ShellHouse, home, V(-7.6f, 0, 6.5f), 1.15f, 140f);
            var wall = house.gameObject.AddComponent<CapsuleCollider>();
            wall.radius = 2.1f;
            wall.height = 6f;
            wall.center = V(0, 3, 0);
            foreach (var p in new[] { V(4.9f, 0, 3.6f), V(-5.8f, 0, 0.4f), V(6.6f, 0, -5f), V(-6.4f, 0, -5.6f) })
            {
                Place(M.Lantern, home, p, 1f);
                Lamp(home, p + V(0, 2.2f, 0), Palette.Gold, 7f, 5f);
            }
            for (int i = 0; i < 5; i++) Place(M.EmptyShells(i % 2 == 0 ? Element.None : Element.Wind), home, Quaternion.Euler(0, 40 + i * 22, 0) * V(0, 0, 9f), Next(0.6f, 1.2f));
            var monument = Group("Monument", home, V(6.4f, 0, 6.4f));
            Part("Rod", monument, V(0, 0.4f, 0), V(4.4f, 0.8f, 4.4f), M.Stone);
            Part("Torus", monument, V(0, 0.8f, 0), V(4.6f, 2.4f, 4.6f), M.Gold);
            Box(monument, V(0, 2, 0), V(3.6f, 4, 3.6f));
            var showcase = Place(M.Jar(), monument, V(0, 0.8f, 0), 3.7f, 0f);
            Place(M.BlossomTree, showcase, V(0.06f, 0.09f, 0.05f), 0.19f, 0f);
            Place(M.Mushroom, showcase, V(-0.26f, 0.09f, -0.12f), 0.17f, 0f);
            Place(M.EmptyShells(Element.Water), showcase, V(0.24f, 0.09f, -0.24f), 0.1f, 0f);
            Place(M.AppleSnail(), showcase, V(-0.08f, 0.09f, -0.29f), 0.13f, 200f);
            Lamp(monument, V(0, 3.4f, 0), Palette.Sun, 8f, 6f);
            Ambient(monument, V(0, 2.6f, 0), V(3.6f, 3, 3.6f), Palette.Cream, 9f, 0.2f, V(0, 0.4f, 0), Glow("GlowDot", 0), 4f);
            for (int i = 0; i < 3; i++) Part("Stump", home, V(-3.4f + i * 1.3f, 0.35f, 8f + i % 2), V(1.1f, 0.7f, 1.1f), Toon("Stump", Color.white));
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
            var pivot = Group("Pivot", root, V(0, 0.9f, 0));
            var model = Group("Model", pivot);
            var offset = Group("Offset", model, V(0, -0.9f, 0));
            PrefabUtility.InstantiatePrefab(FoxHero.Model(), offset);
            player.model = model;
            manager.tank = BuildTank(Group("Back", offset, V(0, 0.62f, -0.36f)));
            player.view = view;
            player.input = AssetDatabase.LoadAssetAtPath<InputReader>($"{Root}/Data/InputReader.asset");
            view.target = root;
            manager.player = player;
        }

        static VivariumTank BuildTank(Transform back)
        {
            var root = Group("Vivarium", back);
            var tank = root.gameObject.AddComponent<VivariumTank>();
            tank.back = back;
            Material Natural(string name) => AssetDatabase.LoadAssetAtPath<Material>($"Assets/CJY/VivariumPlus/Materials/{name}.mat");
            tank.terrainMaterial = Natural("PlusTerrain");
            tank.grassMaterial = Natural("PlusGrass");
            tank.waterMaterial = Natural("PlusWater");
            root.gameObject.AddComponent<TankMood>().backdrop = Natural("PlusBackdrop");
            tank.honeyMaterial = Material("TankHoney", "TankLiquid", m =>
            {
                m.SetColor("_Deep", Color.Lerp(Palette.Gold, Palette.Wood, 0.6f).Alpha(0.97f));
                m.SetColor("_Shallow", Palette.Gold.Alpha(0.8f));
                m.SetColor("_Sky", Palette.Cream);
                m.SetFloat("_Gloss", 70f);
                m.SetFloat("_Ripple", 0.05f);
                m.SetFloat("_Speed", 0.12f);
            });
            tank.floor = Part("Box", root, Vector3.zero, Vector3.one, M.WoodDark);
            tank.sides = new Transform[4];
            var glass = Material("TankGlass", "Glass", m =>
            {
                m.SetColor("_BaseColor", Color.Lerp(Palette.SkyMid, Palette.Cream, 0.5f).Alpha(0.04f));
                m.SetColor("_RimColor", Palette.Cream.Alpha(0.3f));
                m.SetFloat("_RimPower", 4f);
                m.SetFloat("_Streak", 0f);
            });
            for (int i = 0; i < 4; i++)
            {
                var side = tank.sides[i] = Group("Side", root, Vector3.zero, V(0, i * 90, 0));
                Part("Box", side, Vector3.zero, Vector3.one, glass).GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
                Part("Box", side, Vector3.zero, Vector3.one, M.Wood);
                Part("Box", side, Vector3.zero, Vector3.one, M.Wood);
            }

            var editor = root.gameObject.AddComponent<TankEditor>();
            editor.ring = Group("Brush", root).gameObject.AddComponent<LineRenderer>();
            editor.ring.sharedMaterial = M.Glint;
            editor.ring.useWorldSpace = false;
            editor.ring.loop = true;
            editor.ring.positionCount = 48;
            editor.ring.widthMultiplier = 0.07f;
            editor.ring.shadowCastingMode = ShadowCastingMode.Off;
            editor.waterStream = M.Water;
            editor.honeyStream = M.Gold;
            editor.stream = Part("Rod", root, Vector3.zero, Vector3.one, M.Water).GetComponent<Renderer>();
            editor.stream.shadowCastingMode = ShadowCastingMode.Off;
            return tank;
        }

        static void BuildStudio(GameManager manager)
        {
            var root = Group("VivariumStudio", null, V(3000, 0, 0));
            manager.tank.table = Group("Table", root, V(0, -2.19f, 0));
            Ambient(root, V(0, 3, 0), V(24, 8, 24), Palette.Gold, 12f, 0.14f, V(0, 0.2f, 0), Glow("GlowDot", 0), 7f);
            manager.tank.GetComponent<TankMood>().candle = BuildDesk(root);
        }

        static Light BuildDesk(Transform root)
        {
            var desk = Group("GiantDesk", root);
            for (int i = -3; i <= 3; i++) Part("Box", desk, V(0, -4.8f, i * 24f), V(320, 4.2f, 23.7f), i % 2 == 0 ? M.Wood : Toon("WoodLight", Color.Lerp(Palette.Wood, Palette.Path, 0.25f)));
            Part("Box", desk, V(0, 55, 96), V(420, 150, 6), Toon("RoomWall", Color.Lerp(Palette.Wood, Palette.Shadow, 0.45f), null, 0f, 0f, 0f, false));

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

            var candle = Group("Candle", desk, V(48, -2.7f, 40));
            Part("Rod", candle, V(0, 1, 0), V(34, 2.4f, 34), M.Gold);
            Part("Robe", candle, V(0, 1.6f, 0), V(17, 26, 17), M.White);
            var flame = Group("Flame", candle, V(0, 27.5f, 0));
            Wobble(flame, 7f, V(3, 0, 3), default, V(0.05f, 0.12f, 0.05f));
            Part("Drop", flame, Vector3.zero, V(6.5f, 13f, 6.5f), M.Bright(Element.Fire));
            Part("Drop", flame, V(0, 0.3f, -1.6f), V(3.8f, 8f, 3.8f), M.Flame);
            var light = Lamp(candle, V(0, 34, -6), Color.Lerp(Palette.Gold, Palette.Horizon, 0.4f), 130f, 260f);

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
            Place(M.BlossomTree, other, V(0, 0.09f, 0), 0.16f, 0f);
            return light;
        }
    }
}
