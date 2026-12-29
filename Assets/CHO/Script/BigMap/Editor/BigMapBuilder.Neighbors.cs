using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using static TinyWorld.TinyWorldAssets;
using M = TinyWorld.PlaceholderModels;

namespace TinyWorld
{
    // 네 마을에 사는 달팽이들. 마을이 있는 땅에 어울리는 종류가 살고, 초록 달팽이도 몇 마리씩 섞여 산다
    static partial class BigMapBuilder
    {
        const string Plain = ""; // 초록 달팽이

        [MenuItem("TinyWorld/마을 달팽이 다시 놓기")]
        static void NeighborsOnly()
        {
            Big.Begin();
            WorldLayout.Load(AssetDatabase.LoadAssetAtPath<TextAsset>(Big.Assets + "/BigWorldMap.bytes"));
            string path = Big.Assets + "/Prefabs/Map Content.prefab";
            var content = PrefabUtility.LoadPrefabContents(path).transform;
            foreach (var (town, fill) in new (string, Action<Transform>)[] { ("이슬 초원/버섯마을", MeadowNeighbors), ("거울 바다/조개 도시", SeaNeighbors), ("안개 늪/등불마을", SwampNeighbors), ("잿불 분지/화덕마을", FireNeighbors) })
            {
                var t = content.Find(town);
                foreach (var old in t.GetComponentsInChildren<Villager>(true)) UnityEngine.Object.DestroyImmediate(old.gameObject);
                fill(t);
            }
            PrefabUtility.SaveAsPrefabAsset(content.gameObject, path);
            PrefabUtility.UnloadPrefabContents(content.gameObject);
        }

        static Vector3[] Route(Func<float, float, Vector3> at, params (float x, float z)[] stops) => stops.Select(s => at(s.x, s.z)).ToArray();

        // homes의 길마다 한 마리씩 둔다. 길은 town 기준이다. words는 종류마다 하는 말, news는 모두가 아는 마을 소식이다
        static void Neighbors(Transform town, string[] news, Dictionary<string, string[]> words, params (string who, Vector3[] route)[] homes)
        {
            for (int i = 0; i < homes.Length; i++)
            {
                var (who, route) = homes[i];
                var kind = who == Plain ? null : Species(who);
                string title = kind == null ? "초록 달팽이" : kind.displayName;
                var t = Group($"{title} {i + 1}", town, route[0], V(0, i * 137f, 0));
                var body = Group("Body", t);
                Set(kind == null ? M.Friend("Nomal") : kind.model, body, Vector3.zero, 1.2f + 0.16f * (i * 5 % 4));
                var snail = t.gameObject.AddComponent<Villager>();
                snail.title = title;
                snail.pace = Pace(who);
                snail.spark = kind == null ? Palette.Leaf : ElementChart.Color(kind.element);
                snail.stops = route;
                snail.body = body;
                snail.reach = 3f;
                // 제 이야기와 마을 소식을 번갈아 한다. 같은 종류끼리는 다른 말부터 꺼낸다
                var own = kind == null ? new string[0] : words[who];
                int turn = homes.Take(i).Count(h => h.who == who);
                snail.lines = Enumerable.Range(0, news.Length).SelectMany(k => new[] { k < own.Length ? own[(k + turn) % own.Length] : null, news[(k + i) % news.Length] }).Where(l => l != null).Select(l => $"{title}: {l}").ToArray();
            }
        }

        static float Pace(string who)
        {
            switch (who)
            {
                case "Apple": case "Slug": return 0.6f;
                case "GreatTree": return 0.5f;
                case "PingPing": return 1.3f;
                case "Surf": return 1.5f;
                default: return 0.9f;
            }
        }

        // 초원: 꽃과 풀, 버섯, 흙
        static void MeadowNeighbors(Transform town)
        {
            Vector3 At(float x, float z) => V(x, WorldLayout.Height(x, z) - town.position.y, z);
            Vector3 Plan(float x, float y) { var p = P(x, y); return At(p.x, p.y); }
            Neighbors(town, new[]
            {
                "촌장 집 옆 밭의 양배추가 다 자랐어요!", "게시판에 새 일거리가 붙었던데, 보셨어요?", "다친 달팽이는 쉼터에서 푹 재워 주세요.",
                "잡화점에서 버섯 등을 샀어요. 밤에 아주 예뻐요.", "늪의 뱃사공은 새총을 아주 잘 만든대요.", "오늘도 이슬이 반짝반짝하네요."
            }, new Dictionary<string, string[]>
            {
                ["Flower"] = new[] { "등에 핀 꽃에 벌이 놀러 왔어요. 가만히 있어 줘야 해요.", "꽃밭을 지나온 날에는 등에 꽃이 하나 더 피어요." },
                ["Grass"] = new[] { "수박 냄새 나죠? 제 껍데기예요. 먹으면 안 돼요!", "통통 두드려 보세요. 잘 익은 소리가 나요." },
                ["Apple"] = new[] { "저는 천천히 걸어요. 그래도 마을 한 바퀴는 꼭 돌아요.", "호수까지 산책 가실래요? 저녁쯤엔 닿을 거예요." },
                ["Leaf"] = new[] { "햇볕을 쬐면 등에서 새 잎이 돋아요.", "바람이 불면 온몸이 사각사각해요." },
                ["Mushroom"] = new[] { "지붕이 다 버섯이라, 여기서는 제가 집처럼 보인대요.", "비가 온 다음 날이 제일 좋아요. 쑥쑥 크거든요." },
                ["Ground"] = new[] { "이 흙길, 제가 매일 다져 놓은 거예요.", "흙 속에는 맛있는 냄새가 잔뜩 숨어 있어요." }
            },
                ("Flower", Route(At, (14f, 1.2f), (20f, -1f), (24f, 1.3f))), (Plain, Route(At, (-15f, -1.2f), (-20f, 1f), (-22.5f, -1.2f))), ("Grass", Route(At, (1f, -13f), (-1.2f, -19f), (1.2f, -23f))),
                (Plain, Route(At, (-1f, 14f), (1.2f, 21f), (-1.2f, 25f))), ("Ground", Route(At, (31f, -1f), (37f, 1.2f), (34f, -1.3f))), ("Mushroom", Route(At, (-30f, 1f), (-37f, -1f))),
                (Plain, Route(At, (1f, 33f), (-1.3f, 40f))), ("Apple", Route(At, (1.3f, -30f), (-1f, -35f))),
                ("Leaf", Route(Plan, (667f, 795.6f), (674f, 795.6f), (682f, 795.6f))), ("Apple", Route(Plan, (738f, 857f), (743f, 858.5f))),
                ("Flower", Route(At, (11.1f, 7.2f), (15.3f, 8.9f))), ("Grass", Route(At, (-8.7f, 8.1f), (-5f, 10.6f))), ("Mushroom", Route(At, (-14.1f, -17.4f), (-10.5f, -14.7f))),
                ("Ground", Route(At, (21.4f, -21.5f), (18.6f, -18f))), ("Leaf", Route(At, (26f, 32.4f), (29.7f, 35f))));
        }

        // 바다: 물가와 깊은 바닥에서 온 달팽이들
        static void SeaNeighbors(Transform town)
        {
            Vector3 Sand(float x, float z) => V(x, WorldLayout.Height(town.position.x + x, town.position.z + z) - town.position.y, z);
            Neighbors(town, new[]
            {
                "방울 안에서는 뭍에서처럼 숨을 쉴 수 있어요.", "진주 무기고의 마법봉, 적을 따라가서 터진대요!", "숨이 짧으면 숨 공방에 가 보세요.",
                "산호 꽃집에서 진주 조개를 샀어요. 비바리움이 환해졌어요.", "촌장님 소라집은 왕관이 있는 집이에요."
            }, new Dictionary<string, string[]>
            {
                ["Water"] = new[] { "방울 밖으로 나가면 몸이 둥실 떠올라요.", "제 껍데기에 귀를 대면 파도 소리가 나요." },
                ["PingPing"] = new[] { "빙글빙글 돌면서 헤엄치는 게 제 특기예요.", "어지럽지 않냐고요? 사실 조금 어지러워요." },
                ["Turban"] = new[] { "뿔은 멋으로 달았어요. 찌르지 않아요!", "조개 도시 지붕은 다 우리 친척 모양이에요." },
                ["Beach"] = new[] { "모래밭에서 여기까지 굴러왔어요.", "껍데기 속에 아직 모래가 남아 있어요. 사각사각." },
                ["DeepSea"] = new[] { "더 깊은 바닥은 깜깜해요. 저는 그게 편하지만요.", "여기는 너무 밝아서 눈이 부셔요." },
                ["Surf"] = new[] { "물살만 있으면 어디든 탈 수 있어요!", "방울 속에는 파도가 없어서 조금 심심해요." }
            },
                ("Water", Route(Sand, (0f, -6f), (1.2f, -11f), (-1f, -16f))), ("Turban", Route(Sand, (-1f, -19.5f), (1.2f, -23f))), ("PingPing", Route(Sand, (5f, -2.5f), (10f, -1.5f), (12f, 1f))),
                (Plain, Route(Sand, (-5f, -2.5f), (-10f, -1.5f), (-12.5f, 1f))), ("Beach", Route(Sand, (17f, -1f), (20f, -3.5f))), ("DeepSea", Route(Sand, (-17f, -1f), (-20f, -3.5f), (-18f, 1f))),
                (Plain, Route(Sand, (0f, 6f), (1.5f, 9.5f), (-1.5f, 10f))), ("Surf", Route(Sand, (16.3f, -16.4f), (11.9f, -17f))), ("Water", Route(Sand, (-13.7f, -15.1f), (-16.2f, -18.8f))),
                ("PingPing", Route(Sand, (8.4f, 19.4f), (12.5f, 21.3f))), ("Turban", Route(Sand, (-22.8f, 15f), (-20.2f, 18.6f))), ("Beach", Route(Sand, (19.8f, 24.7f), (23.5f, 27.3f))),
                ("DeepSea", Route(Sand, (-13.5f, -28.1f), (-17f, -25.2f))));
        }

        // 안개 늪: 축축하고 어두운 데를 좋아하는 달팽이들. 모두 판자 길 위를 다닌다
        static void SwampNeighbors(Transform town)
        {
            const float deck = 1.46f;
            Vector3 Board(float x, float z) => V(x, deck, z);
            Vector3 Slope(float x, float z) => V(x, deck + 0.37f, z); // 서쪽 집으로 오르는 좁은 길
            Vector3 Deck(float x, float y) { var p = P(x, y); return V(p.x - town.position.x, deck, p.y - town.position.z); }
            Vector3 Hub(float degrees, float r) => Deck(617.4f, 1080f) + Quaternion.Euler(0, degrees, 0) * V(0, 0, r);
            // 남쪽 다리는 가운데가 솟아 있다
            var bridge = Route(Deck, (619f, 1099f), (622.4f, 1104f), (630f, 1106.4f));
            for (int i = 0; i < bridge.Length; i++) bridge[i].y += new[] { 0.36f, 0.53f, 0.39f }[i];
            Neighbors(town, new[]
            {
                "등불 가게에서 늪 등불을 그냥 나눠 준대요.", "뱃사공이 만든 새총은 돌이 두 번이나 튀어요!", "머드 쉼터의 진흙은 껍데기에 정말 좋아요.",
                "안개가 짙을 땐 등불을 따라 걸으세요.", "촌장님이 꺼진 등불을 걱정하고 계세요."
            }, new Dictionary<string, string[]>
            {
                ["Lians"] = new[] { "안개가 낀 밤에는 다들 저를 보고 달이 떴다고 해요.", "저 커다란 달 등불 옆이 제 자리예요." },
                ["Slug"] = new[] { "껍데기가 없으니까 안개가 온몸에 닿아요. 시원해요!", "제가 지나간 자리는 미끄러우니 조심하세요." },
                ["Mushroom"] = new[] { "축축하고 어두운 게 딱 제 취향이에요.", "다리 밑에는 버섯 친구들이 잔뜩 살아요." },
                ["GreatTree"] = new[] { "거목 숲에서 이사 왔어요. 여기 나무는 발이 늘 젖어 있네요.", "등에 새가 둥지를 틀어도 괜찮아요." }
            },
                ("Lians", Route(Hub, (20f, 4f), (60f, 4f), (92f, 4f))), (Plain, Route(Hub, (215f, 4f), (260f, 4f))), ("Slug", Route(Deck, (593f, 1073.7f), (600f, 1075.8f), (606f, 1077.2f))),
                ("Mushroom", Route(Deck, (627f, 1081.3f), (634f, 1082.3f), (641f, 1083.4f))), ("Lians", Route(Deck, (627f, 1043.6f), (616.6f, 1042.4f), (606f, 1044.6f))), ("Slug", bridge),
                ("GreatTree", Route(Deck, (626f, 1065.5f), (630f, 1058.5f), (633f, 1053.2f))), ("Mushroom", Route(Slope, (-24.4f, 0.9f), (-20.6f, -1.6f))), ("Lians", Route(Board, (-13.5f, -28.1f), (-10.6f, -24.6f))),
                (Plain, Route(Board, (20.6f, 18.2f), (23.6f, 21.5f))), ("Slug", Route(Board, (22.2f, 1.3f), (25.8f, 4f))));
        }

        // 잿불 분지: 불과 용암, 데워진 흙
        static void FireNeighbors(Transform town)
        {
            Vector3 On(float x, float z) => V(x, WorldLayout.Lowest(new Vector2(town.position.x + x, town.position.z + z), 0.3f), z);
            Neighbors(town, new[]
            {
                "대장간에서 검은 날에 불이 흐르는 검을 봤어요!", "온천에 몸을 담그면 껍데기까지 노곤해져요.", "큰 화덕 촌장님이 일손을 찾고 계세요.",
                "용암 고리 가까이 가면 뜨거워요. 다리로 건너세요.", "용암 공방의 꼬마 화산, 정말 연기가 나는 것 같죠?"
            }, new Dictionary<string, string[]>
            {
                ["Fire"] = new[] { "춥다고요? 제 옆으로 오세요!", "화덕 불씨는 제가 붙였어요. 정말이에요." },
                ["Volcano"] = new[] { "가끔 등에서 연기가 나요. 놀라지 마세요.", "재채기하면 큰일 나요. 에, 에… 참았어요!" },
                ["Obsidian"] = new[] { "용암이 식으면 저처럼 반짝여요.", "껍데기가 단단해서 대장장이가 부러워해요." },
                ["Ground"] = new[] { "흙이 따뜻해서 좋아요. 화덕마을로 이사 오길 잘했어요.", "돌바닥이 따끈해서 낮잠이 솔솔 와요." }
            },
                ("Fire", Route(On, (9f, 0.5f), (8f, 4.5f), (9.5f, 3f))), ("Volcano", Route(On, (-9f, 1f), (-8.5f, 5.5f))), ("Obsidian", Route(On, (0f, 8.5f), (3.5f, 8f), (-2.5f, 8.8f))),
                (Plain, Route(On, (0.5f, -9.5f), (3.6f, -9f))), ("Fire", Route(On, (41f, -2f), (47f, -3f), (44f, -1f))), ("Ground", Route(On, (56f, -2f), (50.5f, -3f))),
                ("Obsidian", Route(On, (-41f, -2f), (-47f, -3f), (-52f, -1.6f))), ("Volcano", Route(On, (6.5f, 29f), (9f, 28f))), ("Fire", Route(On, (-0.2f, -29.3f), (3.5f, -26.8f))),
                (Plain, Route(On, (-2.2f, -42.1f), (1.6f, -39.7f))), ("Obsidian", Route(On, (33.6f, 3.4f), (32.6f, 7.8f))), ("Volcano", Route(On, (32f, -22.7f), (31.8f, -18.2f))),
                ("Fire", Route(On, (-36.4f, -15.8f), (-39.6f, -12.7f))), ("Ground", Route(On, (-14.8f, -38.8f), (-12.4f, -35f))));
        }
    }
}
