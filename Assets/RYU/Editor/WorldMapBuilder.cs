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

        const float PlanScale = 1.1f;
        const float ZoneScale = 1.5f;

        static Material Wood => Textured("Wood", M.Wood, 6f, 0.4f);
        static Material WoodDark => Textured("WoodDark", M.WoodDark, 6f, 0.4f);
        static Material Stone => Textured("Stone", M.Stone, 7f, 0.3f, 0.6f);
        static Material MossStone => Textured("MossStone", M.MossStone, 7f, 0.3f, 0.6f);
        static Material OldShell => Textured("BuriedShell", Toon("BuriedShell", Palette.Cream, Palette.Horizon, 0.5f), 2f, 0.3f, 0.35f);
        static Material DarkStone => Textured("DarkStone", M.DarkStone, 5f, 0.25f, 0.6f);

        static Material Textured(string name, Material like, float layer, float scale, float age = 0f) => Material("Map" + name, "Toon", m =>
        {
            m.CopyPropertiesFromMaterial(like);
            Color paint = m.GetColor("_BaseColor"), moss = m.GetColor("_TopColor");
            m.SetColor("_BaseColor", Color.Lerp(paint, new Color(1f, 0.97f, 0.9f) * paint.grayscale, age));
            m.SetColor("_TopColor", Color.Lerp(moss, new Color(0.38f, 0.52f, 0.22f, moss.a), age));
            m.EnableKeyword("_TRIPLANAR");
            m.SetTexture("_DetailMap", Picture("GroundColor"));
            m.SetTexture("_DetailNormal", Picture("GroundNormal"));
            m.SetFloat("_DetailLayer", layer);
            m.SetFloat("_DetailScale", scale);
        });

        static Texture Picture(string name) => AssetDatabase.LoadAssetAtPath<Texture>($"{Root}/Nature/Textures/{name}.png");

        public static void Build(Transform parent, GameDatabase data)
        {
            WorldLayout.Load();
            field = parent;
            database = data;
            Vector4 rect = new Vector4(WorldLayout.Origin.x, WorldLayout.Origin.y, WorldLayout.Size.x, WorldLayout.Size.y);

            Group("Terrain", field).gameObject.AddComponent<WorldTerrain>().material = Material("WorldGround", "Ground", m =>
            {
                m.SetTexture("_GroundMap", Map("WorldGround", true));
                m.SetTexture("_SplatMap", Map("WorldSplat", false));
                m.SetTexture("_BiomeMap", Map("WorldBiome", false));
                m.SetTexture("_DetailMap", Picture("GroundColor"));
                m.SetTexture("_DetailNormal", Picture("GroundNormal"));
                m.SetVector("_MapRect", rect);
                m.SetColor("_ShadowTint", Color.Lerp(Palette.Shadow, Color.white, 0.12f));
                m.SetColor("_RockColor", new Color(0.56f, 0.53f, 0.5f));
                m.SetColor("_LavaColor", Palette.Gold.Bright(1.1f));
                m.SetVector("_Shell", new Vector4(WorldLayout.Arena.x, WorldLayout.Arena.z, 60f));
                m.SetFloat("_WaterLevel", WorldLayout.WaterLevel);
            });
            Restart(field.Find("Terrain").GetComponent<WorldTerrain>());

            Fit("WorldGround", rect);
            Fit("Sea", rect);
            Fit("GrassBlade", rect);
            BuildVista();

            var sea = Decal(field, V(0, WorldLayout.WaterLevel, 0), 4400f, Material("Sea", "Sea", m =>
            {
                m.SetTexture("_DepthMap", Map("WorldDepth", false));
                m.SetTexture("_WaveMap", Picture("SeaWaves"));
                m.SetTexture("_FoamMap", Picture("SeaFoam"));
                m.SetVector("_MapRect", rect);
                m.SetColor("_ShallowColor", new Color(0.1f, 0.42f, 0.42f));
                m.SetColor("_DeepColor", new Color(0.015f, 0.14f, 0.24f));
                m.SetColor("_SwampColor", new Color(0.09f, 0.13f, 0.08f));
                m.SetColor("_FoamColor", new Color(0.93f, 0.96f, 0.97f));
            }));
            sea.name = "Sea";

            var flora = Group("Flora", field);
            flora.gameObject.SetActive(false);
            flora.gameObject.AddComponent<WorldFlora>().kinds = WorldLayout.PlantKinds.Select(FloraBuilder.KindOf).ToArray();
            flora.gameObject.SetActive(true);

            var grass = Group("Grass", field).gameObject.AddComponent<GrassField>();
            grass.material = Material("GrassBlade", "Grass", m =>
            {
                m.SetTexture("_GroundMap", Map("WorldGround", true));
                m.SetTexture("_SplatMap", Map("WorldSplat", false));
                m.SetTexture("_BiomeMap", Map("WorldBiome", false));
                m.SetVector("_MapRect", rect);
            });
            Restart(grass);

            Group("Berries", field).gameObject.AddComponent<BerryField>();
            BuildBridges();
            BuildZones();
            BuildWilds();
            BuildPlaces();
            BuildWeather();
        }

        static void Fit(string name, Vector4 rect)
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>($"{Root}/Materials/{name}.mat");
            if (material == null) return;
            material.SetVector("_MapRect", rect);
            if (material.HasProperty("_Shell"))
            {
                material.SetVector("_Shell", new Vector4(WorldLayout.Arena.x, WorldLayout.Arena.z, 60f));
                material.SetTexture("_SplatMap", Map("WorldSplat", false));
                material.SetTexture("_BiomeMap", Map("WorldBiome", false));
            }
            EditorUtility.SetDirty(material);
        }

        static void BuildVista()
        {
            const int turns = 420, rings = 26;
            var mesh = Mesh("Vista", () =>
            {
                var points = new Vector3[(turns + 1) * (rings + 1)];
                var uvs = new Vector2[points.Length];
                var colors = new Color[points.Length];
                var triangles = new int[turns * rings * 6];
                for (int j = 0, v = 0, t = 0; j <= rings; j++)
                    for (int i = 0; i <= turns; i++, v++)
                    {
                        float a = i % turns * Mathf.PI * 2f / turns, k = j / (float)rings, reach = Mathf.Lerp(1050f, 1850f, k);
                        var at = new Vector2(Mathf.Cos(a) * reach * 1.08f, Mathf.Sin(a) * reach);
                        float ridge = 0f, weight = 1f, size = 1f / 420f;
                        for (int o = 0; o < 5; o++, weight *= 0.48f, size *= 2.1f)
                            ridge += weight * Mathf.Pow(Mathf.Clamp01(1f - Mathf.Abs(Mathf.PerlinNoise(at.x * size + 91f + o * 13f, at.y * size + 57f) * 2f - 1f)), 2.2f);
                        float gap = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.3f, 0.62f, Mathf.PerlinNoise(Mathf.Cos(a) * 2.1f + 5f, Mathf.Sin(a) * 2.1f + 9f)));
                        float height = -40f + 290f * ridge * gap * Mathf.Sin(Mathf.PI * Mathf.Pow(k, 0.8f));
                        points[v] = new Vector3(at.x, height, at.y);
                        uvs[v] = new Vector2(i / 14f, (height + reach) / 170f);
                        colors[v] = new Color(1f, 1f, 1f, Mathf.InverseLerp(110f, 190f, height));
                        if (i == turns || j == rings) continue;
                        foreach (int c in new[] { v, v + 1, v + turns + 1, v + 1, v + turns + 2, v + turns + 1 }) triangles[t++] = c;
                    }
                var vista = new Mesh { vertices = points, uv = uvs, colors = colors, triangles = triangles };
                vista.RecalculateNormals();
                return vista;
            });
            var hills = Part(mesh, field, Vector3.zero, Vector3.one, Material("Vista", "Rock", m =>
            {
                m.SetTexture("_BaseMap", Picture("Scan_mountainside"));
                m.SetTexture("_BumpMap", Picture("Scan_mountainside_Normal"));
                m.SetColor("_BaseColor", new Color(0.42f, 0.47f, 0.46f));
                m.SetColor("_CapColor", new Color(0.93f, 0.96f, 1f, 1f));
                m.SetFloat("_CapEdge", 0.42f);
            }));
            hills.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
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

        static Vector3 Seat(Transform t, Vector3 at, float reach = 0.4f)
        {
            var world = t.TransformPoint(at);
            at.y += WorldLayout.Lowest(new Vector2(world.x, world.z), reach) - t.position.y;
            return at;
        }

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
                bridge.gameObject.AddComponent<Merged>();
                bridge.localRotation = Quaternion.LookRotation(along);
                Box(bridge, V(0, -0.15f, 0), V(4.6f, 0.3f, length));
                int count = Mathf.RoundToInt(length / 0.75f);
                for (int i = 0; i < count; i++)
                    Part("Box", bridge, V(0, -0.1f, (i + 0.5f) * length / count - length / 2f), V(4.6f, 0.26f, 0.68f), i % 2 == 0 ? Wood : WoodDark);
                foreach (int s in new[] { -1, 1 })
                {
                    Part("Rod", bridge, V(2.3f * s, 0.95f, 0), V(0.14f, length, 0.14f), Wood, V(90, 0, 0));
                    for (int i = 0; i <= 3; i++) Part("Rod", bridge, V(2.3f * s, 0.4f, (i / 3f - 0.5f) * (length - 0.4f)), V(0.22f, 1.3f, 0.22f), WoodDark);
                }
            }
        }

        static SpeciesData Snail(string key) => database.species.First(s => s.name == "Snail_" + key);
        static PropData[] Props(params string[] names) => names.Select(n => database.props.First(p => p.displayName == n)).ToArray();
        static PropData[] PropsOf(Element element) => database.props.Where(p => p.element == element).ToArray();

        static Vector2 FromPlan(float x, float y) => new Vector2((x - 600f) * PlanScale, (470f - y) * PlanScale);

        static WildZone Zone(string region, float x, float y, float radius, int count, int minLevel, int maxLevel, PropData[] props, params string[] snails)
        {
            var root = Group("Zone " + region, field, WorldLayout.OnGround(FromPlan(x, y)));
            var zone = root.gameObject.AddComponent<WildZone>();
            zone.radius = radius * ZoneScale;
            zone.propRadius = zone.radius * 1.4f;
            zone.creatureCount = Mathf.RoundToInt(count * ZoneScale);
            zone.minLevel = minLevel;
            zone.maxLevel = maxLevel;
            zone.species = snails.Select(Snail).ToArray();
            zone.props = props;
            return zone;
        }

        static void Guardian(WildZone zone, Element element, int level, float x, float y)
        {
            zone.guardian = database.SpeciesOf(element);
            zone.guardianLevel = level;
            zone.guardianName = $"{ElementChart.Name(element)} 수호자 {zone.guardian.displayName}";
            zone.guardianPoint = Group("GuardianPoint", zone.transform);
            zone.guardianPoint.position = WorldLayout.OnGround(FromPlan(x, y), 0.1f);
            Decal(zone.transform, zone.guardianPoint.localPosition + V(0, 0.05f, 0), 9f, Glow("GuardianCircle_" + element, 3, 1.1f, ElementChart.Color(element), 0.7f));
        }

        static void BuildZones()
        {
            Zone("plain", 572, 543, 17, 5, 1, 3, Props("덤불", "데이지", "참나무"), "Apple", "Swing");
            Zone("plain", 654, 546, 15, 4, 2, 4, Props("덤불", "튤립", "참나무"), "Slug", "Apple");
            Guardian(Zone("lake", 896, 387, 16, 4, 4, 7, PropsOf(Element.Water), "Cone", "Turban"), Element.Water, 8, 960, 387);
            Zone("lake", 864, 385, 16, 4, 3, 6, Props("버드나무", "부들", "연잎"), "Apple", "Cone");
            Guardian(Zone("fire", 518, 261, 20, 5, 8, 11, PropsOf(Element.Fire), "Volcano", "Firefly"), Element.Fire, 14, 523, 310);
            Zone("fire", 508, 353, 15, 4, 8, 11, Props("바위", "수정"), "Firefly", "Volcano");
            Zone("desert", 181, 524, 18, 4, 6, 9, Props("바위", "선인장", "수정"), "Desert");
            Zone("desert", 162, 632, 14, 4, 7, 10, Props("바위 아치", "선인장"), "Desert", "Firefly");
            Guardian(Zone("wind", 305, 676, 24, 6, 5, 8, PropsOf(Element.Wind), "Violet", "SeaButterfly", "Glaucus"), Element.Wind, 10, 204, 705);
            Zone("wind", 399, 635, 15, 4, 4, 7, Props("데이지", "튤립", "덤불"), "SeaButterfly", "Violet");
            Zone("swamp", 599, 752, 16, 5, 5, 8, Props("고사리", "버섯", "통나무"), "Giant", "Slug", "Apple");
            Zone("swamp", 540, 718, 13, 3, 5, 8, Props("고사리", "버섯"), "Slug");
            Guardian(Zone("earth", 865, 608, 22, 5, 6, 9, PropsOf(Element.Earth), "Swing", "Giant"), Element.Earth, 12, 893, 729);
            Zone("earth", 814, 493, 16, 4, 5, 8, Props("참나무", "소나무", "버섯"), "Giant", "Swing", "Slug");
            Zone("coral", 1105, 432, 17, 4, 7, 10, Props("산호", "조개"), "Turban", "Cone", "Glaucus");
            Zone("coral", 1082, 493, 12, 3, 7, 10, Props("산호", "조개"), "Glaucus", "SeaButterfly");
            Zone("pen", 1044, 684, 12, 3, 8, 11, Props("소나무", "버섯"), "Swing", "Giant");
            Zone("mount", 593, 231, 16, 4, 10, 13, Props("수정", "바위"), "Firefly", "Volcano");
            Zone("mount", 706, 191, 15, 4, 10, 13, Props("소나무", "수정"), "Glaucus", "Swing");
        }

        static void BuildWilds()
        {
            foreach (var at in new[]
            {
                (147, 721), (752, 409), (801, 743), (287, 580), (961, 741), (830, 194), (503, 449), (392, 730), (612, 340), (983, 610), (943, 489),
                (785, 318), (487, 176), (1018, 380), (507, 620), (692, 94), (929, 196), (349, 505), (701, 623), (663, 456), (421, 325), (92, 538)
            })
            {
                var world = FromPlan(at.Item1, at.Item2);
                string region = WorldLayout.RegionAt(world.x, world.y).key;
                int level = WildLevel(region);
                Zone(region, at.Item1, at.Item2, 14, 4, level - 1, level + 2, PropsIn(region), SnailsIn(region));
            }
        }

        static PropData[] PropsIn(string region)
        {
            switch (region)
            {
                case "plain": return Props("덤불", "데이지", "튤립");
                case "lake": return Props("버드나무", "부들", "조개");
                case "fire": return Props("바위", "수정");
                case "desert": return Props("선인장", "바위");
                case "wind": return Props("데이지", "튤립", "덤불");
                case "swamp": return Props("고사리", "버섯", "통나무");
                case "earth": return Props("참나무", "버섯", "통나무");
                case "coral": return Props("산호", "조개");
                case "pen": return Props("소나무", "버섯", "고사리");
                default: return Props("소나무", "수정", "바위");
            }
        }

        static string[] SnailsIn(string region)
        {
            switch (region)
            {
                case "plain": return new[] { "Apple", "Slug", "Swing" };
                case "lake": return new[] { "Cone", "Turban", "Apple" };
                case "fire": return new[] { "Volcano", "Firefly" };
                case "desert": return new[] { "Desert", "Firefly" };
                case "wind": return new[] { "Violet", "SeaButterfly", "Glaucus" };
                case "swamp": return new[] { "Giant", "Slug" };
                case "earth": return new[] { "Swing", "Giant", "Slug" };
                case "coral": return new[] { "Turban", "Glaucus", "Cone" };
                case "pen": return new[] { "Giant", "Swing", "Violet" };
                default: return new[] { "Glaucus", "Firefly", "Swing" };
            }
        }

        static void BuildPlaces()
        {
            var root = Group("Places", field);
            foreach (var place in WorldLayout.Places)
            {
                var spot = Group(place.name, root, WorldLayout.OnGround(place.position));
                var t = Group("Body", spot);
                t.gameObject.AddComponent<Merged>();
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
                    case "alpha": Lone(t, region, place.name); break;
                    case "camp": Camp(t); break;
                    case "village": Village(t); break;
                    case "circle": Circle(t, region, place.name); break;
                    case "garden": Garden(t, region); break;
                    case "shells": Shells(t); break;
                    default: Object.DestroyImmediate(spot.gameObject); break;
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

        static void Lamppost(Transform t, Vector3 at)
        {
            at = Seat(t, at);
            Place(M.Lantern, t, at, 1f);
            Lamp(t, at + V(0, 2.2f, 0), Palette.Gold, 8f, 5f);
        }

        static void Camp(Transform t)
        {
            FaceHome(t);
            var cloth = Toon("TentCloth", Color.Lerp(Palette.Danger, Palette.Path, 0.35f), Palette.Cream, 0.35f, 0f, 0f, true, new Vector2(0.2f, 0.5f));
            foreach (int s in new[] { -1, 1 })
            {
                Part("Box", t, V(1.05f * s, 1.35f, -3.6f), V(0.12f, 3.4f, 4f), cloth, V(0, 0, 36 * s));
                foreach (int e in new[] { -1, 1 }) Part("Rod", t, V(0.95f * s, 1.4f, -3.6f + 2.05f * e), V(0.16f, 3.6f, 0.16f), WoodDark, V(0, 0, 36 * s));
            }
            Part("Rod", t, V(0, 2.66f, -3.6f), V(0.16f, 4.6f, 0.16f), WoodDark, V(90, 0, 0));
            Box(t, V(0, 1.2f, -3.6f), V(2.8f, 2.4f, 4f));
            for (int i = 0; i < 8; i++) Part("Rock", t, Seat(t, Quaternion.Euler(0, i * 45, 0) * V(0, 0.08f, 0.95f) + V(0, 0, 0.8f), 0.2f), V(0.5f, 0.4f, 0.5f), Stone, V(0, i * 70, 0));
            for (int i = 0; i < 3; i++) Part("Rod", t, V(0, 0.22f, 0.8f), V(0.2f, 1.3f, 0.2f), WoodDark, V(74, i * 60, 0));
            var flame = Part("Drop", t, V(0, 0.2f, 0.8f), V(0.75f, 1.15f, 0.75f), M.Flame);
            Wobble(flame, 9f, default, default, V(0.08f, 0.16f, 0.08f));
            Lamp(t, V(0, 1.2f, 0.8f), Palette.Gold, 12f, 7f);
            Ambient(t, V(0, 1.4f, 0.8f), V(0.4f, 0.4f, 0.4f), Palette.StoneDark.Alpha(0.4f), 3f, 2.2f, V(0.3f, 1.3f, 0.1f), Glow("Smoke", 0, 1f, Color.white, 0.5f), 5f);
            Part("Rod", t, Seat(t, V(-2.6f, 0.3f, 1.4f), 0.9f), V(0.7f, 2.6f, 0.7f), Wood, V(90, 20, 0));
            Part("Rod", t, Seat(t, V(1.6f, 0.3f, 3f), 0.9f), V(0.7f, 2.4f, 0.7f), Wood, V(90, 70, 0));
            Part("Box", t, Seat(t, V(3f, 0.4f, -2.4f)), V(0.9f, 0.9f, 0.9f), Wood, V(0, 18, 0));
            Part("Box", t, Seat(t, V(3.2f, 0.35f, -3.7f)), V(0.8f, 0.8f, 0.8f), WoodDark, V(0, 40, 0));
            Lamppost(t, V(-3.6f, 0, -1.6f));
            Treasure(t, V(3f, 0, 0.4f));
        }

        static void Village(Transform t)
        {
            for (int i = 0; i < 3; i++)
            {
                float yaw = i * 120f + 20f;
                var house = Place(M.MushroomHouse, t, Seat(t, Quaternion.Euler(0, yaw, 0) * V(0, 0, 6.6f), 1.5f), Next(0.75f, 1.05f), yaw + 180f);
                var wall = house.gameObject.AddComponent<CapsuleCollider>();
                wall.radius = 2.1f;
                wall.height = 6f;
                wall.center = V(0, 3, 0);
                Lamppost(t, Quaternion.Euler(0, yaw + 60f, 0) * V(0, 0, 5f));
                for (int k = 0; k < 3; k++) Place(M.Mushroom, t, Seat(t, Quaternion.Euler(0, yaw + 34f + k * 18f, 0) * V(0, 0, Next(6.6f, 8.4f)), 0.2f), Next(0.6f, 1.5f));
            }
            Part("Rod", t, V(0, 0.3f, 0), V(3f, 0.8f, 3f), Stone);
            Part("Torus", t, V(0, 0.72f, 0), V(3f, 1.6f, 3f), MossStone);
            Part("Rod", t, V(0, 0.62f, 0), V(2.5f, 0.24f, 2.5f), M.Water);
            Solid(t, V(0, 0, 0), 1.5f, 3f);
            Treasure(t, V(0, 0, 3f));
        }

        static void Circle(Transform t, string region, string name)
        {
            for (int i = 0; i < 8; i++)
            {
                if (i == 0) continue;
                float yaw = i * 45f, h = i % 3 == 0 ? 2.2f : Next(3.4f, 5f);
                var at = Seat(t, Quaternion.Euler(0, yaw, 0) * V(0, 0, 7f), 0.6f);
                FloraBuilder.Boulder(i % 2 == 0 ? "Boulder_2" : "Boulder_3", LookOf(region), t, at + V(0, h * 0.32f, 0), V(2.1f, h, 1.6f), V(Next(-5, 5), yaw, Next(-6, 6)));
                Solid(t, at + V(0, 1.5f, 0), 0.7f, 4f);
            }
            foreach (int s in new[] { -1, 1 }) Place(M.CrystalCluster(WorldLayout.ElementOf(region)), t, Seat(t, V(8.4f * s, 0, 3f), 0.6f), Next(1f, 1.6f));
            var element = WorldLayout.ElementOf(region);
            var species = element == Element.None ? Snail("Swing") : database.SpeciesOf(element);
            Guard(t, region, name + "의 " + species.displayName, species, 3);
        }

        static void Garden(Transform t, string region)
        {
            for (int i = 0; i < 12; i++) if (i % 4 != 0) FloraBuilder.Boulder("Moss_" + (i % 3 + 1), LookOf(region), t, Seat(t, Quaternion.Euler(0, i * 30, 0) * V(0, 0.1f, 3f)), V(1.1f, 0.7f, 0.9f), V(0, i * 53, 0));
            foreach (int s in new[] { -1, 1 })
            {
                var bench = Group("Bench", t, Seat(t, V(4.6f * s, 0, 0), 0.8f), V(0, 90, 0));
                Part("Box", bench, V(0, 0.5f, 0), V(2.2f, 0.16f, 0.7f), Wood);
                foreach (int e in new[] { -1, 1 }) Part("Box", bench, V(0.8f * e, 0.2f, 0), V(0.2f, 0.5f, 0.6f), WoodDark);
            }
            Lamppost(t, V(3.4f, 0, 3.4f));
            Ambient(t, V(0, 2f, 0), V(12, 3, 12), Palette.Gold, 10f, 0.2f, V(0.1f, 0.2f, 0), Glow("GlowDot", 0), 6f);
            var zone = t.gameObject.AddComponent<WildZone>();
            zone.species = new[] { Snail("Firefly"), Snail("SeaButterfly") };
            zone.creatureCount = 3;
            zone.radius = 8f;
            zone.propRadius = 9f;
            zone.props = Props("데이지", "튤립");
            zone.minLevel = WildLevel(region) - 1;
            zone.maxLevel = WildLevel(region) + 1;
        }

        static void Shells(Transform t)
        {
            for (int i = 0; i < 5; i++)
            {
                float size = i == 0 ? 5.6f : Next(2f, 3.6f);
                var at = i == 0 ? Vector3.zero : Seat(t, Quaternion.Euler(0, i * 90 + 25, 0) * V(0, 0, Next(5f, 7.5f)));
                var shell = Part(i % 2 == 0 ? "ShellLong" : "ShellCone", t, at + V(0, -size * 0.2f, 0), V(size, size * 1.3f, size), OldShell, V(Next(18, 40), i * 80, Next(-14, 14)));
                shell.gameObject.AddComponent<MeshCollider>();
            }
            var zone = t.gameObject.AddComponent<WildZone>();
            zone.species = new SpeciesData[0];
            zone.creatureCount = 0;
            zone.propRadius = 9f;
            zone.props = Props("조개", "산호", "수정");
            Treasure(t, V(0, 0, 4.4f));
        }

        static int WildLevel(string region)
        {
            switch (region)
            {
                case "plain": return 3;
                case "lake": case "wind": return 6;
                case "swamp": case "earth": return 7;
                case "desert": return 9;
                case "coral": case "pen": return 10;
                default: return 11;
            }
        }

        static void Lone(Transform t, string region, string name)
        {
            var species = database.species.First(s => name.EndsWith(s.displayName) || s.displayName.EndsWith("왕달팽이") && name.EndsWith("왕달팽이") || name == "문지기 달팽이" && s.name == "Snail_Apple");
            for (int i = 0; i < 6; i++) FloraBuilder.Boulder("Boulder_" + (i % 3 + 1), LookOf(region), t, Seat(t, Quaternion.Euler(0, i * 60 + 12, 0) * V(0, 0.2f, 4.6f)), V(Next(1.3f, 2.1f), Next(1f, 1.8f), Next(1.3f, 1.9f)), V(0, i * 77, 0));
            Guard(t, region, name, species, 2);
        }

        static void Guard(Transform t, string region, string name, SpeciesData species, int lift)
        {
            var zone = t.gameObject.AddComponent<WildZone>();
            zone.species = new[] { species };
            zone.props = new PropData[0];
            zone.creatureCount = 1;
            zone.radius = 5f;
            zone.alphaName = name;
            zone.minLevel = zone.maxLevel = WildLevel(region) + lift;
            Decal(t, V(0, 0.12f, 0), 5f, Glow("GuardianCircle_" + species.element, 3, 1.1f, ElementChart.Color(species.element), 0.7f));
        }

        static void Spring(Transform t)
        {
            var spring = Place(M.Prop(Element.Water), t, V(0, -0.2f, 0), 3.4f);
            Solid(spring, V(0, 0.8f, 0), 1.2f, 3f);
            for (int i = 0; i < 5; i++) Place(M.CrystalCluster(Element.Water), t, Seat(t, Quaternion.Euler(0, i * 72, 0) * V(0, -0.1f, 5.6f)), Next(1.2f, 2.4f));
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
            var bark = Textured("StumpBark", Toon("StumpBark", Palette.Wood, Palette.Path, 0.85f, 0f, 0f, true, new Vector2(0.44f, 0.46f)), 6f, 0.35f);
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
            Part("Rod", bottle, V(0, 0, 8.7f), V(1.4f, 1.3f, 1.4f), Wood, V(90, 0, 0));
            Part("Box", bottle, V(0, 0.6f, -0.4f), V(4.4f, 4f, 4f), M.White);
            Box(bottle, V(0, 0, 1.5f), V(4.6f, 5f, 13f));
        }

        static void Greenhouse(Transform t)
        {
            foreach (int x in new[] { -1, 1 })
                for (int i = 0; i < 4; i++)
                {
                    Part("Rod", t, V(4f * x, 2f, i * 3f - 4.5f), V(0.35f, 4.4f, 0.35f), WoodDark);
                    Part("Rod", t, V(2f * x, 5f, i * 3f - 4.5f), V(0.3f, 4.6f, 0.3f), WoodDark, V(0, 0, 63 * x));
                    if (i < 3 && (i + x) % 3 != 0) Part("Box", t, V(4f * x, 2f, i * 3f - 3f), V(0.12f, 3.6f, 2.7f), M.Glass);
                }
            Part("Rod", t, V(0, 6f, 0), V(0.35f, 9.6f, 0.35f), WoodDark, V(90, 0, 0));
            foreach (int x in new[] { -1, 1 }) Box(t, V(4f * x, 2f, 0), V(0.5f, 4f, 9.4f));
            for (int i = 0; i < 7; i++) Place(i % 2 == 0 ? M.Mushroom : M.CrystalCluster(Element.Earth), t, V(Next(-3, 3), 0, Next(-4, 4)), Next(0.8f, 1.8f));
        }

        static void Shell(Transform t)
        {
            var shell = Part("ShellLong", t, V(0, -2.4f, 0), V(11f, 15f, 11f), OldShell, V(24, 40, 12));
            shell.gameObject.AddComponent<MeshCollider>();
        }

        static void Volcano(Transform t)
        {
            Lamp(t, V(0, 5f, 0), Palette.Fire, 40f, 16f);
            Ambient(t, V(0, 3f, 0), V(9, 2, 9), Palette.Fire, 22f, 0.35f, V(0.2f, 2.6f, 0.1f), Glow("GlowDot", 0), 6f);
            Ambient(t, V(0, 8f, 0), V(5, 2, 5), Palette.StoneDark.Alpha(0.55f), 5f, 9f, V(0.9f, 3.2f, 0.4f), Glow("Smoke", 0, 1f, Color.white, 0.5f), 9f);
        }

        static Landmark Mark(Transform t, LandmarkKind kind, Vector3 point, float reach, GameObject before, GameObject after)
        {
            var spot = t.parent;
            var landmark = spot.gameObject.AddComponent<Landmark>();
            landmark.kind = kind;
            landmark.title = spot.name;
            landmark.reach = reach;
            landmark.point = Group("Point", t, point);
            landmark.before = before;
            landmark.after = after;
            return landmark;
        }

        static GameObject Beside(Transform t, string name) => Group(name, t.parent, t.localPosition, t.localEulerAngles).gameObject;

        static void FaceHome(Transform t) => t.localRotation = Quaternion.LookRotation(V(-t.position.x, 0, -t.position.z));

        static void Tower(Transform t)
        {
            t.localRotation = Quaternion.LookRotation(V(t.position.x, 0, t.position.z));
            const float top = 8.6f;
            Part("Rod", t, V(0, 0.2f, 0), V(5.4f, 1.8f, 5.4f), MossStone);
            Part("Rod", t, V(0, 4f, 0.1f), V(3.5f, 8.4f, 3.5f), Stone);
            for (int i = 0; i < 3; i++) Part("Torus", t, V(0, 2.2f + i * 2.5f, 0.1f), V(3.7f, 3f, 3.7f), WoodDark);
            Part("Box", t, V(0, top - 0.2f, 0.55f), V(4.8f, 0.4f, 3.9f), Wood);
            foreach (int s in new[] { -1, 1 })
            {
                Part("Rod", t, V(0.42f * s, 4.6f, -1.72f), V(0.13f, 10.2f, 0.13f), WoodDark);
                Part("Rod", t, V(2.2f * s, top + 1.7f, -1.6f), V(0.2f, 3.4f, 0.2f), WoodDark);
                Part("Rod", t, V(2.2f * s, top + 1.7f, 2.3f), V(0.2f, 3.4f, 0.2f), WoodDark);
                Part("Rod", t, V(2.2f * s, top + 0.9f, 0.35f), V(0.13f, 4f, 0.13f), Wood, V(90, 0, 0));
                Box(t, V(2.35f * s, top + 0.6f, 0.35f), V(0.2f, 1.2f, 4.3f));
            }
            Part("Rod", t, V(0, top + 0.9f, 2.3f), V(0.13f, 4.4f, 0.13f), Wood, V(0, 0, 90));
            Box(t, V(0, top + 0.6f, 2.45f), V(4.8f, 1.2f, 0.2f));
            for (int i = 0; i < 19; i++) Part("Rod", t, V(0, 0.4f + i * 0.5f, -1.72f), V(0.1f, 0.84f, 0.1f), Wood, V(0, 0, 90));
            Part("Cone", t, V(0, top + 3.2f, 0.35f), V(6.4f, 2.6f, 6.4f), Toon("TowerRoof", Palette.Danger, Palette.Gold, 0.4f));
            Box(t, V(0, 3.8f, 0.1f), V(3.4f, 9.2f, 3.4f));
            Box(t, V(0, top - 0.25f, 0.55f), V(4.8f, 0.5f, 3.9f));
            var ladder = Group("Ladder", t, V(0, -0.3f, -1.75f)).gameObject.AddComponent<Ladder>();
            ladder.height = top + 1f;
            var unlit = Beside(t, "Unlit");
            var lit = Beside(t, "Lit");
            Part("Ball", unlit.transform, V(0, top + 0.42f, 1.3f), 0.9f, DarkStone);
            Part("Ball", lit.transform, V(0, top + 0.42f, 1.3f), 0.9f, M.Flame);
            Lamp(lit.transform, V(0, top + 1.6f, 0.6f), Palette.Gold, 16f, 7f);
            Mark(t, LandmarkKind.Tower, V(0, top + 0.1f, 0.35f), 1.9f, unlit, lit);
        }

        static void Treasure(Transform t, Vector3 at)
        {
            at = Seat(t, at, 0.7f);
            GameObject closed = Beside(t, "Closed"), open = Beside(t, "Open");
            Place(M.Chest(false), closed.transform, at, 1.2f, 0f);
            Place(M.Chest(true), open.transform, at, 1.2f, 0f);
            Mark(t, LandmarkKind.Chest, at + V(0, 0.5f, 0), 3f, closed, open);
        }

        static string LookOf(string region) => region == "fire" ? "Dark" : region == "desert" || region == "coral" ? "Desert" : region == "mount" ? "Snow" : "Moss";

        static void Cave(Transform t, string region)
        {
            FaceHome(t);
            string look = LookOf(region);
            FloraBuilder.Boulder("Boulder_1", look, t, V(0, 1.4f, -1.4f), V(8.4f, 7f, 6f));
            FloraBuilder.Boulder("Boulder_2", look, t, V(-3.2f, 0.9f, 0.5f), V(4f, 4.6f, 4f), V(0, 70, 0));
            FloraBuilder.Boulder("Boulder_3", look, t, V(3.2f, 0.9f, 0.5f), V(4f, 5f, 4f), V(0, 200, 0));
            Part("Ball", t, V(0, 1.1f, 0.9f), V(2.8f, 3.4f, 1.4f), M.Black);
            Solid(t, V(0, 1.5f, -0.8f), 3.4f, 7f);
            Treasure(t, V(0, 0, 3.7f));
        }

        static void Ruin(Transform t, string region)
        {
            var stone = region == "fire" ? DarkStone : MossStone;
            for (int i = 0; i < 6; i++)
            {
                var at = Seat(t, Quaternion.Euler(0, i * 60 + 15, 0) * V(0, 0, 4.4f), 0.8f);
                float h = i % 3 == 0 ? 1.6f : Next(3.2f, 5.2f);
                Part("Box", t, at + V(0, 0.2f, 0), V(1.7f, 0.5f, 1.7f), stone, V(0, i * 60, 0));
                Part("Rod", t, at + V(0, h / 2f, 0), V(1f, h, 1f), Stone, V(Next(-6, 6), 0, Next(-6, 6)));
                Box(t, at + V(0, 1.5f, 0), V(1.2f, 3f, 1.2f));
            }
            Part("Rod", t, Seat(t, V(1.6f, 0.4f, -1.4f), 1.2f), V(1f, 3.8f, 1f), Stone, V(90, 35, 0));
            Treasure(t, V(-0.4f, 0, 0.6f));
        }

        static void Nest(Transform t)
        {
            Part("Ball", t, V(0, 0.05f, 0), V(3.8f, 0.6f, 3.8f), Toon("NestStraw", Color.Lerp(Palette.Gold, Palette.Path, 0.5f)));
            Part("Torus", t, V(0, 0.12f, 0), V(4.4f, 3f, 4.4f), Wood);
            Part("Torus", t, V(0, 0.45f, 0), V(5f, 2.4f, 5f), WoodDark, V(0, 40, 0));
            var egg = Beside(t, "Egg");
            Place(M.Egg(), egg.transform, V(0, 0.18f, 0), 1.5f);
            Mark(t, LandmarkKind.Nest, V(0, 0.6f, 0), 4f, egg, null);
        }

        static void Statue(Transform t, string region)
        {
            FaceHome(t);
            Part("Rod", t, V(0, 0.4f, 0), V(3f, 1f, 3f), Stone);
            Part("SnailBody", t, V(0, 0.9f, 0), 1.5f, MossStone);
            Solid(t, V(0, 1.2f, 0), 1.5f, 4f);
            var element = WorldLayout.ElementOf(region);
            GameObject asleep = Beside(t, "Asleep"), awake = Beside(t, "Awake");
            Part("Ball", asleep.transform, V(0, 2.1f, -0.35f), V(1.7f, 1.9f, 1.7f), Stone);
            Part("Ball", awake.transform, V(0, 2.1f, -0.35f), V(1.7f, 1.9f, 1.7f), M.Bright(element));
            Lamp(awake.transform, V(0, 3.4f, 0), ElementChart.Color(element), 10f, 6f);
            Mark(t, LandmarkKind.Statue, V(0, 0.2f, 3f), 4f, asleep, awake);
        }

        static void BuildWeather()
        {
            var dot = Glow("GlowDot", 0);
            Ambient(field, V(0, 4, 0), V(254, 7, 234), Palette.Sun.Alpha(0.7f), 42f, 0.16f, V(0.5f, 0.12f, 0.25f), dot, 8f);
            Ambient(field, On(-190, 227, 3f), V(254, 4, 210), Palette.Fire, 56f, 0.24f, V(0.3f, 1.2f, 0.1f), dot, 6f);
            Ambient(field, On(-279, -215, 4f), V(279, 7, 210), Color.Lerp(Palette.Wind, Palette.Cream, 0.4f), 64f, 0.22f, V(3.2f, 0.2f, 1.2f), dot, 6f);
            Ambient(field, On(284, -127, 3f), V(234, 5, 186), Palette.Gold, 42f, 0.22f, V(0.2f, 0.1f, 0.1f), dot, 7f);
            Ambient(field, On(0, -281, 2f), V(186, 2, 118), Color.Lerp(Palette.Magic, Palette.Wind, 0.5f), 36f, 0.26f, V(0.2f, 0.25f, 0.1f), dot, 7f);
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
            var brick = Textured("ArenaWall", Toon("ArenaWall", Color.Lerp(Palette.Stone, Palette.StoneDark, 0.6f), Palette.Leaf, 0.95f, 0f, 0f, true, new Vector2(0.4f, 0.43f)), 7f, 0.3f);
            var scenery = Group("Scenery", arena);
            scenery.gameObject.AddComponent<Merged>();
            const int blocks = 34;
            const float opening = 0.92f;
            for (int i = 0; i < blocks; i++)
            {
                float turn = (i + 0.5f) / blocks * opening, h = Next(3.4f, 6f);
                var at = OnSummit(turn, 29.6f);
                Part("Box", scenery, at + V(0, h / 2f - 0.6f, 0), V(5.6f, h, 2f), brick, V(0, turn * 360f + Next(-4, 4), Next(-2, 2)));
                Box(scenery, at + V(0, 3f, 0), V(5.6f, 10f, 1.6f), turn * 360f);
            }
            for (int i = 0; i < 8; i++)
            {
                float turn = (i + 0.5f) / 8f * opening, yaw = turn * 360f;
                var p = OnSummit(turn, 27f);
                Part("Box", scenery, p + V(0, 0.4f, 0), V(3, 0.9f, 3), DarkStone, V(0, yaw, 0));
                Part("Rod", scenery, p + V(0, i % 3 == 0 ? 2.6f : 3.6f, 0), V(1.7f, i % 3 == 0 ? 4f : 6.4f, 1.7f), Stone);
                if (i % 3 == 0) continue;
                Part("Box", scenery, p + V(0, 7f, 0), V(2.6f, 0.7f, 2.6f), MossStone, V(0, yaw, 0));
                var flame = Part("Drop", scenery, p + V(0, 7.3f, 0), V(1.2f, 1.9f, 1.2f), M.Bright(Element.None));
                Wobble(flame, 8f, default, default, V(0.08f, 0.16f, 0.08f), default, i);
                Lamp(scenery, p + V(0, 7.6f, 0), Palette.Magic, 14f, 9f);
            }
            Decal(scenery, center + V(0, 0.06f, 0), 46f, Glow("ArenaCircle", 3, 0.9f, Palette.Magic, 0.38f));
            Ambient(scenery, center + V(0, 2, 0), V(50, 3, 50), Palette.Magic, 24f, 0.24f, V(0, 0.6f, 0), Glow("GlowDot", 0), 6f);
            for (int i = 1; i < 12; i++)
            {
                float turn = i / 13f;
                var p = OnSummit(turn, 34.5f);
                p.y = WorldLayout.Height(p.x, p.z);
                Place(M.Lantern, scenery, p, 1.2f, turn * 360f);
                Lamp(scenery, p + V(0, 2.4f, 0), Palette.Gold, 9f, 5f);
            }

            var gate = Group("Gate", arena, WorldLayout.Gate + V(0, 4, 0));
            gate.gameObject.AddComponent<BoxCollider>().size = V(12.5f, 10, 2);
            foreach (int s in new[] { -1, 1 })
            {
                Part("Box", gate, V(3f * s, 0.6f, 0), V(6f, 10f, 1.5f), WoodDark);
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
