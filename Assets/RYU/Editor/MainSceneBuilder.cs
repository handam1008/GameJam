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
            ["coral"] = (new[] { "Water", "Wind", "Turban", "Beach", "Surf", "SeaButterfly", "PingPing" }, new[] { "산호", "조개" }),
            ["fire"] = (new[] { "Fire", "Ground", "Volcano", "Obsidian" }, new[] { "바위", "수정" }),
            ["desert"] = (new[] { "Fire", "Ground", "Fossil", "Jam", "Sun" }, new[] { "선인장", "바위", "바위 아치" }),
            ["wind"] = (new[] { "Wind", "SeaButterfly", "Flower", "Cheating", "Turbo", "StrongWind" }, new[] { "데이지", "튤립", "덤불" }),
            ["swamp"] = (new[] { "Ground", "Water", "Mushroom", "Slug", "Lians" }, new[] { "고사리", "버섯", "통나무" }),
            ["earth"] = (new[] { "Ground", "Wind", "Flower", "Mushroom", "GreatTree", "Slug", "Leaf" }, new[] { "참나무", "버섯", "통나무" }),
            ["pen"] = (new[] { "Ground", "Wind", "Fossil", "Mushroom", "Cheating", "Killer" }, new[] { "소나무", "버섯", "고사리" }),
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
            Zone("plain", -153, -51, 6, 2, 4);
            Zone("plain", 155, -125, 6, 2, 4);
            Zone("plain", 211, 1, 6, 2, 5);
            Zone("plain", -21, 153, 6, 2, 5);
            Zone("plain", -55, -141, 6, 2, 5);

            Zone("lake", 93, 207, 6, 3, 6);
            Zone("lake", 411, 487, 6, 4, 7);
            Zone("lake", 517, 577, 6, 5, 8);
            foreach (var at in new[] { V(335, 0, 875), V(401, 0, 855), V(453, 0, 721), V(310, 0, 740), V(204, 0, 705) })
                Zone("sea", at.x, at.z, 6, 6, 10).undersea = true;

            Guardian(Zone("coral", 191, 476, 4, 6, 8, 12f), "Apple", Element.Water, 191, 476);
            Zone("coral", 131, 277, 6, 5, 8);
            Zone("coral", 305, 305, 7, 5, 8);
            Zone("coral", 411, 435, 7, 7, 10);
            Zone("coral", 529, 347, 7, 7, 10);

            Guardian(Zone("fire", -457, 397, 6, 8, 11), "Volcano", Element.Fire, -427, 490);
            Zone("fire", -407, 201, 6, 8, 11);
            Zone("fire", -525, 211, 5, 8, 11);
            Zone("fire", -665, 161, 6, 9, 12);
            Zone("fire", -321, 509, 6, 10, 13);
            Zone("fire", -513, 457, 5, 10, 13);

            Guardian(Zone("wind", -271, 35, 7, 5, 8), "WindBoss", Element.Wind, -303, 41);
            Zone("wind", -387, 25, 6, 5, 8);
            Zone("wind", -285, 135, 6, 5, 8);
            Zone("wind", -345, 215, 6, 5, 8);
            Zone("wind", -451, 133, 6, 6, 9);

            Guardian(Zone("earth", 411, -195, 7, 6, 9), "Fossil", Element.Earth, 468, -226);
            Zone("earth", 215, 109, 6, 5, 8);
            Zone("earth", 293, -133, 6, 5, 8);
            Zone("earth", 333, 43, 6, 5, 8);
            Zone("earth", 303, 207, 6, 5, 8);
            Zone("earth", 437, 133, 6, 6, 9);
            Zone("earth", 545, 25, 6, 6, 9);
            Zone("earth", 533, -125, 6, 6, 9);

            Zone("swamp", 59, -241, 6, 5, 8);
            Zone("swamp", 71, -389, 6, 5, 8);
            Zone("swamp", -151, -199, 6, 5, 8);
            Zone("swamp", -167, -369, 6, 5, 8);
            Zone("swamp", -291, -327, 6, 5, 8);

            Zone("desert", -1, 303, 6, 6, 9);
            Zone("desert", -127, 337, 6, 6, 9);
            Zone("desert", -217, 239, 6, 6, 9);
            Zone("desert", 77, 479, 6, 7, 10);
            Zone("desert", 77, 611, 6, 7, 10);
            Zone("desert", -49, 519, 6, 8, 11);

            Zone("pen", 125, -407, 6, 8, 11);
            Zone("pen", 325, -271, 6, 8, 11);
            Zone("pen", 373, -397, 6, 9, 12);
            Zone("pen", 531, -389, 6, 9, 12);

            Zone("mount", -309, -145, 6, 9, 12);
            Zone("mount", -415, -67, 6, 9, 12);
            Zone("mount", -409, -231, 6, 10, 13);
            Zone("mount", -391, -365, 6, 10, 13);
            Zone("mount", -537, 11, 6, 10, 13);
            Zone("mount", -587, -137, 6, 10, 13);
            Zone("mount", -587, -357, 6, 10, 13);
            Zone("mount", -713, -389, 6, 11, 14);
        }

        static void BuildAlphas()
        {
            Alpha("늪의 버섯달팽이", "Mushroom", -259, -95, 9);
            Alpha("잠든 화석 달팽이", "Fossil", 53, 545, 11);
            Alpha("이끼 거목달팽이", "GreatTree", 161, -345, 12);
            Alpha("용암 화산달팽이", "Volcano", -636, 510, 13);
            Alpha("소라산 빙하달팽이", "Glacier", -370, -311, 14);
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

        static void Guardian(WildZone zone, string snail, Element element, float x, float z)
        {
            zone.guardian = Snail(snail);
            zone.guardianPoint = Group("GuardianPoint", zone.transform);
            zone.guardianPoint.position = WorldLayout.OnGround(new Vector2(x, z), 0.1f);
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
