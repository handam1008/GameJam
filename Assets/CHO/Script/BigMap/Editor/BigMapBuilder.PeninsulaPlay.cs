using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static TinyWorld.TinyWorldAssets;

namespace TinyWorld
{
    // 잊힌 반도에서 할 일: 색 돌려주기, 채집가의 일기장, 잿빛 달팽이, 첫 유리병 세계
    static partial class BigMapBuilder
    {
        static readonly (string tone, string deep, string heart, string plant, Mat mat)[] Blooms =
        {
            ("FF6F86", "C2304E", "FFE08A", "Bloom_1/Red", Mat.Honey), ("FFB046", "D9662A", "FFF3C2", "Bloom_1/Gold", Mat.Honey), ("7CC4FF", "3A6FC8", "FFF3C2", "Bloom_2/Blue", Mat.Water),
            ("C79BFF", "7A4CC0", "FFE08A", "Bloom_2/Blue", Mat.Glow), ("8FE08A", "3F9A4A", "FFF6B0", "Fern_1/Fern", Mat.Fiber), ("FFE36A", "E0A02A", "FFFBE0", "Bloom_1/Gold", Mat.Pearl)
        };

        static void PeninsulaPlay(Transform pen)
        {
            ReturnColor(pen);
            OldJar(pen);
            Journal(pen);
        }

        // 이미 서 있는 건물과 같은 자리
        static Transform Beside(string name, Transform parent, float px, float py, float yaw, float reach, float lift)
        {
            var p = P(px, py);
            return Group(name, parent, V(p.x, WorldLayout.Lowest(p, reach) + lift, p.y), V(0, yaw, 0));
        }

        // 가까운 평평한 곳
        static Vector2 Flat(Vector2 near)
        {
            for (int i = 0; i < 400; i++)
            {
                var p = near + (Vector2)(Quaternion.Euler(0, 0, i * 137.5f) * Vector3.right) * (0.6f * Mathf.Sqrt(i));
                if (WorldLayout.CanStand(p.x, p.y) && WorldLayout.SurfaceAt(p.x, p.y) == Surface.Ground && WorldLayout.OnGround(p).y - WorldLayout.Lowest(p, 2.5f) < 0.35f) return p;
            }
            return near;
        }

        // ---------- 색 돌려주기 ----------

        static void ReturnColor(Transform pen)
        {
            var at = Beside("색 돌려주기", pen, 1012, 1122, 0f, 1.4f, 0f);
            var home = Group("놓아준 달팽이", pen, at.position).gameObject.AddComponent<FreedSnails>();
            var flower = Spot<ColorFlower>(Group("큰 꽃", at), "색이 돌아온 땅", V(0, 0.8f, 0), 6.2f);
            flower.home = home;
            flower.egg = Species("Moon");
            flower.gifts = new[]
            {
                new ColorFlower.Gift { count = 3, gifts = Costs((Mat.Honey, 8), (Mat.Water, 8)) }, new ColorFlower.Gift { count = 6, gifts = Costs((Mat.Pearl, 8), (Mat.Fiber, 12)) },
                new ColorFlower.Gift { count = 9, gifts = Costs((Mat.Glow, 12), (Mat.Honey, 12)) }
            };
            // 놓아준 달팽이가 지내는 낮은 돌집과 물그릇
            Set(Kit.Model("Freed Garden", kit =>
            {
                for (int i = 0; i < 5; i++)
                {
                    float a = 36f + i * 72f; var o = Quaternion.Euler(0, a, 0) * V(0, 0, 9.5f);
                    if (i % 2 == 0) { string c = new[] { "F58A3C", "3FA9E0", "8A6BE0" }[i / 2]; kit.Use("paint").Tint(c).Conch(o + V(0, 0.55f, 0), 0.95f, 1.5f, 2.4f, c, "FFF6E6", V(0, a, 62f), 0.25f, 0.8f, 22, 26); }
                    else kit.Use("stone").Tint("C9C2CE").Lathe(o - V(0, 0.2f, 0), 24, new[] { Kit.P(0, 0), Kit.P(0.7f, 0), Kit.P(1f, 0.5f), Kit.P(1.02f, 0.62f), Kit.P(0.84f, 0.6f), Kit.P(0.7f, 0.42f), Kit.P(0, 0.4f) }).Use("glow#8FE3FF").Drum(o + V(0, 0.28f, 0), 0.8f, 0.03f, 24, 0.01f);
                }
            }, true), at, Vector3.zero);

            var land = Group("잿빛 땅", pen, at.position).gameObject.AddComponent<PaleLand>();
            land.heart = land.transform;
            var garden = Group("돌아온 꽃", pen);
            var heart = new Vector2(at.position.x, at.position.z);
            var taken = new List<Vector2>();
            var keep = new[] { P(1086, 1112), P(900, 1137) };
            var trees = WorldLayout.Plants.Where(q => { string n = WorldLayout.PlantKinds[q.kind].Split('_')[0]; return n != "Grass" && n != "Bloom" && n != "Fern" && n != "Tuft" && (q.position - heart).magnitude < 320f; }).Select(q => q.position).ToArray();
            var dice = new System.Random(77);
            float Roll(float a, float b) => a + (b - a) * (float)dice.NextDouble();
            var list = new List<ColorBlossom>();
            for (int tries = 0; tries < 9000 && list.Count < 54; tries++)
            {
                // 가운데에 더 많이 핀다
                float a = Roll(0f, Mathf.PI * 2f), r = Mathf.Lerp(10f, 275f, Mathf.Pow(Roll(0f, 1f), 1.15f));
                var p = heart + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
                if (WorldLayout.RegionAt(p.x, p.y).key != "pen" || WorldLayout.Height(p.x, p.y) < 0.6f || WorldLayout.SurfaceAt(p.x, p.y) != Surface.Ground) continue;
                if (WorldLayout.OnGround(p).y - WorldLayout.Lowest(p, 1.5f) > 0.5f || keep.Any(k => (k - p).magnitude < 17f) || taken.Any(k => (k - p).magnitude < Mathf.Lerp(8f, 20f, r / 200f)) || trees.Any(k => (k - p).magnitude < 2.2f)) continue;
                taken.Add(p);
                var look = Blooms[list.Count % Blooms.Length];
                var t = Group("꽃 " + (list.Count + 1), garden, WorldLayout.OnGround(p), V(0, Roll(0f, 360f), 0));
                var bed = Group("Bed", t); var bloom = Group("Bloom", t);
                for (int i = 0; i < 5; i++)
                {
                    float turn = i * 72f + 20f; var o = Quaternion.Euler(0, turn, 0) * V(0, 0, 1.1f + 0.35f * (i % 3)); var w = t.TransformPoint(o);
                    FloraBuilder.Plant(i % 2 == 0 ? look.plant : i == 1 ? "Fern_1/Fern" : "Bloom_2/Red", Group("Plant", bed, V(o.x, WorldLayout.Height(w.x, w.z) - t.position.y, o.z), V(0, turn * 2f, 0)), 0.8f + 0.2f * (i % 3));
                }
                Set(Kit.Model("Return Bloom " + list.Count % Blooms.Length, kit =>
                {
                    Blossom(kit, V(0, -0.2f, 0), V(0.1f, 1.7f, 0.1f), 0.95f, look.tone, look.deep, look.heart);
                    foreach (int s in new[] { -1, 1 }) kit.Within(V(0, 0.1f, 0), 90f * s, () => Both(kit.Use("paint"), 5, 7, (u, v) => { float x = (u - 0.5f) * 2f; return V(x * 0.26f * Mathf.Sin(Mathf.PI * Mathf.Lerp(0.08f, 1f, v)), 0.55f * Mathf.Sin(v * 2.4f), 0.1f + v * 0.95f); }, (u, v) => Color.Lerp(Kit.Hex("3F8F3F"), Kit.Hex("A6DC62"), v)));
                }, false), bloom, Vector3.zero);
                var one = t.gameObject.AddComponent<ColorBlossom>();
                one.distance = r + 1.5f; one.bed = bed; one.bloom = bloom; one.color = Kit.Hex(look.tone); one.mat = look.mat;
                list.Add(one);
            }
            land.blossoms = list.ToArray();
            Debug.Log($"잊힌 반도 꽃 {list.Count}송이, 처음 {list.Count(b => b.distance < 25f)}송이");
        }

        // ---------- 첫 유리병 세계 ----------

        static void OldJar(Transform pen)
        {
            var house = Beside("첫 유리병 세계", pen, 1086, 1112, Yaw(1086, 1112, 1040, 1116), 6f, 0f);
            var t = Group("Jar", house, V(0, 0.28f, -5.6f));
            const float R = 1.75f, Low = 0.95f;
            Set(Kit.Model("First Jar", kit =>
            {
                kit.Use("stone").Tint("A79FAE").Drum(V(0, -0.2f, 0), 2.35f, 0.55f, 40, 0.1f).Tint("BDB5C2").Drum(V(0, 0.35f, 0), 2.05f, 0.4f, 40, 0.08f);
                kit.Use("wood").Tint("7B6559").Drum(V(0, 0.75f, 0), 1.9f, 0.16f, 40, 0.05f);
                // 어깨가 둥근 큰 병과 나무 뚜껑
                kit.Use("glass").Lathe(V(0, Low - 0.04f, 0), 44, new[] { Kit.P(0, 0), Kit.P(R - 0.12f, 0), Kit.P(R, 0.14f), Kit.P(R, 2.5f), Kit.P(R * 0.92f, 2.95f), Kit.P(R * 0.66f, 3.25f), Kit.P(R * 0.62f, 3.5f) });
                kit.Use("wood").Tint("9A8374").Drum(V(0, Low + 3.44f, 0), R * 0.72f, 0.34f, 32, 0.07f).Tint("7B6559").Drum(V(0, Low + 3.78f, 0), R * 0.52f, 0.14f, 28, 0.05f);
                kit.Use("paint").Tint("D8B25A").Ring(V(0, Low + 3.3f, 0), R * 0.68f, 0.06f, default, 40, 7).Conch(V(0, Low + 3.9f, 0), 0.4f, 0.62f, 2.4f, "D8B25A", "FFF0C0", default, 0.25f, 0.8f, 20, 22);
                // 받침을 감고 오르는 마른 덩굴
                for (int k = 0; k < 3; k++) { float from = k * 120f; kit.Use("paint").Tint("7E7668").Tube(Enumerable.Range(0, 18).Select(i => Quaternion.Euler(0, from + i * 7f, 0) * V(0, i * 0.12f - 0.1f, i < 6 ? 2.42f - i * 0.1f : R + 0.08f)).ToArray(), q => Mathf.Lerp(0.07f, 0.025f, q), 6); }
            }, true), t, Vector3.zero);

            Transform Thing(string name, System.Action<Kit> build, System.Action<Transform> more = null)
            {
                var g = Group(name, t, V(0, Low, 0));
                Set(Kit.Model("First Jar " + name, build, false), g, Vector3.zero);
                more?.Invoke(g);
                return g;
            }
            Vector3 In(float a, float r, float y) => Quaternion.Euler(0, a, 0) * V(0, y, r);
            var jar = Spot<FirstJar>(t, "첫 유리병 세계", V(0, 0.4f, 3.1f), 2.6f);
            jar.opening = "먼지 쌓인 커다란 유리병이에요. 뚜껑 밑에 '첫 번째 세계'라고 새겨져 있어요.\n안에는 마른 흙 자국만 남았어요. 다시 채워 볼 수 있을 것 같아요.";
            jar.stages = new[]
            {
                new FirstJar.Stage
                {
                    name = "흙 깔기", costs = Costs((Mat.Soil, 10)), story = "이 병을 만든 채집가는 군소에게 쫓기던 달팽이 한 마리를 여기에 숨겨 주었대요.\n그게 맨 처음 만들어진 유리병 세계예요.",
                    thing = Thing("Soil", kit => { kit.Use("paint").Lathe(Vector3.zero, 36, new[] { Kit.P(1.62f, 0), Kit.P(1.62f, 0.34f), Kit.P(1.2f, 0.46f), Kit.P(0.7f, 0.6f), Kit.P(0, 0.66f) }, (u, v) => v < 0.35f ? Kit.Hex("6E4A34") : Color.Lerp(Kit.Hex("6FA544"), Kit.Hex("96C85A"), v)); for (int i = 0; i < 7; i++) kit.Use("rock").Tint("B4ACA0").Ball(In(i * 51f, 1.25f, 0.44f), V(0.16f, 0.12f, 0.14f), default, 8, 6); })
                },
                new FirstJar.Stage
                {
                    name = "물 붓기", costs = Costs((Mat.Water, 8)), story = "군소가 바다에서 올라와 달팽이들을 몰아냈어요.\n반도에는 빈 껍데기만 늘었고, 땅도 그때부터 색을 잃었어요.",
                    thing = Thing("Pond", kit => { kit.Use("glow#6FD0EC").Lathe(In(30f, 0.85f, 0.47f), 26, new[] { Kit.P(0.62f, 0), Kit.P(0.6f, 0.07f), Kit.P(0, 0.08f) }); kit.Use("rock").Tint("C2BAAE"); for (int i = 0; i < 12; i++) kit.Ball(In(30f, 0.85f, 0.5f) + In(i * 30f, 0.64f, 0), V(0.11f, 0.08f, 0.11f), default, 8, 6); })
                },
                new FirstJar.Stage
                {
                    name = "풀과 나무 심기", costs = Costs((Mat.Fiber, 8), (Mat.Wood, 6)), story = "마지막까지 버틴 건 왕달팽이였어요.\n작은 달팽이들을 껍데기 뒤에 숨기고 혼자서 군소를 막았대요.",
                    thing = Thing("Trees", kit => { for (int i = 0; i < 6; i++) { var at = In(110f + i * 38f, 1.1f, 0.4f); float r = 0.15f + 0.04f * (i % 3); kit.Use("paint").Tint("F3E6C2").Rod(at, at + V(0, r * 1.7f, 0), r * 0.3f, r * 0.22f, 8).Cap(at + V(0, r * 1.6f, 0), r, r * 0.8f, i % 2 == 0 ? "E8504A" : "F2A03C", "F3E3C2", "FFF6E2", 5, 0.17f, i, 0.12f); } }, g =>
                    {
                        foreach (var (n, a, r, s) in new[] { ("Oak_1/Lime", 190f, 0.75f, 0.17f), ("Oak_3/Pink", 285f, 0.95f, 0.13f), ("Fern_1/Fern", 120f, 0.7f, 0.42f), ("Fern_1/Fern", 340f, 1.1f, 0.4f), ("Bloom_1/Gold", 80f, 1.25f, 0.4f), ("Bloom_2/Blue", 235f, 1.25f, 0.4f) }) FloraBuilder.Plant(n, Group("Plant", g, In(a, r, 0.42f), V(0, a, 0)), s);
                    })
                },
                new FirstJar.Stage
                {
                    name = "빛 넣기", costs = Costs((Mat.Glow, 5)), story = "왕달팽이가 떠난 뒤, 갈 곳 없던 여우가 남은 껍데기를 지붕 삼아 살게 됐어요.\n고마운 마음에 그 여우는 지금도 남은 달팽이를 돌봐요.",
                    thing = Thing("Light", kit =>
                    {
                        // 왕달팽이의 껍데기로 만든 작은 집
                        var at = In(150f, 0.35f, 0.62f);
                        kit.Use("paint").Tint("E8A24A").Conch(at + V(0, 0.32f, 0), 0.44f, 0.72f, 2.5f, "E8A24A", "FFF0D0", V(0, 0, 14f), 0.25f, 0.8f, 24, 26).Tint("7A4E30").Drum(at + V(0, -0.1f, 0.36f), 0.13f, 0.3f, 14, 0.02f);
                        kit.Use("glow#FFD66A").Ball(at + V(0.2f, 0.2f, 0.38f), 0.05f, 8, 6);
                        for (int i = 0; i < 9; i++) kit.Use("glow#FFE79A").Ball(In(i * 40f, 0.55f + 0.32f * (i % 3), 1.7f + 0.24f * (i * 5 % 4)), 0.055f, 8, 6);
                    }, g => Lamp(g, V(0, 1.8f, 0), Big.Hex("FFE08A"), 7f, 9f))
                },
                new FirstJar.Stage
                {
                    name = "꿀 떨어뜨리기", costs = Costs((Mat.Honey, 6)), story = "채집가는 이 병을 여우에게 맡기고 떠났어요. 이제 돌볼 차례가 당신에게 왔어요.",
                    thing = Thing("Snails", kit => { }, g =>
                    {
                        foreach (var (n, a, r, s) in new[] { ("Flower", 20f, 1.45f, 0.24f), ("Water", 300f, 0.7f, 0.2f), ("Nomal", 75f, 0.75f, 0.2f) }) Watcher(g, n, In(a, r, 0.46f), a + 70f, s);
                        Sparks(g, V(0, 1.6f, 0), V(2f, 2f, 2f), Kit.Hex("FFF0A8"), 5f, 0.07f, 0.12f, 4f);
                    })
                }
            };
            jar.egg = Species("Flower");
            var glow = Group("Glow", t); Lamp(glow, V(0, 3.2f, 1.6f), Big.Hex("FFF0B8"), 13f, 12f); Sparks(glow, V(0, 2.6f, 0), V(6f, 5f, 6f), Kit.Hex("FFE79A"), 14f, 0.16f, 0.3f, 5f);
            jar.glow = glow.gameObject;
            jar.before = Group("Edge", t).gameObject;
        }

        // ---------- 채집가의 일기장 ----------

        static void Journal(Transform pen)
        {
            var places = pen.root.GetComponentsInChildren<Landmark>(true);
            Landmark Find(string title, bool hide = false)
            {
                var found = places.FirstOrDefault(l => l.title == title);
                if (found == null) { Debug.LogError("일기장에 적을 곳이 없다: " + title); return null; }
                if (hide) found.onMap = false;
                return found;
            }
            var sheets = new[]
            {
                (words: "거울 바다 신전에는 돌아가는 기둥이 셋 있다. 빛을 가운데로 모았더니 닫힌 문이 열렸다.", place: Find("거울 방"), torn: false),
                (words: "산호 군도의 큰 조개는 혼자서는 입을 열지 않는다. 둘레의 조개를 먼저 비워야 했다.", place: Find("큰 진주조개", true), torn: true),
                (words: "안개 늪에는 지붕만 물 위로 나온 사당이 있다. 등불을 모두 켠 날, 안쪽 방에 들어갈 수 있었다.", place: Find("사당 안쪽 방"), torn: false),
                (words: "서쪽 끝 작은 섬에 상자를 묻어 두었다. 배가 없으면 헤엄쳐서라도 가 볼 만하다.", place: Find("서쪽 섬 보물", true), torn: true),
                (words: "산호 군도 아래에는 두 바다를 잇는 동굴이 있다. 숨을 크게 들이쉬고 들어갈 것.", place: Find("산호 군도 바다 동굴"), torn: false),
                (words: "거목 숲에는 밟으면 튀어 오르는 버섯이 있다. 가장 높은 갓 위에 내 짐을 두고 왔다.", place: Find("거인 버섯 꼭대기 보물", true), torn: true),
                (words: "속이 빈 그루터기에서 낙엽이 솟구친다. 몸을 맡겼더니 전망대까지 올라갔다.", place: Find("그루터기 전망대 보물", true), torn: true),
                (words: "거울 바다에서 가장 깊은 구멍을 찾았다. 바닥에 닿으니 다른 곳으로 이어져 있었다.", place: Find("깊은 구멍 바닥"), torn: false),
                (words: "숲에서 가장 큰 나무를 끝까지 올랐다. 꼭대기에서 보면 온 세상이 병 속처럼 작다.", place: Find("거목 꼭대기 보물", true), torn: true),
                (words: "거울 바다의 청자고둥은 물방울구슬을 품고 산다. 조심할 것. 쏘이면 아주 아프다.", place: Find("물방울구슬"), torn: true)
            };

            var cabin = Beside("채집가의 일기장", pen, 900, 1137, Yaw(900, 1137, 915, 1129), 4f, -0.03f);
            var stand = Group("Book", cabin, V(-2.75f, 0.3f, 5.15f));
            Set(Kit.Model("Journal Stand", kit =>
            {
                kit.Use("wood").Tint("6E564A").Rod(V(0, 0, 0), V(0, 0.95f, -0.05f), 0.1f, 0.08f, 9).Drum(Vector3.zero, 0.36f, 0.08f, 20, 0.03f);
                kit.Within(V(0, 1.02f, 0), V(24f, 0, 0), Vector3.one, () =>
                {
                    kit.Use("wood").Tint("8C7568").Box(Vector3.zero, V(1.25f, 0.07f, 0.86f), default, 0.03f).Tint("6E564A").Box(V(0, 0.07f, 0.42f), V(1.2f, 0.09f, 0.06f), default, 0.02f);
                    kit.Use("paint").Tint("8E3A32").Box(V(0, 0.06f, 0), V(1.12f, 0.05f, 0.76f), default, 0.02f);
                    // 가운데가 접힌 두 쪽
                    foreach (int s in new[] { -1, 1 }) kit.Use("paint").Surface(9, 3, (u, v) => V(s * u * 0.53f, 0.1f + 0.1f * Mathf.Sin(Mathf.PI * Mathf.Pow(u, 0.6f)) * (1f - 0.4f * u), (v - 0.5f) * 0.68f), (u, v) => Color.Lerp(Kit.Hex("E2D2A8"), Kit.Hex("FFF6DE"), Mathf.Clamp01(u * 4f)), false, false, s);
                    // 왼쪽에는 달팽이 그림, 오른쪽에는 글줄
                    for (int i = 0; i < 6; i++) kit.Use("paint").Tint("6E5A48").Box(V(0.28f, 0.205f - i * 0.0005f, -0.22f + i * 0.085f), V(i % 3 == 2 ? 0.2f : 0.32f, 0.008f, 0.014f), V(0, 0, -6f), 0.002f);
                    kit.Tint("C0563C").Tube(Enumerable.Range(0, 30).Select(i => { float a = i * 0.42f, r = 0.15f - i * 0.0048f; return V(-0.27f + Mathf.Cos(a) * r, 0.212f, Mathf.Sin(a) * r); }).ToArray(), q => 0.011f, 5);
                    kit.Tint("D8433A").Box(V(0.04f, 0.13f, 0.44f), V(0.06f, 0.012f, 0.34f), V(30f, 0, 0), 0.004f);
                });
                // 깃펜과 촛불
                kit.Use("wood").Tint("4E3C34").Drum(V(0.72f, 1.02f, -0.2f), 0.08f, 0.12f, 12, 0.02f); kit.Use("paint").Tint("F4F0E4").Tube(new[] { V(0.72f, 1.1f, -0.2f), V(0.78f, 1.4f, -0.26f), V(0.95f, 1.66f, -0.36f) }, q => 0.012f + 0.045f * Mathf.Sin(q * Mathf.PI), 6);
                kit.Use("wood").Tint("6E564A").Rod(V(0.72f, 0.9f, -0.2f), V(0.4f, 0.98f, -0.12f), 0.035f, 0.035f, 6);
                kit.Use("paint").Tint("FFF3D8").Rod(V(-0.74f, 0.96f, -0.18f), V(-0.74f, 1.26f, -0.18f), 0.07f, 0.065f, 10); kit.Use("wood").Tint("6E564A").Rod(V(-0.74f, 0.94f, -0.18f), V(-0.4f, 0.98f, -0.12f), 0.035f, 0.035f, 6); kit.Use("glow#FFC860").Ball(V(-0.74f, 1.35f, -0.18f), V(0.045f, 0.09f, 0.045f), default, 10, 8);
            }, false, p => Lamp(p, V(-0.6f, 1.7f, 0.3f), Big.Hex("FFC860"), 5f, 6f)), stand, Vector3.zero, 1.15f);
            Box(stand, V(0, 0.7f, 0), V(1.2f, 1.5f, 0.8f));
            var diary = Spot<Diary>(stand, "채집가의 일기장", V(0, 0.3f, 1.4f), 2.6f);
            diary.sheets = sheets.Select(s => new Diary.Sheet { words = s.words, place = s.place, torn = s.torn }).ToArray();

            // 찢어진 장: 석상, 둥지, 우두머리 터, 온실 뒤, 전망탑, 남쪽 물가
            var spots = new[] { new Vector2(200f, -276f), new Vector2(290f, -354f), new Vector2(176f, -352f), new Vector2(462f, -344f), new Vector2(487f, -296f), new Vector2(520f, -372f) };
            var paper = Kit.Model("Torn Page", kit =>
            {
                Both(kit.Use("paint"), 10, 8, (u, v) => V((u - 0.5f) * 0.72f, 0.05f * Mathf.Sin(u * 5f) + 0.03f * Mathf.Sin(v * 7f), (v - 0.5f) * (0.94f + 0.05f * Mathf.Sin(u * 23f) + 0.03f * Mathf.Sin(u * 51f))), (u, v) => Color.Lerp(Kit.Hex("E8D7A8"), Kit.Hex("FFF8E2"), Mathf.Clamp01(3f * Mathf.Min(u, 1f - u) + 0.3f)));
                foreach (float y in new[] { 0.012f, -0.012f }) for (int i = 0; i < 6; i++) { float z = -0.3f + i * 0.11f; kit.Use("paint").Tint("6E5A48").Tube(Enumerable.Range(0, 7).Select(k => { float u = 0.16f + k * (i % 3 == 2 ? 0.07f : 0.11f); return V((u - 0.5f) * 0.72f, 0.05f * Mathf.Sin(u * 5f) + 0.03f * Mathf.Sin((z + 0.5f) * 7f) + y, z); }).ToArray(), q => 0.009f, 4); }
            }, false);
            int n = 0;
            for (int i = 0; i < sheets.Length; i++)
            {
                if (!sheets[i].torn) continue;
                var t = Group("찢어진 일기 " + (n + 1), pen, WorldLayout.OnGround(Flat(spots[n++])));
                var page = t.gameObject.AddComponent<DiaryPage>();
                page.number = i;
                page.sheet = Group("Sheet", t, V(0, 0.95f, 0));
                Set(paper, page.sheet, Vector3.zero, 1.15f);
                Lamp(t, V(0, 1.4f, 0), Big.Hex("FFE9B0"), 6f, 6f);
                Sparks(t, V(0, 1.2f, 0), V(1.6f, 2f, 1.6f), Kit.Hex("FFF0B8"), 7f, 0.14f, 0.5f, 2.6f);
            }
        }
    }
}
