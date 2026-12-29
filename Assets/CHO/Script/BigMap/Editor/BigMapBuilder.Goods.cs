using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using static TinyWorld.TinyWorldAssets;

namespace TinyWorld
{
    // 마을에서 얻는 물건: 설계도 무기 셋, 날아가는 것, 양배추, 가게마다 네 가지 비바리움 장식
    static partial class BigMapBuilder
    {
        const string WareFolder = "Assets/CHO/MapContent/Decor", GoodsFolder = "Assets/CHO/MapContent/Resources";

        sealed class Ware
        {
            public string key, name, shop;
            public int price;
            public Element element;
            public float bonus = 0.06f;
            public Action<Kit> build;
            public Action<PropData> setup;
        }

        static Ware[] Wares => new[]
        {
            new Ware { key = "MushroomLamp", name = "버섯 등", shop = "잡화점", price = 90, element = Element.Grass, build = MushroomLampShape },
            new Ware { key = "Picket", name = "꽃 울타리", shop = "잡화점", price = 50, element = Element.Earth, build = PicketShape },
            new Ware { key = "TinyWell", name = "꼬마 우물", shop = "잡화점", price = 170, element = Element.Water, bonus = 0.08f, build = TinyWellShape },
            new Ware { key = "FlowerCart", name = "꽃수레", shop = "잡화점", price = 140, element = Element.Wind, bonus = 0.08f, build = FlowerCartShape },

            new Ware { key = "CoralVase", name = "산호 꽃병", shop = "산호 꽃집", price = 100, element = Element.Water, build = CoralVaseShape },
            new Ware { key = "PearlClam", name = "진주 조개", shop = "산호 꽃집", price = 240, element = Element.Water, bonus = 0.1f, build = PearlClamShape },
            new Ware { key = "StarPot", name = "불가사리 화분", shop = "산호 꽃집", price = 80, element = Element.Water, build = StarPotShape },
            new Ware { key = "KelpArch", name = "해초 아치", shop = "산호 꽃집", price = 160, element = Element.Grass, bonus = 0.08f, build = KelpArchShape },

            new Ware { key = "PaperStand", name = "종이 등", shop = "등불 가게", price = 100, element = Element.Grass, build = PaperStandShape },
            new Ware { key = "LampLine", name = "등불 줄", shop = "등불 가게", price = 180, element = Element.Wind, bonus = 0.08f, build = LampLineShape },
            new Ware { key = "FireflyJar", name = "반딧불 병", shop = "등불 가게", price = 90, element = Element.Grass, build = FireflyJarShape },
            new Ware { key = "LotusLamp", name = "연꽃 등", shop = "등불 가게", price = 130, element = Element.Water, build = LotusLampShape, setup = p => { p.floats = true; p.draft = 0.05f; } },

            new Ware { key = "LavaLamp", name = "용암 유리등", shop = "용암 공방", price = 140, element = Element.Fire, build = LavaLampShape },
            new Ware { key = "ObsidianSnail", name = "흑요석 달팽이", shop = "용암 공방", price = 300, element = Element.Earth, bonus = 0.1f, build = ObsidianSnailShape },
            new Ware { key = "TinyVolcano", name = "꼬마 화산", shop = "용암 공방", price = 240, element = Element.Fire, bonus = 0.1f, build = TinyVolcanoShape },
            new Ware { key = "FireBowl", name = "불꽃 화로", shop = "용암 공방", price = 150, element = Element.Fire, bonus = 0.08f, build = FireBowlShape }
        };

        // 씬은 건드리지 않는다. 물건의 모델과 장식 자료, 게임이 읽는 "Village Goods"를 만들고 장식을 GameDatabase에 더한다
        [MenuItem("TinyWorld/마을 물건 만들기")]
        static void VillageWares()
        {
            Big.Begin();
            foreach (var folder in new[] { WareFolder, GoodsFolder }) Directory.CreateDirectory(folder);
            AssetDatabase.Refresh();

            var made = Wares.Select(w => (ware: w, prop: Keep<PropData>($"{WareFolder}/Decor_{w.key}.asset", p =>
            {
                p.displayName = w.name;
                p.element = w.element;
                p.model = WareModel(w);
                p.bonus = w.bonus;
                p.population = 0;
                p.sold = true;
                w.setup?.Invoke(p);
            }))).ToArray();

            var database = AssetDatabase.LoadAssetAtPath<GameDatabase>("Assets/RYU/Data/GameDatabase.asset");
            database.props = database.props.Where(p => p != null).Union(made.Select(m => m.prop)).ToArray();
            EditorUtility.SetDirty(database);

            Cabbage();
            Keep<VillageGoods>($"{GoodsFolder}/{VillageGoods.Path}.asset", g =>
            {
                g.weapons = new[] { SlingModel(), SwordModel(), WandModel() };
                g.stone = Kit.Model("Shot Stone", kit =>
                {
                    kit.Use("bright#D8FF7A").Ball(Vector3.zero, 0.13f, 24, 16);
                    kit.Use("paint").Tint("6E472D").Ring(Vector3.zero, 0.13f, 0.022f, default, 30, 8).Ring(Vector3.zero, 0.13f, 0.022f, V(90, 0, 0), 30, 8);
                });
                g.orb = Kit.Model("Shot Orb", kit =>
                {
                    kit.Use("glow#CFF3FF").Ball(Vector3.zero, 0.2f, 28, 18);
                    kit.Use("bubble").Ball(Vector3.zero, 0.36f, 32, 20);
                    for (int i = 0; i < 5; i++) kit.Use("glow#8FE6FF").Ball(Quaternion.Euler(i * 47f, i * 72f, 0) * V(0, 0, 0.32f), 0.035f, 12, 8);
                });
                g.wave = Kit.Model("Shot Wave", kit =>
                {
                    // 앞으로 부푼 초승달
                    void Moon(string skin, float r, float wide, float high) => kit.Use(skin).Tube(Enumerable.Range(0, 41).Select(i => { float a = Mathf.Lerp(-78f, 78f, i / 40f) * Mathf.Deg2Rad; return V(Mathf.Sin(a) * r, 0, Mathf.Cos(a) * r - r * 0.62f); }).ToArray(), q => wide * Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Clamp(q, 0.01f, 0.99f)), 0.8f) + 0.004f, 14);
                    Moon("bright#FF5A1E", 1.1f, 0.15f, 0); Moon("bright#FFC24A", 1.19f, 0.08f, 0);
                });
                g.cabbage = Kit.Model("Cabbage Head", CabbageShape);
                g.blueprint = Kit.Model("Blueprint Scroll", ScrollShape);
                g.shelves = made.GroupBy(m => m.ware.shop).Select(s => new VillageGoods.Shelf { shop = s.Key, props = s.Select(m => m.prop).ToArray(), prices = s.Select(m => m.ware.price).ToArray() }).ToArray();
            });
            AssetDatabase.SaveAssets();
            Debug.Log($"마을 물건을 만들었습니다. 장식 {made.Length}개, 데이터베이스의 환경물 {database.props.Length}개");
        }

        // 이미 있으면 그 파일을 고쳐 쓴다. 저장 파일이 장식을 파일 이름으로 찾으므로 이름은 바꾸지 않는다
        static T Keep<T>(string path, Action<T> fill) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            bool fresh = asset == null;
            if (fresh) asset = ScriptableObject.CreateInstance<T>();
            fill(asset);
            if (fresh) AssetDatabase.CreateAsset(asset, path);
            EditorUtility.SetDirty(asset);
            return asset;
        }

        static GameObject WareModel(Ware ware) => Kit.Model("Decor " + ware.key, ware.build);
        static GameObject WareModel(string key) => WareModel(Wares.First(w => w.key == key));

        // 받침 위에 파는 물건을 올려 두면 팻말이 없어도 무엇을 파는지 보인다
        static void Display(Transform shop, string key, Vector3 at, float size = 0.95f, float yaw = 0f)
        {
            var stand = Group("진열 " + key, shop, at, V(0, yaw, 0));
            Set(Kit.Model("Display Stand", kit => kit.Use("wood").Tint("8D6244").Drum(V(0, -0.4f, 0), 0.52f, 0.95f, 36, 0.05f, 0.46f).Tint("C08F60").Drum(V(0, 0.52f, 0), 0.62f, 0.12f, 40, 0.04f).Use("paint").Tint("F2C14E").Ring(V(0, 0.36f, 0), 0.485f, 0.03f, default, 40, 8), true), stand, Vector3.zero);
            Set(WareModel(key), stand, V(0, 0.64f, 0), size);
        }

        // 설계도를 파는 곳 앞에 그 무기를 크게 세워 천천히 돌린다
        static void Show(Transform shop, GameObject weapon, Vector3 at, float size, string stone, string trim, float lift = 0.95f, Vector3 lean = default)
        {
            var stand = Group("무기 진열", shop, at);
            Set(Kit.Model("Weapon Stand " + stone, kit =>
            {
                kit.Use("stone").Tint(stone).Lathe(V(0, -0.5f, 0), 40, new[] { Kit.P(0, 0), Kit.P(0.62f, 0), Kit.P(0.66f, 0.1f), Kit.P(0.64f, 0.6f), Kit.P(0.46f, 0.74f), Kit.P(0.4f, 1.02f), Kit.P(0.5f, 1.14f), Kit.P(0.56f, 1.2f), Kit.P(0.54f, 1.28f), Kit.P(0, 1.28f) });
                kit.Use("paint").Tint(trim).Ring(V(0, 0.24f, 0), 0.45f, 0.035f, default, 40, 8).Ring(V(0, 0.75f, 0), 0.53f, 0.03f, default, 40, 8);
            }, true), stand, Vector3.zero);
            var spin = Group("Spin", stand, V(0, lift, 0));
            Set(weapon, Group("Lean", spin, Vector3.zero, lean), Vector3.zero, size);
            Wobble(spin, 1f, default, V(0, 0.05f, 0), default, V(0, 32f, 0));
        }

        // ---------- 설계도 무기 ----------

        static GameObject SlingModel() => Kit.Model("Weapon Sling", SlingShape, false, t => Group("Grip", t, V(0, -0.16f, -0.02f), V(12, 0, 0)));
        static GameObject SwordModel() => Kit.Model("Weapon Sword", SwordShape);
        static GameObject WandModel() => Kit.Model("Weapon Wand", WandShape);

        // 갈라진 나뭇가지에 반딧불 열매를 단 새총. 앞(+Z)으로 쏜다
        static void SlingShape(Kit kit)
        {
            Color bark = Kit.Hex("7A4E2E"), pale = Kit.Hex("C08A55");
            Func<float, float, Color> grain = (u, v) => Color.Lerp(bark, pale, 0.5f + 0.5f * Mathf.Sin(u * 19f + Mathf.Sin(v * 9f) * 2f));
            kit.Use("wood").Tube(new[] { V(0, -0.36f, -0.05f), V(0, -0.2f, -0.03f), V(0, -0.04f, 0), V(0, 0.08f, 0.01f) }, q => 0.062f - 0.012f * Mathf.Sin(q * Mathf.PI), 24, grain);
            kit.Use("paint").Tint("4FA35A");
            for (int i = 0; i < 9; i++) kit.Tint(i % 2 == 0 ? "3F8A4A" : "5DB568").Ring(V(0, -0.27f + i * 0.026f, -0.041f + i * 0.0035f), 0.055f, 0.014f, V(-7, 0, 0), 24, 8);
            foreach (int s in new[] { -1, 1 })
            {
                kit.Use("wood").Tube(new[] { V(0, 0.05f, 0.01f), V(0.08f * s, 0.12f, 0.015f), V(0.17f * s, 0.22f, 0.02f), V(0.2f * s, 0.34f, 0.015f), V(0.18f * s, 0.45f, 0f) }, q => Mathf.Lerp(0.052f, 0.03f, q), 22, grain);
                kit.Use("paint").Tint("E0B24A").Ring(V(0.192f * s, 0.38f, 0.01f), 0.036f, 0.012f, V(0, 0, 8f * s), 24, 8);
                kit.Use("bright#D8FF7A").Ball(V(0.178f * s, 0.485f, 0), V(0.052f, 0.06f, 0.052f), default, 22, 14);
                // 고무줄은 뒤로 당겨진 가죽 주머니로 모인다
                kit.Use("paint").Tint("C8452E").Tube(new[] { V(0.19f * s, 0.385f, -0.02f), V(0.13f * s, 0.35f, -0.13f), V(0.05f * s, 0.32f, -0.235f) }, q => 0.013f, 10);
                kit.Within(V(0.05f * s, 0.1f, 0.03f), V(-24f, 40f * s, -30f * s), Vector3.one, () => Both(kit.Use("paint"), 10, 12, (u, v) => { float x = (u - 0.5f) * 2f; return V(x * 0.055f * Mathf.Sin(Mathf.PI * Mathf.Pow(v, 0.8f)), v * 0.02f + x * x * 0.012f, v * 0.17f); }, (u, v) => Color.Lerp(Kit.Hex("4E9A46"), Kit.Hex("A8DB6A"), v) * (Mathf.Abs(u - 0.5f) < 0.08f ? 1.15f : 1f)));
            }
            kit.Use("paint").Tint("6E3F28").Ball(V(0, 0.315f, -0.25f), V(0.075f, 0.055f, 0.03f), V(-14, 0, 0), 24, 14);
            kit.Use("bright#D8FF7A").Ball(V(0, 0.32f, -0.225f), 0.042f, 20, 14);
        }

        // 검은 흑요석 날에 용암이 흐르는 검. 한쪽 날은 이빨처럼 서 있다
        static void SwordShape(Kit kit)
        {
            const float root = 0.52f, length = 1.42f;
            Vector3 Blade(float u, float v, float wide, float thick, bool teeth)
            {
                float a = u * Mathf.PI * 2f, c = Mathf.Cos(a), s = Mathf.Sin(a);
                float w = wide * (0.115f + 0.05f * Mathf.Sin(Mathf.PI * Mathf.Min(1f, v * 1.2f))) * Kit.Pow(1f - Mathf.Pow(v, 4.5f), 0.62f);
                float bite = v * 7.5f;
                if (teeth && c > 0f && v < 0.93f) w *= 0.92f + 0.3f * Mathf.Pow(bite - Mathf.Floor(bite), 1.5f);
                return V(Mathf.Sign(c) * c * c * w + 0.12f * v * v, root + v * length, Mathf.Sign(s) * s * s * thick * (1f - 0.6f * v));
            }
            kit.Use("bright#FF7A2A").Surface(28, 90, (u, v) => Blade(u, v, 1.14f, 0.018f, true));
            kit.Use("paint").Surface(28, 90, (u, v) => Blade(u, v, 1f, 0.046f, true), (u, v) => Color.Lerp(Kit.Hex("5A4458"), Kit.Hex("1E1722"), Mathf.Abs(Mathf.Cos(u * Mathf.PI * 2f)) * 1.1f) * Mathf.Lerp(0.86f, 1.12f, v));
            kit.Use("bright#FFC24A").Surface(20, 60, (u, v) => { var p = Blade(u, Mathf.Lerp(0.02f, 0.86f, v), 0.34f * Kit.Pow(Mathf.Sin(Mathf.PI * Mathf.Clamp(v, 0.004f, 0.996f)), 0.4f), 0.076f, false); return p; });
            // 날개처럼 말려 올라간 코등이
            foreach (int s in new[] { -1, 1 })
            {
                kit.Use("paint").Tint("C98A3C").Tube(new[] { V(0, 0.47f, 0), V(0.12f * s, 0.465f, 0), V(0.24f * s, 0.52f, 0), V(0.32f * s, 0.64f, 0), V(0.3f * s, 0.8f, 0) }, q => 0.055f * (1f - q) + 0.006f, 22);
                kit.Tint("8A5A34").Tube(new[] { V(0.08f * s, 0.45f, 0), V(0.18f * s, 0.4f, 0), V(0.24f * s, 0.3f, 0) }, q => 0.036f * (1f - q) + 0.005f, 18);
                kit.Tint("2B222B").Ball(V(0, 0.47f, 0.04f * s), V(0.105f, 0.095f, 0.05f), default, 26, 16);
                kit.Use("bright#FF5A20").Ball(V(0, 0.47f, 0.085f * s), V(0.05f, 0.06f, 0.026f), default, 22, 14);
            }
            // 가죽을 감은 손잡이와 불씨를 문 끝
            kit.Use("paint").Lathe(V(0, -0.02f, 0), 26, Enumerable.Range(0, 45).Select(i => Kit.P(i == 0 || i == 44 ? 0f : 0.043f + 0.007f * Mathf.Abs(Mathf.Sin(i * 0.72f)), i * 0.01f)).ToArray(), (u, v) => Color.Lerp(Kit.Hex("4A2426"), Kit.Hex("8E4A3A"), 0.5f + 0.5f * Mathf.Sin((v * 9f + u) * Mathf.PI * 2f)));
            kit.Tint("C98A3C").Ring(V(0, 0.415f, 0), 0.052f, 0.016f, default, 28, 10).Ring(V(0, -0.005f, 0), 0.05f, 0.018f, default, 28, 10);
            kit.Use("bright#FF7A2A").Ball(V(0, -0.085f, 0), 0.056f, 24, 16);
            for (int i = 0; i < 4; i++) { var o = Quaternion.Euler(0, i * 90f + 45f, 0); kit.Use("paint").Tint("C98A3C").Tube(new[] { o * V(0, -0.01f, 0.05f), o * V(0, -0.07f, 0.072f), o * V(0, -0.13f, 0.045f), o * V(0, -0.155f, 0.012f) }, q => 0.014f * (1f - q) + 0.003f, 12); }
        }

        // 조개 부채가 큰 진주를 감싼 마법봉
        static void WandShape(Kit kit)
        {
            kit.Use("shell").Tube(Enumerable.Range(0, 33).Select(i => { float q = i / 32f; return V(Mathf.Sin(q * 8f) * 0.012f, q * 0.96f, Mathf.Cos(q * 8f) * 0.012f); }).ToArray(), q => Mathf.Lerp(0.046f, 0.034f, q), 24, (u, v) => { float w = (v * 5f + u) % 1f; return Color.Lerp(Kit.Hex("FFF7F2"), Kit.Hex("FF9DB6"), Mathf.SmoothStep(0f, 1f, 1f - Mathf.Abs(w - 0.5f) * 3.2f)); });
            kit.Use("paint").Tint("E9B949").Tube(Enumerable.Range(0, 97).Select(i => { float q = i / 96f, a = q * Mathf.PI * 7f; return V(Mathf.Cos(a) * 0.052f + Mathf.Sin(q * 8f) * 0.012f, 0.34f + q * 0.58f, Mathf.Sin(a) * 0.052f + Mathf.Cos(q * 8f) * 0.012f); }).ToArray(), q => 0.009f, 8);
            foreach (float y in new[] { 0.02f, 0.34f }) kit.Ring(V(0, y, 0), 0.048f, 0.015f, default, 28, 10);
            kit.Ball(V(0, -0.05f, 0), V(0.04f, 0.075f, 0.04f), default, 22, 14);
            kit.Lathe(V(0, 0.92f, 0), 32, new[] { Kit.P(0, 0), Kit.P(0.04f, 0), Kit.P(0.05f, 0.03f), Kit.P(0.09f, 0.08f), Kit.P(0.105f, 0.115f), Kit.P(0.085f, 0.115f), Kit.P(0, 0.07f) });
            kit.Within(V(0, 0.98f, -0.05f), V(-84f, 180f, 0), Vector3.one, () => Scallop(kit, 0.4f, "FF9DB6", "FFF7F2"));
            foreach (int s in new[] { -1, 1 })
            {
                kit.Use("paint").Tint("E9B949").Tube(new[] { V(0.06f * s, 1f, 0.02f), V(0.17f * s, 1.05f, 0.05f), V(0.22f * s, 1.17f, 0.07f), V(0.18f * s, 1.31f, 0.08f) }, q => 0.021f * (1f - q) + 0.006f, 14);
                kit.Use("glow#CFF3FF").Ball(V(0.175f * s, 1.33f, 0.08f), 0.026f, 16, 10);
            }
            kit.Use("glow#E9FAFF").Ball(V(0, 1.15f, 0.055f), 0.115f, 32, 22);
            kit.Use("paint").Tint("FFFFFF").Ball(V(-0.035f, 1.2f, 0.145f), V(0.022f, 0.016f, 0.008f), V(-24, -18, 20), 12, 8);
        }

        // 부채 모양 조개껍데기. 꼭지가 원점이고 앞(+Z)으로 펼쳐지며 오목한 쪽이 위다
        static void Scallop(Kit kit, float r, string rim, string heart, int ribs = 9) => Both(kit.Use("shell"), 72, 18, (u, v) =>
        {
            float a = (u - 0.5f) * 168f * Mathf.Deg2Rad, rib = Mathf.Cos((u - 0.5f) * ribs * 2f * Mathf.PI), far = r * v * (0.84f + 0.16f * Mathf.Cos(a)) * (1f + 0.045f * rib * v);
            return V(Mathf.Sin(a) * far, r * (0.03f * rib * v - 0.24f * Mathf.Sin(Mathf.PI * Mathf.Pow(v, 0.8f)) * (0.55f + 0.45f * Mathf.Cos(a))), Mathf.Cos(a) * far);
        }, (u, v) => Color.Lerp(Kit.Hex(heart), Kit.Hex(rim), v * v) * (Mathf.Cos((u - 0.5f) * ribs * 2f * Mathf.PI) > -0.2f ? 1f : 0.88f));

        // 살짝 펼쳐진 두루마리 설계도
        static void ScrollShape(Kit kit)
        {
            Color paper = Kit.Hex("F3E2B8"), edge = Kit.Hex("D9BD86");
            Both(kit.Use("paint"), 24, 30, (u, v) => V((u - 0.5f) * 1.1f, 0.12f + 0.03f * Mathf.Sin(v * Mathf.PI) + 0.012f * Mathf.Sin(u * 9f), (v - 0.5f) * 1f), (u, v) => Color.Lerp(paper, edge, Mathf.Pow(Mathf.Abs(u - 0.5f) * 2f, 6f)));
            foreach (int s in new[] { -1, 1 })
            {
                kit.Use("paint").Tint("E9D29C").Rod(V(-0.55f, 0.12f, 0.53f * s), V(0.55f, 0.12f, 0.53f * s), 0.1f, 0.1f, 30).Use("wood").Tint("8D6244").Rod(V(-0.64f, 0.12f, 0.53f * s), V(0.64f, 0.12f, 0.53f * s), 0.045f, 0.045f, 20);
                foreach (int e in new[] { -1, 1 }) kit.Use("paint").Tint("E9B949").Ball(V(0.67f * e, 0.12f, 0.53f * s), 0.062f, 20, 14);
            }
            kit.Within(V(0, 0.165f, 0), V(-90, 0, 0), Vector3.one, () => { SpiralIcon(kit, "3F7FCB", 0.26f, 2.6f); foreach (int s in new[] { -1, 1 }) kit.Tube(new[] { V(0.36f * s, -0.28f, 0.02f), V(0.36f * s, 0.28f, 0.02f) }, q => 0.012f, 6); });
        }

        // ---------- 잡화점 장식 ----------

        static void Moss(Kit kit, float r) => kit.Use("paint").Ball(V(0, 0, 0), V(r, r * 0.14f, r), default, 36, 12, d => Color.Lerp(Kit.Hex("4E8A3E"), Kit.Hex("8FC95A"), d.y * 0.7f + 0.3f));

        static void MushroomLampShape(Kit kit)
        {
            Moss(kit, 0.5f);
            foreach (var (x, z, h, r, tone, seed) in new[] { (0f, 0f, 0.72f, 0.46f, "FF8F5A", 3), (0.36f, 0.16f, 0.34f, 0.23f, "FFC33E", 5), (-0.31f, 0.2f, 0.26f, 0.18f, "FFC33E", 8) })
            {
                kit.Use("paint").Tube(new[] { V(x, -0.04f, z), V(x + 0.03f, h * 0.45f, z), V(x - 0.01f, h + 0.04f, z + 0.01f) }, q => r * Mathf.Lerp(0.36f, 0.22f, q), 26, (u, v) => Color.Lerp(Kit.Hex("D9C79A"), Kit.Hex("FFF6DC"), v * 1.3f));
                kit.Use("lit#FFB84A").Cap(V(x, h, z), r, r * 0.86f, tone, "FFE9A8", "FFF6E2", 9, 0.16f, seed, 0.1f);
            }
        }

        static void PicketShape(Kit kit)
        {
            foreach (float y in new[] { 0.24f, 0.52f }) kit.Use("wood").Tint("D9B380").Beam(V(-0.86f, y, -0.03f), V(0.86f, y, -0.03f), 0.05f, 0.09f, 0.02f);
            for (int i = 0; i < 6; i++) kit.Use("wood").Tint(i % 2 == 0 ? "F3E3C6" : "E6CFA4").Extrude(V(-0.72f + i * 0.288f, -0.03f, 0.025f), Kit.ArchLine(0.2f, 0.78f + 0.05f * (i % 3), 16), 0.055f, default, 0.018f);
            // 울타리를 타고 오르는 꽃 덩굴
            Vector3 Vine(float q) => V(Mathf.Lerp(-0.82f, 0.82f, q), 0.36f + 0.2f * Mathf.Sin(q * 11f), 0.075f + 0.02f * Mathf.Cos(q * 17f));
            kit.Use("paint").Tint("5C9A48").Tube(Enumerable.Range(0, 61).Select(i => Vine(i / 60f)).ToArray(), q => 0.016f, 10);
            for (int i = 0; i < 9; i++)
            {
                var at = Vine((i + 0.5f) / 9f) + V(0, 0, 0.03f);
                string tone = i % 3 == 0 ? "FF8FB0" : i % 3 == 1 ? "FFD35C" : "C79BFF";
                for (int k = 0; k < 5; k++) kit.Use("paint").Tint(tone).Ball(at + Quaternion.Euler(0, 0, k * 72f) * V(0, 0.042f, 0), V(0.028f, 0.036f, 0.014f), V(0, 0, k * 72f), 14, 8);
                kit.Tint("FFF1A8").Ball(at + V(0, 0, 0.012f), 0.02f, 14, 8);
            }
        }

        static void TinyWellShape(Kit kit)
        {
            Moss(kit, 0.58f);
            kit.Use("stone").Tint("B0A6AE").Lathe(V(0, 0, 0), 40, new[] { Kit.P(0.4f, 0), Kit.P(0.41f, 0.44f), Kit.P(0.44f, 0.48f), Kit.P(0.43f, 0.54f), Kit.P(0.32f, 0.54f), Kit.P(0.3f, 0.5f), Kit.P(0.3f, 0.2f) });
            for (int row = 0; row < 3; row++) for (int i = 0; i < 10; i++) { float a = i * 36f + row * 18f; kit.Tint((i + row) % 3 == 0 ? "9B919C" : (i + row) % 3 == 1 ? "C8BFC6" : "B7ADB5").Ball(Quaternion.Euler(0, a, 0) * V(0, 0.09f + row * 0.145f, 0.4f), V(0.115f, 0.07f, 0.05f), V(0, a, 0), 18, 10); }
            kit.Use("water#3E9BD6").Drum(V(0, 0.36f, 0), 0.31f, 0.03f, 36, 0.005f);
            foreach (int s in new[] { -1, 1 }) kit.Use("wood").Tint("7A5238").Rod(V(0.36f * s, 0.46f, 0), V(0.34f * s, 1.16f, 0), 0.036f, 0.032f, 18);
            kit.Tint("B98A5E").Rod(V(-0.42f, 0.95f, 0), V(0.46f, 0.95f, 0), 0.032f, 0.032f, 18).Rod(V(0.46f, 0.95f, 0), V(0.46f, 0.8f, 0), 0.02f, 0.02f, 14);
            kit.Use("paint").Tint("E6D2A4").Rod(V(0.05f, 0.95f, 0), V(0.05f, 0.72f, 0), 0.01f, 0.01f, 8);
            kit.Use("wood").Tint("A87449").Lathe(V(0.05f, 0.58f, 0), 26, new[] { Kit.P(0, 0), Kit.P(0.07f, 0), Kit.P(0.09f, 0.14f), Kit.P(0.075f, 0.14f), Kit.P(0.06f, 0.03f), Kit.P(0, 0.03f) });
            kit.Use("paint").Cap(V(0, 1.1f, 0), 0.62f, 0.44f, "D9423A", "EFD9A9", "FFF8E6", 11, 0.15f, 6, 0.1f);
        }

        static void FlowerCartShape(Kit kit)
        {
            kit.Use("wood").Tint("B98A5E").Box(V(0, 0.42f, 0), V(1.05f, 0.26f, 0.58f), default, 0.035f).Tint("8D6244").Box(V(0, 0.56f, 0.29f), V(1.12f, 0.06f, 0.05f), default, 0.02f).Box(V(0, 0.56f, -0.29f), V(1.12f, 0.06f, 0.05f), default, 0.02f);
            foreach (int s in new[] { -1, 1 })
            {
                kit.Use("wood").Tint("8D6244").Ring(V(-0.12f, 0.24f, 0.36f * s), 0.22f, 0.032f, V(90, 0, 0), 40, 10).Ball(V(-0.12f, 0.24f, 0.37f * s), V(0.05f, 0.05f, 0.04f), default, 18, 12);
                for (int i = 0; i < 6; i++) { float a = i * 60f * Mathf.Deg2Rad; kit.Tint("B98A5E").Rod(V(-0.12f, 0.24f, 0.36f * s), V(-0.12f + Mathf.Cos(a) * 0.21f, 0.24f + Mathf.Sin(a) * 0.21f, 0.36f * s), 0.016f, 0.014f, 10); }
                kit.Tint("7A5238").Tube(new[] { V(0.45f, 0.4f, 0.22f * s), V(0.75f, 0.46f, 0.21f * s), V(0.95f, 0.55f, 0.2f * s) }, q => 0.026f, 14).Rod(V(0.4f, 0.32f, 0.2f * s), V(0.42f, 0f, 0.2f * s), 0.03f, 0.026f, 14);
            }
            kit.Use("paint").Tint("6B4A32").Ball(V(0, 0.53f, 0), V(0.5f, 0.08f, 0.26f), default, 30, 12);
            string[] tones = { "FF8FB0", "FFD35C", "FFFFFF", "C79BFF", "FF7A5C" };
            for (int i = 0; i < 22; i++)
            {
                float a = i * 137.5f * Mathf.Deg2Rad, r = Mathf.Sqrt((i + 0.5f) / 22f);
                var root = V(Mathf.Cos(a) * r * 0.44f, 0.56f, Mathf.Sin(a) * r * 0.22f);
                var head = root + V(root.x * 0.24f, 0.2f + 0.12f * ((i * 7 % 5) / 4f), root.z * 0.5f);
                kit.Use("paint").Tint("5C9A48").Tube(new[] { root, Vector3.Lerp(root, head, 0.5f) + V(0.01f, 0, 0.01f), head }, q => 0.011f, 8);
                for (int k = 0; k < 6; k++) kit.Tint(tones[i % 5]).Ball(head + Quaternion.Euler(0, k * 60f, 0) * V(0, 0.008f, 0.042f), V(0.028f, 0.014f, 0.036f), V(-22, k * 60f, 0), 12, 7);
                kit.Tint(i % 5 == 1 ? "E8923A" : "FFE08A").Ball(head + V(0, 0.018f, 0), 0.024f, 12, 8);
            }
        }

        // ---------- 산호 꽃집 장식 ----------

        static void Coral(Kit kit, Vector3 from, float yaw, float lean, float size, string low, string high)
        {
            void Branch(Vector3 at, Quaternion way, float length, float r, int left)
            {
                var end = at + way * V(0, length, 0);
                kit.Use("paint").Tube(new[] { at, at + way * V(length * 0.06f, length * 0.5f, 0), end }, q => Mathf.Lerp(r, r * 0.72f, q), 16, (u, v) => Color.Lerp(Kit.Hex(low), Kit.Hex(high), Mathf.Clamp01((at.y - from.y + v * length) / (size * 1.15f))));
                if (left == 0) { kit.Tint(high).Ball(end, r * 0.95f, 16, 10); return; }
                foreach (int s in new[] { -1, 1 }) Branch(end, way * Quaternion.Euler(18f * s * (left % 2), 38f + left * 40f, 27f * s), length * 0.7f, r * 0.72f, left - 1);
            }
            Branch(from, Quaternion.Euler(0, yaw, 0) * Quaternion.Euler(lean, 0, 0), size * 0.42f, size * 0.075f, 3);
        }

        static void CoralVaseShape(Kit kit)
        {
            kit.Use("shell").Lathe(V(0, 0, 0), 40, new[] { Kit.P(0, 0), Kit.P(0.2f, 0), Kit.P(0.22f, 0.03f), Kit.P(0.17f, 0.08f), Kit.P(0.27f, 0.2f), Kit.P(0.31f, 0.33f), Kit.P(0.25f, 0.47f), Kit.P(0.18f, 0.55f), Kit.P(0.24f, 0.63f), Kit.P(0.21f, 0.63f), Kit.P(0.15f, 0.56f), Kit.P(0, 0.52f) }, (u, v) => { float w = (v * 3f + u * 2f) % 1f; return Color.Lerp(Kit.Hex("9FDCF2"), Kit.Hex("FFFDF4"), Mathf.SmoothStep(0f, 1f, Mathf.Abs(w - 0.5f) * 2f)); });
            kit.Use("paint").Tint("F6CE5A").Ring(V(0, 0.55f, 0), 0.18f, 0.018f, default, 40, 8);
            Coral(kit, V(0, 0.5f, 0), 20f, 4f, 0.74f, "D9486A", "FFB4C4"); Coral(kit, V(0.05f, 0.5f, 0.03f), 130f, 26f, 0.6f, "E8743A", "FFD79A"); Coral(kit, V(-0.05f, 0.5f, -0.02f), 260f, 28f, 0.56f, "7E5BD0", "DCC9FF");
            for (int i = 0; i < 5; i++) kit.Use("glow#FFF1F4").Ball(Quaternion.Euler(0, i * 72f, 0) * V(0, 0.33f, 0.31f), 0.035f, 18, 12);
        }

        static void PearlClamShape(Kit kit)
        {
            kit.Use("paint").Ball(V(0, 0, 0), V(0.62f, 0.09f, 0.56f), default, 36, 12, d => Color.Lerp(Kit.Hex("D9BF8A"), Kit.Hex("F6E8C4"), d.y));
            kit.Within(V(0, 0.27f, -0.4f), 0f, () =>
            {
                Scallop(kit, 0.84f, "E8829E", "FFF1EC");
                kit.Within(Vector3.zero, V(-56f, 0, 0), Vector3.one, () => kit.Within(Vector3.zero, V(0, 0, 180f), Vector3.one, () => Scallop(kit, 0.84f, "E8829E", "FFF1EC")));
            });
            kit.Use("paint").Tint("FFB4C4").Ball(V(0, 0.14f, 0.02f), V(0.36f, 0.09f, 0.28f), default, 32, 14);
            kit.Use("glow#FFF3F6").Ball(V(0, 0.34f, 0.05f), 0.19f, 36, 24);
            kit.Use("paint").Tint("FFFFFF").Ball(V(-0.07f, 0.43f, 0.19f), V(0.035f, 0.025f, 0.012f), V(-28, -20, 0), 12, 8);
        }

        static void StarPotShape(Kit kit)
        {
            kit.Use("shell").Tint("F2B0A0").Lathe(V(0, 0, 0), 40, new[] { Kit.P(0, 0), Kit.P(0.24f, 0), Kit.P(0.27f, 0.04f), Kit.P(0.34f, 0.36f), Kit.P(0.39f, 0.38f), Kit.P(0.39f, 0.46f), Kit.P(0.32f, 0.46f), Kit.P(0.3f, 0.4f), Kit.P(0, 0.4f) });
            // 화분에 붙은 불가사리
            kit.Within(V(0, 0.22f, 0.315f), V(8f, 0, 0), Vector3.one, () =>
            {
                for (int i = 0; i < 5; i++) { var o = Quaternion.Euler(0, 0, i * 72f); kit.Use("paint").Tube(new[] { V(0, 0, 0.012f), o * V(0, 0.09f, 0.012f), o * V(0.012f, 0.17f, -0.006f) }, q => Mathf.Lerp(0.055f, 0.018f, q), 18, (u, v) => Color.Lerp(Kit.Hex("F6893A"), Kit.Hex("FFC24A"), v)); for (int k = 1; k < 4; k++) kit.Tint("FFE9C0").Ball(o * V(0, k * 0.042f, 0.056f - k * 0.008f), 0.011f, 10, 6); }
            });
            for (int i = 0; i < 11; i++)
            {
                float a = i * 137.5f, tall = 0.42f + 0.34f * ((i * 5 % 7) / 6f), r = 0.05f + 0.2f * Mathf.Sqrt(i / 11f);
                kit.Within(Quaternion.Euler(0, a, 0) * V(0, 0.4f, r), V(0, a, 0), Vector3.one, () => Both(kit.Use("paint"), 8, 22, (u, v) => { float x = (u - 0.5f) * 2f; return V(x * 0.05f * Mathf.Sin(Mathf.PI * Mathf.Lerp(0.2f, 0.98f, v)) + 0.03f * Mathf.Sin(v * 8f + i), v * tall, 0.03f * Mathf.Sin(v * 6f + i * 2f) + v * v * 0.14f + x * x * 0.012f); }, (u, v) => Color.Lerp(Kit.Hex(i % 3 == 0 ? "2E8A7A" : "3F9A58"), Kit.Hex(i % 3 == 0 ? "8FE6D0" : "B4E67A"), v)));
            }
            for (int i = 0; i < 4; i++) kit.Use("glow#CFF3FF").Ball(Quaternion.Euler(0, i * 90f + 30f, 0) * V(0, 0.44f, 0.22f), 0.036f, 18, 12);
        }

        static void KelpArchShape(Kit kit)
        {
            Vector3 Arch(float q, float turn) { float a = q * Mathf.PI, w = q * Mathf.PI * 7f + turn; return V(Mathf.Cos(a) * 0.72f, Mathf.Sin(a) * 1.18f, 0) + V(Mathf.Cos(a) * Mathf.Cos(w), Mathf.Sin(a) * Mathf.Cos(w), Mathf.Sin(w)) * 0.055f; }
            foreach (float turn in new[] { 0f, Mathf.PI }) kit.Use("paint").Tube(Enumerable.Range(0, 81).Select(i => Arch(i / 80f, turn)).ToArray(), q => 0.05f - 0.018f * Mathf.Sin(q * Mathf.PI), 18, (u, v) => Color.Lerp(Kit.Hex(turn == 0f ? "2E7A5E" : "3F9A58"), Kit.Hex(turn == 0f ? "5CC8A0" : "9CDB6A"), Mathf.Sin(v * Mathf.PI)));
            for (int i = 0; i < 26; i++)
            {
                float q = (i + 0.5f) / 26f, a = q * Mathf.PI;
                var way = Quaternion.Euler(0, i * 137f, 0) * V(0, 0.2f, 1f) + V(Mathf.Cos(a), Mathf.Sin(a), 0) * 0.7f;
                kit.Within(Arch(q, i), Quaternion.LookRotation(way).eulerAngles, Vector3.one, () => Both(kit.Use("paint"), 8, 14, (u, v) => { float x = (u - 0.5f) * 2f; return V(x * 0.055f * Mathf.Sin(Mathf.PI * Mathf.Pow(v, 0.75f)), 0.025f * Mathf.Sin(v * 9f) - v * v * 0.05f, v * 0.3f); }, (u, v) => Color.Lerp(Kit.Hex("3F9A58"), Kit.Hex(i % 2 == 0 ? "B4E67A" : "7ADBC0"), v)));
            }
            foreach (int s in new[] { -1, 1 })
            {
                kit.Use("paint").Ball(V(0.72f * s, 0, 0), V(0.26f, 0.1f, 0.24f), default, 30, 12, d => Color.Lerp(Kit.Hex("D9BF8A"), Kit.Hex("F6E8C4"), d.y));
                kit.Within(V(0.72f * s, 0.05f, 0.19f), V(-64f, 24f * s, 0), Vector3.one, () => Scallop(kit, 0.2f, s < 0 ? "FF9DB6" : "8FD0F0", "FFFDF4"));
            }
            for (int i = 0; i < 7; i++) kit.Use("glow#DFFBFF").Ball(Arch((i + 0.6f) / 7.4f, 2f) + V(0, -0.02f, 0.07f), 0.036f, 18, 12);
        }

        // ---------- 등불 가게 장식 ----------

        static void PaperStandShape(Kit kit)
        {
            kit.Use("wood").Tint("5E4630").Drum(V(0, 0, 0), 0.34f, 0.07f, 40, 0.025f).Tube(new[] { V(-0.16f, 0.05f, 0), V(-0.21f, 0.5f, 0), V(-0.18f, 1.02f, 0), V(-0.05f, 1.27f, 0), V(0.12f, 1.29f, 0), V(0.18f, 1.2f, 0) }, q => Mathf.Lerp(0.045f, 0.022f, q), 20);
            kit.Use("paint").Tint("E9B949").Ring(V(-0.165f, 0.09f, 0), 0.05f, 0.016f, default, 28, 8);
            Moss(kit, 0.2f);
            PaperLamp(kit, V(0.18f, 0.74f, 0), "FFC03A", "5E3C26", 0.235f);
        }

        static void LampLineShape(Kit kit)
        {
            foreach (int s in new[] { -1, 1 })
            {
                kit.Use("wood").Tint("6E5238").Tube(new[] { V(0.84f * s, -0.04f, 0), V(0.86f * s, 0.6f, 0.01f), V(0.83f * s, 1.22f, 0) }, q => Mathf.Lerp(0.055f, 0.036f, q), 20);
                kit.Use("paint").Tint("E9B949").Ball(V(0.83f * s, 1.26f, 0), 0.052f, 22, 14).Ring(V(0.835f * s, 1.12f, 0), 0.042f, 0.014f, default, 26, 8);
                kit.Within(V(0.84f * s, 0, 0), 0f, () => Moss(kit, 0.2f));
            }
            Vector3 Line(float q) => V(Mathf.Lerp(-0.83f, 0.83f, q), 1.14f - 0.6f * q * (1f - q), 0);
            kit.Use("paint").Tint("4A3A2C").Tube(Enumerable.Range(0, 31).Select(i => Line(i / 30f)).ToArray(), q => 0.012f, 8);
            string[] tones = { "FF9A4A", "FFC03A", "9FE07A", "C99BFF" };
            for (int i = 0; i < 4; i++) PaperLamp(kit, Line((i + 0.6f) / 4.2f) + V(0, -0.27f, 0), tones[i], "5E3C26", 0.135f);
        }

        static void FireflyJarShape(Kit kit)
        {
            var body = new[] { Kit.P(0, 0), Kit.P(0.26f, 0), Kit.P(0.32f, 0.05f), Kit.P(0.335f, 0.18f), Kit.P(0.335f, 0.48f), Kit.P(0.29f, 0.6f), Kit.P(0.2f, 0.67f), Kit.P(0.2f, 0.76f) };
            kit.Use("glass").Lathe(V(0, 0.02f, 0), 44, body);
            kit.Within(V(0, 0.06f, 0), 0f, () => kit.Use("paint").Ball(V(0, 0, 0), V(0.29f, 0.1f, 0.29f), default, 34, 12, d => Color.Lerp(Kit.Hex("4E8A3E"), Kit.Hex("8FC95A"), d.y * 0.7f + 0.3f)));
            for (int i = 0; i < 6; i++) { float a = i * 60f + 10f, h = 0.22f + 0.05f * (i % 3); var root = Quaternion.Euler(0, a, 0) * V(0, 0.1f, 0.1f); kit.Use("paint").Tint(i % 2 == 0 ? "6FAE48" : "A8DB6A").Tube(new[] { root, root + Quaternion.Euler(0, a, 0) * V(0, h * 0.6f, 0.03f), root + Quaternion.Euler(0, a, 0) * V(0.02f, h, 0.09f) }, q => 0.014f * (1f - q) + 0.003f, 10); }
            for (int i = 0; i < 9; i++) { var at = Quaternion.Euler(0, i * 137.5f, 0) * V(0, 0.2f + 0.045f * i, 0.09f + 0.1f * ((i * 3 % 5) / 4f)); kit.Use("bright#D8FF7A").Ball(at, 0.026f + 0.008f * (i % 2), 18, 12); }
            kit.Use("wood").Tint("B98A5E").Drum(V(0, 0.74f, 0), 0.185f, 0.13f, 36, 0.03f, 0.2f);
            kit.Use("paint").Tint("D9BD86").Ring(V(0, 0.71f, 0), 0.215f, 0.022f, default, 40, 10).Ring(V(0, 0.735f, 0), 0.212f, 0.018f, default, 40, 10);
        }

        static void LotusLampShape(Kit kit)
        {
            kit.Use("paint").Ball(V(0, 0.02f, 0), V(0.52f, 0.035f, 0.52f), default, 40, 10, d => Color.Lerp(Kit.Hex("3F8A4A"), Kit.Hex("7CC46A"), 0.5f + 0.5f * Mathf.Cos(Mathf.Atan2(d.z, d.x) * 9f)));
            for (int ring = 0; ring < 3; ring++)
                for (int i = 0; i < 8; i++)
                {
                    float open = new[] { 62f, 40f, 18f }[ring], size = new[] { 0.44f, 0.38f, 0.3f }[ring];
                    kit.Within(V(0, 0.05f, 0), V(0, i * 45f + ring * 22.5f, 0), Vector3.one, () => kit.Within(V(0, 0, 0.07f), V(open - 90f, 0, 0), Vector3.one, () => Both(kit.Use("lit#FF9DC0"), 12, 14, (u, v) => { float x = (u - 0.5f) * 2f, w = Mathf.Sin(Mathf.PI * Mathf.Pow(Mathf.Lerp(0.1f, 1f, v), 1.15f)); return V(x * size * 0.34f * w, -(0.32f * v * v + 0.12f * (1f - x * x) * w) * size * 0.5f, v * size); }, (u, v) => Color.Lerp(Kit.Hex("FFF3D9"), Kit.Hex(ring == 0 ? "FF7FAE" : "FFA6C6"), v))));
                }
            kit.Use("bright#FFD35C").Ball(V(0, 0.17f, 0), V(0.085f, 0.12f, 0.085f), default, 26, 16);
        }

        // ---------- 용암 공방 장식 ----------

        static void LavaLampShape(Kit kit)
        {
            kit.Use("paint").Tint("4A3C46").Lathe(V(0, 0, 0), 40, new[] { Kit.P(0, 0), Kit.P(0.27f, 0), Kit.P(0.28f, 0.03f), Kit.P(0.2f, 0.16f), Kit.P(0.22f, 0.3f), Kit.P(0.18f, 0.31f), Kit.P(0, 0.3f) });
            kit.Tint("C98A3C").Ring(V(0, 0.3f, 0), 0.215f, 0.022f, default, 40, 10).Ring(V(0, 0.03f, 0), 0.275f, 0.018f, default, 40, 8);
            foreach (var (x, y, z, rx, ry) in new[] { (0f, 0.4f, 0f, 0.17f, 0.1f), (0.03f, 0.63f, 0.02f, 0.085f, 0.11f), (-0.05f, 0.82f, -0.02f, 0.06f, 0.065f), (0.04f, 0.97f, 0f, 0.075f, 0.06f), (-0.07f, 0.56f, 0.05f, 0.04f, 0.045f) }) kit.Use("bright#FF7A2A").Ball(V(x, y, z), V(rx, ry, rx), default, 26, 18);
            kit.Use("glass").Lathe(V(0, 0.3f, 0), 44, new[] { Kit.P(0.2f, 0), Kit.P(0.235f, 0.16f), Kit.P(0.225f, 0.4f), Kit.P(0.17f, 0.66f), Kit.P(0.12f, 0.78f) });
            kit.Use("paint").Tint("4A3C46").Lathe(V(0, 1.06f, 0), 40, new[] { Kit.P(0, 0), Kit.P(0.135f, 0), Kit.P(0.145f, 0.03f), Kit.P(0.1f, 0.14f), Kit.P(0.045f, 0.2f), Kit.P(0, 0.21f) }).Tint("C98A3C").Ring(V(0, 1.07f, 0), 0.14f, 0.016f, default, 36, 8).Ball(V(0, 1.28f, 0), 0.034f, 18, 12);
        }

        static void ObsidianSnailShape(Kit kit)
        {
            kit.Use("stone").Tint("5A4B54").Box(V(0, 0.09f, 0.02f), V(0.86f, 0.18f, 1.24f), default, 0.05f).Tint("3B313A").Box(V(0, 0.2f, 0.02f), V(0.74f, 0.08f, 1.1f), default, 0.03f);
            Func<float, float, Color> gloss = (u, v) => Color.Lerp(Kit.Hex("2A2030"), Kit.Hex("6A5478"), 0.5f + 0.5f * Mathf.Sin(u * 13f + v * 7f));
            // 몸: 바닥을 기는 발과 들어 올린 목
            kit.Use("gem#5A3E7A").Tube(new[] { V(0, 0.27f, -0.5f), V(0, 0.31f, -0.2f), V(0, 0.32f, 0.15f), V(0, 0.42f, 0.38f), V(0, 0.62f, 0.45f) }, q => Mathf.Lerp(0.03f, 0.15f, Mathf.Sin(Mathf.Min(1f, q * 1.4f) * Mathf.PI * 0.5f)) * (1f - 0.25f * q), 28, gloss);
            kit.Ball(V(0, 0.68f, 0.47f), V(0.14f, 0.13f, 0.15f), default, 28, 18, d => gloss(d.x, d.y));
            foreach (int s in new[] { -1, 1 }) { kit.Tube(new[] { V(0.05f * s, 0.76f, 0.5f), V(0.08f * s, 0.88f, 0.54f), V(0.1f * s, 0.97f, 0.56f) }, q => 0.022f, 14, gloss); kit.Use("bright#FF7A2A").Ball(V(0.1f * s, 0.99f, 0.565f), 0.036f, 20, 14); kit.Use("gem#5A3E7A"); }
            // 껍데기: 옆으로 감긴 소용돌이에 용암이 비친다
            kit.Ball(V(0, 0.62f, -0.13f), V(0.2f, 0.36f, 0.36f), default, 36, 24, d => gloss(d.y, d.z));
            foreach (int s in new[] { -1, 1 }) kit.Use("bright#FF7A2A").Tube(Enumerable.Range(0, 61).Select(i => { float q = i / 60f, a = q * Mathf.PI * 5f, r = 0.31f * q; float x = 0.2f * Mathf.Sqrt(Mathf.Max(0f, 1f - r * r / (0.36f * 0.36f))); return V((x + 0.004f) * s, 0.62f + Mathf.Sin(a) * r, -0.13f + Mathf.Cos(a) * r); }).ToArray(), q => 0.012f + 0.01f * q, 10);
        }

        static void TinyVolcanoShape(Kit kit)
        {
            Vector3 Slope(float u, float v)
            {
                float a = u * Mathf.PI * 2f, ridge = 1f + 0.09f * Mathf.Sin(a * 7f + v * 2f) * (1f - v * 0.6f) + 0.05f * Mathf.Sin(a * 13f + 2f);
                float r = Mathf.Lerp(0.6f, 0.17f, Mathf.Pow(v, 0.55f)) * ridge;
                return V(Mathf.Cos(a) * r, -0.03f + v * 0.72f + 0.03f * v * Mathf.Sin(a * 3f), Mathf.Sin(a) * r);
            }
            kit.Use("rock").Surface(72, 30, Slope, (u, v) => Color.Lerp(Kit.Hex("4A3A44"), Kit.Hex("8A6A64"), v) * (0.9f + 0.16f * Mathf.Sin(u * 44f)));
            kit.Use("paint").Tint("3A2C34").Ring(V(0, 0.69f, 0), 0.165f, 0.035f, default, 40, 10);
            kit.Use("bright#FF9A3A").Drum(V(0, 0.63f, 0), 0.155f, 0.05f, 36, 0.01f);
            // 골을 타고 흐르는 용암
            foreach (var (at, reach) in new[] { (0.06f, 0.05f), (0.33f, 0.2f), (0.58f, 0.02f), (0.8f, 0.3f) })
            {
                kit.Use("bright#FF6A20").Tube(Enumerable.Range(0, 25).Select(i => { float q = i / 24f, v = Mathf.Lerp(1f, reach, q); var p = Slope(at + 0.025f * Mathf.Sin(q * 7f), v); return p + V(p.x, 0.12f, p.z).normalized * 0.004f; }).ToArray(), q => 0.034f + 0.02f * q, 14);
                var end = Slope(at + 0.025f * Mathf.Sin(7f), reach);
                kit.Ball(end + V(0, 0.005f, 0), V(0.08f, 0.045f, 0.08f), default, 20, 12);
            }
            for (int i = 0; i < 3; i++) kit.Use("paint").Tint(i == 1 ? "F6EEE6" : "E0D2CC").Ball(V(0.05f * (i - 1), 0.86f + i * 0.13f, 0.03f * (1 - i)), V(0.1f + 0.035f * i, 0.075f + 0.02f * i, 0.1f + 0.03f * i), default, 24, 16);
        }

        static void FireBowlShape(Kit kit)
        {
            for (int i = 0; i < 3; i++)
            {
                var o = Quaternion.Euler(0, i * 120f + 60f, 0);
                kit.Use("paint").Tint("3A2C34").Tube(new[] { o * V(0, 0.46f, 0.24f), o * V(0, 0.3f, 0.33f), o * V(0, 0.1f, 0.3f), o * V(0, 0.02f, 0.38f) }, q => Mathf.Lerp(0.036f, 0.026f, q), 16);
                kit.Tint("C98A3C").Ball(o * V(0, 0.03f, 0.39f), V(0.045f, 0.035f, 0.05f), V(0, i * 120f + 60f, 0), 18, 12);
                kit.Within(o * V(0, 0.5f, 0.37f), V(-14f, i * 120f + 60f, 0), Vector3.one, () => SpiralIcon(kit, "FFB54A", 0.09f, 2f));
            }
            kit.Use("paint").Tint("4A3C46").Lathe(V(0, 0.36f, 0), 44, new[] { Kit.P(0, 0), Kit.P(0.16f, 0.01f), Kit.P(0.31f, 0.09f), Kit.P(0.38f, 0.22f), Kit.P(0.42f, 0.24f), Kit.P(0.41f, 0.28f), Kit.P(0.34f, 0.28f), Kit.P(0.28f, 0.18f), Kit.P(0, 0.14f) });
            kit.Tint("C98A3C").Ring(V(0, 0.62f, 0), 0.4f, 0.024f, default, 44, 10);
            for (int i = 0; i < 9; i++) { var at = Quaternion.Euler(0, i * 137.5f, 0) * V(0, 0.56f, 0.07f + 0.02f * i); kit.Use(i % 3 == 0 ? "bright#FF5A20" : "paint").Tint(i % 3 == 0 ? "FFFFFF" : "2A2228").Ball(at, V(0.075f, 0.055f, 0.065f), V(i * 20f, i * 50f, 0), 16, 10); }
            kit.Fire(V(0, 0.54f, 0), 0.46f, 4);
        }
    }
}
