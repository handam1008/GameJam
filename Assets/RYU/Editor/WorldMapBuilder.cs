using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using static TinyWorld.TinyWorldAssets;
using static TinyWorld.TinyWorldBuilder;
using M = TinyWorld.PlaceholderModels;

namespace TinyWorld
{
    static class WorldMapBuilder
    {
        static GameDatabase database;
        static Transform field;

        public static void Build(Transform parent, GameDatabase data)
        {
            WorldLayout.Load();
            field = parent;
            database = data;
            Vector4 rect = new Vector4(WorldLayout.Origin.x, WorldLayout.Origin.y, WorldLayout.Size.x, WorldLayout.Size.y);

            Group("Terrain", field).gameObject.AddComponent<WorldTerrain>().material = Material("WorldGround", "Ground", m =>
            {
                m.SetTexture("_GroundMap", Map("WorldGround", true));
                m.SetVector("_MapRect", rect);
                m.SetColor("_ShadowTint", Color.Lerp(Palette.Shadow, Color.white, 0.12f));
                m.SetColor("_RockColor", Palette.Stone);
                m.SetColor("_LavaColor", Palette.Gold.Bright(1.1f));
                m.SetVector("_Shell", new Vector4(WorldLayout.Arena.x, WorldLayout.Arena.z, 60f));
                m.SetFloat("_WaterLevel", WorldLayout.WaterLevel);
            });
            Restart(field.Find("Terrain").GetComponent<WorldTerrain>());

            var sea = Decal(field, V(0, WorldLayout.WaterLevel, 0), 1600f, Material("Sea", "Sea", m =>
            {
                m.SetTexture("_DepthMap", Map("WorldDepth", false));
                m.SetVector("_MapRect", rect);
                m.SetColor("_ShallowColor", Color.Lerp(Palette.Wind, Palette.SkyMid, 0.55f));
                m.SetColor("_DeepColor", Color.Lerp(Palette.Water, Palette.SkyTop, 0.45f));
                m.SetColor("_SwampColor", Color.Lerp(Palette.GrassDark, Palette.Shadow, 0.35f));
                m.SetColor("_FoamColor", Palette.Cream);
            }));
            sea.name = "Sea";

            var flora = Group("Flora", field).gameObject.AddComponent<WorldFlora>();
            flora.material = Toon("Flora", Color.white);
            Restart(flora);

            var grass = Group("Grass", field).gameObject.AddComponent<GrassField>();
            grass.material = Toon("GrassBlade", Color.white, null, 0f, 0f, 1f, false);

            BuildBridges();
            BuildZones();
            BuildPlaces();
            BuildWeather();
        }

        static void Restart(Behaviour behaviour)
        {
            behaviour.enabled = false;
            behaviour.enabled = true;
        }

        static Texture2D Map(string name, bool color)
        {
            string path = $"{Root}/Materials/{name}.png";
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.sRGBTexture = color;
            importer.alphaIsTransparency = false;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.maxTextureSize = 4096;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.mipmapEnabled = true;
            importer.anisoLevel = 4;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        static Vector3 On(float x, float z, float lift = 0f) => WorldLayout.OnGround(new Vector2(x, z), lift);

        static void Solid(Transform t, Vector3 center, float radius, float height)
        {
            var body = t.gameObject.AddComponent<CapsuleCollider>();
            body.center = center;
            body.radius = radius;
            body.height = height;
        }

        static void BuildBridges()
        {
            var root = Group("Bridges", field);
            foreach (var b in WorldLayout.Bridges)
            {
                Vector3 along = b.to - b.from;
                float length = along.magnitude;
                var bridge = Group("Bridge", root, (b.from + b.to) / 2f + Vector3.up * 0.12f);
                bridge.localRotation = Quaternion.LookRotation(along);
                Box(bridge, V(0, -0.15f, 0), V(4.6f, 0.3f, length));
                int count = Mathf.RoundToInt(length / 0.75f);
                for (int i = 0; i < count; i++)
                    Part("Box", bridge, V(0, -0.1f, (i + 0.5f) * length / count - length / 2f), V(4.6f, 0.26f, 0.68f), i % 2 == 0 ? M.Wood : M.WoodDark);
                foreach (int s in new[] { -1, 1 })
                {
                    Part("Rod", bridge, V(2.3f * s, 0.95f, 0), V(0.14f, length, 0.14f), M.Wood, V(90, 0, 0));
                    for (int i = 0; i <= 3; i++) Part("Rod", bridge, V(2.3f * s, 0.4f, (i / 3f - 0.5f) * (length - 0.4f)), V(0.22f, 1.3f, 0.22f), M.WoodDark);
                }
            }
        }

        static SpeciesData Snail(string key) => database.species.First(s => s.name == "Snail_" + key);
        static PropData[] Props(params string[] names) => names.Select(n => database.props.First(p => p.displayName == n)).ToArray();
        static PropData[] PropsOf(Element element) => database.props.Where(p => p.element == element).ToArray();

        static WildZone Zone(string region, float x, float z, float radius, int count, PropData[] props, params string[] snails)
        {
            var root = Group("Zone " + region, field, On(x, z));
            var zone = root.gameObject.AddComponent<WildZone>();
            zone.radius = radius;
            zone.propRadius = radius * 1.4f;
            zone.creatureCount = count;
            zone.species = snails.Select(Snail).ToArray();
            zone.props = props;
            return zone;
        }

        static void Guardian(WildZone zone, Element element, float x, float z)
        {
            zone.guardian = database.SpeciesOf(element);
            zone.guardianPoint = Group("GuardianPoint", zone.transform);
            zone.guardianPoint.position = On(x, z, 0.1f);
            Decal(zone.transform, zone.guardianPoint.localPosition + V(0, 0.05f, 0), 9f, Glow("GuardianCircle_" + element, 3, 1.1f, ElementChart.Color(element), 0.7f));
        }

        static void BuildZones()
        {
            Zone("plain", -16, -36, 15, 4, Props("덤불", "데이지", "튤립"), "Apple", "Swing");
            Guardian(Zone("lake", 146, 68, 16, 4, PropsOf(Element.Water), "Cone"), Element.Water, 176, 71);
            Guardian(Zone("fire", -99, 99, 17, 4, PropsOf(Element.Fire), "Volcano"), Element.Fire, -146, 148);
            Zone("desert", -172, 20, 17, 4, Props("바위", "수정"), "Desert");
            Guardian(Zone("wind", -132, -92, 22, 6, PropsOf(Element.Wind), "Violet", "SeaButterfly"), Element.Wind, -161.6f, -114);
            Zone("swamp", -4, -98, 15, 4, Props("고사리", "버섯", "통나무"), "Giant", "Apple");
            Guardian(Zone("earth", 124, -76, 20, 4, PropsOf(Element.Earth), "Swing", "Giant"), Element.Earth, 154, -92.8f);
            Zone("coral", 204, 16, 14, 4, Props("산호", "조개"), "Cone", "SeaButterfly");
            Zone("pen", 36, -128, 13, 2, Props("소나무", "버섯"), "Swing");
            foreach (var region in WorldLayout.Regions)
                if (region.key != "plain" && region.key != "mount") AddLabel(field, WorldLayout.OnGround(region.position, 14f), region.name, 0.42f);
        }

        static void BuildPlaces()
        {
            var root = Group("Places", field);
            foreach (var place in WorldLayout.Places)
            {
                var t = Group(place.name, root, WorldLayout.OnGround(place.position));
                string region = WorldLayout.RegionAt(place.position.x, place.position.y).key;
                switch (place.kind)
                {
                    case "spring": Spring(t); break;
                    case "mill": Mill(t); break;
                    case "stump": Stump(t); break;
                    case "bottle": Bottle(t); break;
                    case "house": Greenhouse(t); break;
                    case "shell": Shell(t); break;
                    case "volcano": Volcano(t); break;
                    case "tower": Tower(t); break;
                    case "cave": Cave(t, region); break;
                    case "ruin": Ruin(t, region); break;
                    case "nest": Nest(t); break;
                    case "statue": Statue(t, region); break;
                    case "prop": Grove(t, region); break;
                    case "alpha": Lone(t, place.name); break;
                    default: Object.DestroyImmediate(t.gameObject); break;
                }
            }
        }

        static void Grove(Transform t, string region)
        {
            var element = WorldLayout.ElementOf(region);
            var zone = t.gameObject.AddComponent<WildZone>();
            zone.species = new SpeciesData[0];
            zone.creatureCount = 0;
            zone.propRadius = 7f;
            zone.props = element == Element.Fire ? Props("바위", "수정") : element == Element.Water ? Props("산호", "조개") : element == Element.Wind ? Props("데이지", "튤립") : Props("참나무", "버섯");
        }

        static void Lone(Transform t, string name)
        {
            var species = database.species.First(s => name.EndsWith(s.displayName) || s.displayName.EndsWith("왕달팽이") && name.EndsWith("왕달팽이") || name == "문지기 달팽이" && s.name == "Snail_Apple");
            var zone = t.gameObject.AddComponent<WildZone>();
            zone.species = new[] { species };
            zone.props = new PropData[0];
            zone.creatureCount = 1;
            zone.radius = 5f;
            Decal(t, V(0, 0.12f, 0), 5f, Glow("GuardianCircle_" + species.element, 3, 1.1f, ElementChart.Color(species.element), 0.7f));
        }

        static void Spring(Transform t)
        {
            var spring = Place(M.Prop(Element.Water), t, V(0, -0.2f, 0), 3.4f);
            Solid(spring, V(0, 0.8f, 0), 1.2f, 3f);
            for (int i = 0; i < 5; i++) Place(M.CrystalCluster(Element.Water), t, Quaternion.Euler(0, i * 72, 0) * V(0, -0.1f, 5.6f), Next(1.2f, 2.4f));
            Ambient(t, V(0, 5f, 0), V(4, 4, 4), Color.Lerp(Palette.Water, Palette.Cream, 0.5f), 24f, 0.4f, V(0.1f, 1.1f, 0.1f), Glow("Bubble", 1, 1.3f), 5f);
            Lamp(t, V(0, 5f, 0), Palette.Water, 20f, 6f);
        }

        static void Mill(Transform t)
        {
            var toBase = V(-t.position.x, 0, -t.position.z);
            float yaw = Quaternion.LookRotation(toBase).eulerAngles.y;
            var mill = Place(M.Prop(Element.Wind), t, Vector3.zero, 7.5f, yaw);
            Solid(mill, V(0, 1f, 0), 0.25f, 3f);
            foreach (int s in new[] { -1, 1 }) Place(M.Prop(Element.Wind), t, V(13f * s, 0, -4f * s), 2.8f, yaw + 25f * s).position = On(t.position.x + 13f * s, t.position.z - 4f * s);
        }

        static void Stump(Transform t)
        {
            var bark = Toon("StumpBark", Palette.Wood, Palette.Path, 0.85f, 0f, 0f, true, new Vector2(0.44f, 0.46f));
            const int sides = 14;
            for (int i = 0; i < sides; i++)
            {
                float a = i * 360f / sides;
                if (i == 0) continue;
                float h = 7f + 2.2f * Mathf.PerlinNoise(i * 0.7f, 3f);
                Part("Rod", t, Quaternion.Euler(0, a, 0) * V(0, h / 2f - 0.8f, 6.2f), V(3.2f, h, 2.2f), bark, V(0, a, 0));
                Box(t, Quaternion.Euler(0, a, 0) * V(0, 3f, 6.2f), V(3f, 8f, 2f), a);
                if (i % 2 == 0) Part("Drop", t, Quaternion.Euler(0, a, 0) * V(0, 1.1f, 6.4f), V(1.9f, 6f, 1.9f), bark, V(102, a, 0));
            }
            for (int i = 0; i < 6; i++) Place(M.Mushroom, t, Quaternion.Euler(0, i * 60 + 30, 0) * V(0, 0, i % 2 == 0 ? 4.2f : 9f), Next(1.2f, 2.6f));
            Lamp(t, V(0, 4f, 0), Palette.Gold, 16f, 7f);
            Ambient(t, V(0, 3f, 0), V(10, 6, 10), Palette.Gold, 12f, 0.22f, V(0, 0.4f, 0), Glow("GlowDot", 0), 6f);
        }

        static void Bottle(Transform t)
        {
            var glass = Toon("BottleGlass", Color.Lerp(Palette.Wind, Palette.Water, 0.35f), Palette.Cream, 0.5f, 0.1f);
            var bottle = Group("Bottle", t, V(0, 1.7f, 0), V(0, 50, 0));
            Part("Rod", bottle, Vector3.zero, V(5f, 9f, 5f), glass, V(90, 0, 0));
            Part("Ball", bottle, V(0, 0, 4.5f), V(5f, 5f, 3.4f), glass);
            Part("Rod", bottle, V(0, 0, 7f), V(1.7f, 3f, 1.7f), glass, V(90, 0, 0));
            Part("Rod", bottle, V(0, 0, 8.7f), V(1.4f, 1.3f, 1.4f), M.Wood, V(90, 0, 0));
            Part("Box", bottle, V(0, 0.6f, -0.4f), V(4.4f, 4f, 4f), M.White);
            Box(bottle, V(0, 0, 1.5f), V(4.6f, 5f, 13f));
        }

        static void Greenhouse(Transform t)
        {
            foreach (int x in new[] { -1, 1 })
                for (int i = 0; i < 4; i++)
                {
                    Part("Rod", t, V(4f * x, 2f, i * 3f - 4.5f), V(0.35f, 4.4f, 0.35f), M.WoodDark);
                    Part("Rod", t, V(2f * x, 5f, i * 3f - 4.5f), V(0.3f, 4.6f, 0.3f), M.WoodDark, V(0, 0, 63 * x));
                    if (i < 3 && (i + x) % 3 != 0) Part("Box", t, V(4f * x, 2f, i * 3f - 3f), V(0.12f, 3.6f, 2.7f), M.Glass);
                }
            Part("Rod", t, V(0, 6f, 0), V(0.35f, 9.6f, 0.35f), M.WoodDark, V(90, 0, 0));
            foreach (int x in new[] { -1, 1 }) Box(t, V(4f * x, 2f, 0), V(0.5f, 4f, 9.4f));
            for (int i = 0; i < 7; i++) Place(i % 2 == 0 ? M.Mushroom : M.CrystalCluster(Element.Earth), t, V(Next(-3, 3), 0, Next(-4, 4)), Next(0.8f, 1.8f));
        }

        static void Shell(Transform t)
        {
            var shell = Part("ShellLong", t, V(0, -2.4f, 0), V(11f, 15f, 11f), Toon("BuriedShell", Palette.Cream, Palette.Horizon, 0.5f), V(24, 40, 12));
            shell.gameObject.AddComponent<MeshCollider>();
        }

        static void Volcano(Transform t)
        {
            Lamp(t, V(0, 5f, 0), Palette.Fire, 40f, 16f);
            Ambient(t, V(0, 3f, 0), V(9, 2, 9), Palette.Fire, 22f, 0.35f, V(0.2f, 2.6f, 0.1f), Glow("GlowDot", 0), 6f);
            Ambient(t, V(0, 8f, 0), V(5, 2, 5), Palette.StoneDark.Alpha(0.55f), 5f, 9f, V(0.9f, 3.2f, 0.4f), Glow("Smoke", 0, 1f, Color.white, 0.5f), 9f);
        }

        static void Tower(Transform t)
        {
            foreach (int x in new[] { -1, 1 })
                foreach (int z in new[] { -1, 1 }) Part("Rod", t, V(1.3f * x, 4f, 1.3f * z), V(0.4f, 9f, 0.4f), M.WoodDark, V(-4 * z, 0, 4 * x));
            for (int i = 0; i < 3; i++) Part("Box", t, V(0, 1.6f + i * 2.4f, 0), V(3.2f - i * 0.3f, 0.25f, 3.2f - i * 0.3f), M.Wood);
            Part("Box", t, V(0, 8.4f, 0), V(4.2f, 0.4f, 4.2f), M.Wood);
            Part("Cone", t, V(0, 10.6f, 0), V(5f, 2.6f, 5f), Toon("TowerRoof", Palette.Danger, Palette.Gold, 0.4f));
            foreach (int x in new[] { -1, 1 }) Part("Rod", t, V(1.6f * x, 9.6f, 1.6f * x), V(0.25f, 2.4f, 0.25f), M.WoodDark);
            Part("Ball", t, V(0, 9.3f, 0), 1f, M.Flame);
            Box(t, V(0, 4f, 0), V(3.2f, 9f, 3.2f));
        }

        static Material RockOf(string region) => region == "fire" ? M.DarkStone : region == "desert" ? Toon("SandRock", Palette.Earth, Palette.Path, 0.8f) : M.MossStone;

        static void Cave(Transform t, string region)
        {
            t.localRotation = Quaternion.LookRotation(V(-t.position.x, 0, -t.position.z));
            var rock = RockOf(region);
            Part("Boulder", t, V(0, 1.4f, -1.2f), V(7f, 6f, 5f), rock);
            Part("Boulder", t, V(-3f, 0.8f, 0.4f), V(3.4f, 4f, 3.4f), rock, V(0, 70, 0));
            Part("Boulder", t, V(3f, 0.8f, 0.4f), V(3.4f, 4.4f, 3.4f), rock, V(0, 200, 0));
            Part("Ball", t, V(0, 1.1f, 0.9f), V(2.8f, 3.4f, 1.4f), M.Black);
            Solid(t, V(0, 1.5f, -0.8f), 3.4f, 7f);
        }

        static void Ruin(Transform t, string region)
        {
            var stone = region == "fire" ? M.DarkStone : M.MossStone;
            for (int i = 0; i < 6; i++)
            {
                var at = Quaternion.Euler(0, i * 60 + 15, 0) * V(0, 0, 4.4f);
                float h = i % 3 == 0 ? 1.6f : Next(3.2f, 5.2f);
                Part("Box", t, at + V(0, 0.2f, 0), V(1.7f, 0.5f, 1.7f), stone, V(0, i * 60, 0));
                Part("Rod", t, at + V(0, h / 2f, 0), V(1f, h, 1f), M.Stone, V(Next(-6, 6), 0, Next(-6, 6)));
                Box(t, at + V(0, 1.5f, 0), V(1.2f, 3f, 1.2f));
            }
            Part("Rod", t, V(0.6f, 0.4f, -0.4f), V(1f, 3.8f, 1f), M.Stone, V(90, 35, 0));
        }

        static void Nest(Transform t)
        {
            Part("Torus", t, V(0, 0.35f, 0), V(4.4f, 3f, 4.4f), M.Wood);
            Part("Torus", t, V(0, 0.75f, 0), V(5f, 2.4f, 5f), M.WoodDark, V(0, 40, 0));
            for (int i = 0; i < 3; i++) Part("Ball", t, Quaternion.Euler(0, i * 120, 0) * V(0, 0.8f, 0.8f), V(1f, 1.35f, 1f), i == 0 ? M.Blush : M.White, V(12, i * 120, 0));
        }

        static void Statue(Transform t, string region)
        {
            t.localRotation = Quaternion.LookRotation(V(-t.position.x, 0, -t.position.z));
            Part("Rod", t, V(0, 0.4f, 0), V(3f, 1f, 3f), M.Stone);
            Part("SnailBody", t, V(0, 0.9f, 0), 1.5f, M.MossStone);
            Part("Ball", t, V(0, 2.1f, -0.35f), V(1.7f, 1.9f, 1.7f), M.Of(WorldLayout.ElementOf(region)));
            Solid(t, V(0, 1.2f, 0), 1.5f, 4f);
            Lamp(t, V(0, 3.4f, 0), ElementChart.Color(WorldLayout.ElementOf(region)), 8f, 4f);
        }

        static void BuildWeather()
        {
            var dot = Glow("GlowDot", 0);
            Ambient(field, V(0, 4, 0), V(110, 7, 100), Palette.Sun.Alpha(0.7f), 26f, 0.16f, V(0.5f, 0.12f, 0.25f), dot, 8f);
            Ambient(field, On(-135, 105, 3f), V(110, 4, 90), Palette.Fire, 34f, 0.24f, V(0.3f, 1.2f, 0.1f), dot, 6f);
            Ambient(field, On(-125, -80, 4f), V(120, 7, 90), Color.Lerp(Palette.Wind, Palette.Cream, 0.4f), 40f, 0.22f, V(3.2f, 0.2f, 1.2f), dot, 6f);
            Ambient(field, On(120, -60, 3f), V(100, 5, 80), Palette.Gold, 26f, 0.22f, V(0.2f, 0.1f, 0.1f), dot, 7f);
            Ambient(field, On(0, -92, 2f), V(80, 2, 50), Color.Lerp(Palette.Magic, Palette.Wind, 0.5f), 22f, 0.26f, V(0.2f, 0.25f, 0.1f), dot, 7f);
        }

        static Vector3 OnSummit(float turn, float radius, float lift = 0f)
        {
            float a = turn * Mathf.PI * 2f;
            return WorldLayout.Arena + V(-Mathf.Sin(a) * radius, lift, -Mathf.Cos(a) * radius);
        }

        public static void BuildArena(GameManager manager)
        {
            var arena = Group("Arena");
            var center = WorldLayout.Arena;
            var brick = Toon("ArenaWall", Color.Lerp(Palette.Stone, Palette.StoneDark, 0.6f), Palette.Leaf, 0.95f, 0f, 0f, true, new Vector2(0.4f, 0.43f));
            const int blocks = 34;
            const float opening = 0.92f;
            for (int i = 0; i < blocks; i++)
            {
                float turn = (i + 0.5f) / blocks * opening, h = Next(3.4f, 6f);
                var at = OnSummit(turn, 29.6f);
                Part("Box", arena, at + V(0, h / 2f - 0.6f, 0), V(5.6f, h, 2f), brick, V(0, turn * 360f + Next(-4, 4), Next(-2, 2)));
                Box(arena, at + V(0, 3f, 0), V(5.6f, 10f, 1.6f), turn * 360f);
            }
            for (int i = 0; i < 8; i++)
            {
                float turn = (i + 0.5f) / 8f * opening, yaw = turn * 360f;
                var p = OnSummit(turn, 27f);
                Part("Box", arena, p + V(0, 0.4f, 0), V(3, 0.9f, 3), M.DarkStone, V(0, yaw, 0));
                Part("Rod", arena, p + V(0, 3.6f, 0), V(1.7f, i % 3 == 0 ? 4f : 6.4f, 1.7f), M.Stone);
                if (i % 3 == 0) continue;
                Part("Box", arena, p + V(0, 7f, 0), V(2.6f, 0.7f, 2.6f), M.MossStone, V(0, yaw, 0));
                var flame = Part("Drop", arena, p + V(0, 7.3f, 0), V(1.2f, 1.9f, 1.2f), M.Bright(Element.None));
                Wobble(flame, 8f, default, default, V(0.08f, 0.16f, 0.08f), default, i);
                Lamp(arena, p + V(0, 7.6f, 0), Palette.Magic, 14f, 9f);
            }
            Decal(arena, center + V(0, 0.06f, 0), 46f, Glow("ArenaCircle", 3, 0.9f, Palette.Magic, 0.38f));
            Ambient(arena, center + V(0, 2, 0), V(50, 3, 50), Palette.Magic, 24f, 0.24f, V(0, 0.6f, 0), Glow("GlowDot", 0), 6f);
            for (int i = 1; i < 12; i++)
            {
                float turn = i / 13f;
                var p = OnSummit(turn, 34.5f);
                p.y = WorldLayout.Height(p.x, p.z);
                Place(M.Lantern, arena, p, 1.2f, turn * 360f);
                Lamp(arena, p + V(0, 2.4f, 0), Palette.Gold, 9f, 5f);
            }

            var gate = Group("Gate", arena, WorldLayout.Gate + V(0, 4, 0));
            gate.gameObject.AddComponent<BoxCollider>().size = V(12.5f, 10, 2);
            foreach (int s in new[] { -1, 1 })
            {
                Part("Box", gate, V(3f * s, 0.6f, 0), V(6f, 10f, 1.5f), M.WoodDark);
                for (int i = 0; i < 3; i++) Part("Box", gate, V(3f * s, -2.6f + i * 3.2f, -0.75f), V(5.6f, 0.45f, 0.35f), M.Gold);
                var post = Part("Boulder", arena, WorldLayout.Gate + V(8f * s, 5.4f, 0), V(5f, 15f, 5f), brick);
                Solid(post, Vector3.zero, 0.42f, 1.4f);
            }
            var seal = Decal(gate, V(0, 0.8f, -1.15f), 7.5f, Glow("GateSeal", 3, 2f, Palette.Magic));
            seal.localRotation = Quaternion.identity;
            manager.gate = gate;
            var label = Group("GateLabel", arena, WorldLayout.Gate + V(0, 13.5f, -3f)).gameObject.AddComponent<WorldLabel>();
            label.size = 0.28f;
            manager.gateLabel = label;

            var root = Group("Boss", arena, center + V(0, 0.05f, 5f), V(0, 180, 0));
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
            boss.arenaCenter = Group("ArenaCenter", arena, center);
            manager.boss = boss;
        }
    }
}
