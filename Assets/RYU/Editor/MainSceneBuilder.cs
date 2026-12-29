using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using static TinyWorld.TinyWorldAssets;

namespace TinyWorld
{
    static class MainSceneBuilder
    {
        const string SourcePath = "Assets/CHO/Scene/BigMapTinyWorld.unity";
        const string ScenePath = Root + "/Scenes/Main.unity";
        const string ConfigPath = "Assets/CJY/SnailPlus/SnailPlusConfig.asset";
        const string InputPath = Root + "/Data/InputReader.asset";
        const float DiveSeconds = 30f;

        static readonly Dictionary<string, (string[] snails, string[] props)> Lands = new Dictionary<string, (string[], string[])>
        {
            ["plain"] = (new[] { "Ground", "Wind", "Apple", "Flower", "Grass", "Leaf" }, new[] { "덤불", "데이지", "튤립", "참나무" }),
            ["lake"] = (new[] { "Water", "Ground", "Apple", "Turban", "PingPing" }, new[] { "버드나무", "부들", "연잎", "조개" }),
            ["sea"] = (new[] { "Water", "Apple", "DeepSea" }, new string[0]),
            ["coral"] = (new[] { "Water", "Wind", "Turban", "Beach", "SeaButterfly", "PingPing" }, new[] { "산호", "조개" }),
            ["fire"] = (new[] { "Fire", "Ground", "Volcano", "Obsidian" }, new[] { "바위", "수정" }),
            ["desert"] = (new[] { "Fire", "Ground", "Fossil", "Jam", "Sun" }, new[] { "선인장", "바위", "바위 아치" }),
            ["wind"] = (new[] { "Wind", "SeaButterfly", "Flower", "Cheating", "Turbo", "StrongWind" }, new[] { "데이지", "튤립", "덤불" }),
            ["swamp"] = (new[] { "Ground", "Water", "Mushroom", "Slug", "Lians" }, new[] { "고사리", "버섯", "통나무" }),
            ["earth"] = (new[] { "Ground", "Wind", "Flower", "Mushroom", "GreatTree", "Slug", "Leaf" }, new[] { "참나무", "버섯", "통나무" }),
            ["pen"] = (new[] { "Ground", "Wind", "Fossil", "Mushroom", "Cheating" }, new[] { "소나무", "버섯", "고사리" }),
            ["mount"] = (new[] { "Ice", "Wind", "Snow", "Iceberg", "Glacier", "Moon" }, new[] { "소나무", "수정", "바위" })
        };

        static GameDatabase database;
        static Transform wilds;

        [MenuItem("TinyWorld/메인 씬 다시 만들기")]
        static void BuildMenu()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) Build();
        }

        static void Build()
        {
            File.Copy(SourcePath, ScenePath, true);
            AssetDatabase.ImportAsset(ScenePath);
            var scene = EditorSceneManager.OpenScene(ScenePath);
            var manager = Object.FindAnyObjectByType<GameManager>();
            database = manager.database;

            var player = new SerializedObject(manager.player);
            player.FindProperty("input").objectReferenceValue = AssetDatabase.LoadAssetAtPath<InputReader>(InputPath);
            player.ApplyModifiedPropertiesWithoutUndo();

            manager.GetComponent<Hazards>().airSeconds = DiveSeconds;
            new GameObject("SnailPlus").AddComponent<SnailPlus.Plus>().config = AssetDatabase.LoadAssetAtPath<SnailPlus.SnailPlusConfig>(ConfigPath);

            wilds = new GameObject("Wilds").transform;
            BuildZones();
            BuildAlphas();
            EditorSceneManager.SaveScene(scene);
            EditorBuildSettings.scenes = EditorBuildSettings.scenes.Where(s => s.path != ScenePath).Prepend(new EditorBuildSettingsScene(ScenePath, true)).ToArray();
        }

        static void BuildZones()
        {
            Zone("plain", 47, -51, 5, 1, 3);
            Zone("plain", 91, 73, 5, 1, 3);
            Zone("plain", -153, -51, 6, 3, 5);
            Zone("plain", 155, -125, 6, 3, 5);
            Zone("plain", 211, 1, 6, 5, 8);
            Zone("plain", -21, 153, 6, 5, 8);
            Zone("plain", -55, -141, 6, 7, 10);

            Zone("lake", 93, 207, 6, 31, 33);
            Zone("lake", 411, 487, 6, 32, 35);
            Zone("lake", 517, 577, 6, 33, 36);
            Zone("sea", 204, 705, 6, 33, 36).undersea = true;
            Zone("sea", 310, 740, 6, 34, 37).undersea = true;
            Zone("sea", 453, 721, 6, 35, 38).undersea = true;
            Zone("sea", 335, 875, 6, 37, 40).undersea = true;
            Zone("sea", 401, 855, 6, 37, 40).undersea = true;

            var coral = Zone("coral", 191, 476, 4, 25, 28, 12f);
            Guardian(coral, "Apple", Element.Water, 473, 846, 0.8f);
            coral.guardian = null;
            Zone("coral", 131, 277, 6, 21, 24);
            Zone("coral", 305, 305, 7, 22, 25);
            Zone("coral", 411, 435, 7, 26, 29);
            Zone("coral", 529, 347, 7, 27, 30);

            Guardian(Zone("fire", -457, 397, 6, 75, 78), "Volcano", Element.Fire, -427, 490);
            Zone("fire", -407, 201, 6, 71, 74);
            Zone("fire", -525, 211, 5, 71, 74);
            Zone("fire", -665, 161, 6, 73, 76);
            Zone("fire", -321, 509, 6, 76, 79);
            Zone("fire", -513, 457, 5, 77, 80);

            Guardian(Zone("wind", -271, 35, 7, 61, 64), "WindBoss", Element.Wind, -520, 115);
            Zone("wind", -387, 25, 6, 62, 65);
            Zone("wind", -285, 135, 6, 63, 66);
            Zone("wind", -345, 215, 6, 65, 68);
            Zone("wind", -451, 133, 6, 67, 70);

            Guardian(Zone("earth", 411, -195, 7, 17, 20), "Fossil", Element.Earth, 468, -226);
            Zone("earth", 215, 109, 6, 11, 14);
            Zone("earth", 293, -133, 6, 11, 14);
            Zone("earth", 333, 43, 6, 12, 15);
            Zone("earth", 303, 207, 6, 14, 17);
            Zone("earth", 437, 133, 6, 15, 18);
            Zone("earth", 545, 25, 6, 16, 19);
            Zone("earth", 533, -125, 6, 17, 20);

            Zone("swamp", 59, -241, 6, 52, 55);
            Zone("swamp", 71, -389, 6, 56, 59);
            Zone("swamp", -151, -199, 6, 51, 54);
            Zone("swamp", -167, -369, 6, 54, 57);
            Zone("swamp", -291, -327, 6, 57, 60);

            Zone("desert", -1, 303, 6, 41, 44);
            Zone("desert", -127, 337, 6, 42, 45);
            Zone("desert", -217, 239, 6, 42, 45);
            Zone("desert", 77, 479, 6, 44, 47);
            Zone("desert", 77, 611, 6, 46, 49);
            Zone("desert", -49, 519, 6, 47, 50);

            Zone("pen", 125, -407, 6, 82, 85);
            Zone("pen", 325, -271, 6, 81, 84);
            Zone("pen", 373, -397, 6, 84, 87);
            Zone("pen", 531, -389, 6, 87, 90);

            Zone("mount", -309, -145, 6, 91, 93);
            Zone("mount", -415, -67, 6, 91, 93);
            Zone("mount", -409, -231, 6, 92, 94);
            Zone("mount", -391, -365, 6, 94, 96);
            Zone("mount", -537, 11, 6, 93, 95);
            Zone("mount", -587, -137, 6, 95, 97);
            Zone("mount", -587, -357, 6, 96, 98);
            Zone("mount", -713, -389, 6, 97, 99);
        }

        static void BuildAlphas()
        {
            Alpha("늪의 버섯달팽이", "Mushroom", -259, -95, 62);
            Alpha("잠든 화석 달팽이", "Fossil", 53, 545, 52);
            Alpha("산호섬 서핑팽이", "Surf", 191, 476, 32);
            Alpha("이끼 거목달팽이", "GreatTree", 161, -345, 92);
            Alpha("용암 화산달팽이", "Volcano", -636, 510, 82);
            Alpha("소라산 빙하달팽이", "Glacier", -370, -311, 99);
        }

        static WildZone Zone(string land, float x, float z, int count, int minLevel, int maxLevel, float radius = 24f)
        {
            var zone = Group("Zone " + land, wilds, WorldLayout.OnGround(new Vector2(x, z))).gameObject.AddComponent<WildZone>();
            zone.radius = radius;
            zone.propRadius = radius * 1.4f;
            zone.creatureCount = count;
            zone.minLevel = minLevel;
            zone.maxLevel = maxLevel;
            zone.species = Lands[land].snails.Select(Snail).ToArray();
            zone.props = Lands[land].props.Select(name => database.props.First(p => p.displayName == name)).ToArray();
            return zone;
        }

        static void Guardian(WildZone zone, string snail, Element element, float x, float z, float lift = 0.1f)
        {
            zone.guardian = Snail(snail);
            zone.guardianPoint = Group("GuardianPoint", zone.transform);
            zone.guardianPoint.position = WorldLayout.OnGround(new Vector2(x, z), lift);
            zone.props = zone.props.Append(database.props.First(p => p.element == element && p.bonus > 0f)).ToArray();
            Circle(zone.transform, zone.guardianPoint.localPosition, 9f, element);
        }

        static void Alpha(string name, string snail, float x, float z, int level)
        {
            var zone = Group(name, wilds, WorldLayout.OnGround(new Vector2(x, z))).gameObject.AddComponent<WildZone>();
            zone.species = new[] { Snail(snail) };
            zone.props = new PropData[0];
            zone.creatureCount = 1;
            zone.radius = 5f;
            zone.alphaName = name;
            zone.minLevel = zone.maxLevel = level;
            Circle(zone.transform, Vector3.zero, 5f, zone.species[0].element);
        }

        static void Circle(Transform parent, Vector3 at, float size, Element element) =>
            Decal(parent, at + V(0, 0.1f, 0), size, Glow("GuardianCircle_" + element, 3, 1.1f, ElementChart.Color(element), 0.7f));

        static SpeciesData Snail(string key) => database.SpeciesNamed("Snail_" + key);
    }
}
