using System.Linq;
using UnityEditor;
using UnityEngine;
using static TinyWorld.TinyWorldAssets;
using M = TinyWorld.PlaceholderModels;

namespace TinyWorld
{
    // 놀이마다 앞에 서서 말을 거는 달팽이. 놀이에 쓰는 것은 하겠다고 할 때까지 숨는다
    static partial class BigMapBuilder
    {
        // 다른 할 일은 그대로 두고 놀이 달팽이만 다시 세운다
        [MenuItem("TinyWorld/놀이 달팽이 다시 세우기")]
        static void KeepersOnly()
        {
            Big.Begin();
            WorldLayout.Load(AssetDatabase.LoadAssetAtPath<TextAsset>(Big.Assets + "/BigWorldMap.bytes"));
            string path = Big.Assets + "/Prefabs/Map Content.prefab";
            var content = PrefabUtility.LoadPrefabContents(path);
            PlayKeepers(content.transform);
            PrefabUtility.SaveAsPrefabAsset(content, path);
            PrefabUtility.UnloadPrefabContents(content);
            AssetDatabase.SaveAssets();
        }

        static void PlayKeepers(Transform content)
        {
            var acorn = content.GetComponentInChildren<AcornCatch>(true);
            acorn.props = acorn.yard.Cast<Transform>().ToArray();
            acorn.keeper = Keeper(acorn, "Apple", "도토", V(-3.1f, 0, 0.2f), 20f, 3.2f);
            Says(acorn.keeper, "도토리 받기, 해 볼래?", "그래! 도토리는 어디 안 가. 하고 싶을 때 와!",
                new[] { "안녕! 난 도토. 이 큰 나무가 간지럼을 잘 타거든.", "내가 톡 건드리면 도토리가 우수수 떨어져!" },
                new[] { "땅에 닿기 전에 몸으로 받아 줘. 금빛 도토리는 5개로 쳐 줄게!", "뾰족한 밤송이는 피해. 맞으면 3개를 잃어." },
                "왔구나! 나무가 또 간질간질하대.");

            var drum = content.GetComponentInChildren<DrumGame>(true);
            drum.props = drum.drums.Select(d => d.transform).ToArray();
            drum.keeper = Keeper(drum, "Leaf", "둥둥", V(0, 0, -6.2f), 180f, 3.2f);
            Says(drum.keeper, "버섯 북, 쳐 볼래?", "알았어. 둥둥 소리가 듣고 싶으면 또 와!",
                new[] { "둥둥! 내 이름은 둥둥이야. 여기 버섯은 소리를 낼 줄 알아.", "부끄럼이 많아서 내가 불러야만 나와." },
                new[] { "버섯이 빛나는 차례를 잘 봤다가, 똑같은 차례로 때려 줘.", "맞힐 때마다 하나씩 길어져. 틀리면 거기서 끝!" },
                "둥둥! 버섯들이 네 박자를 기다렸어.");

            var log = content.GetComponentInChildren<LogRide>(true);
            log.props = new[] { log.transform.Find("Waiting Log") };
            log.keeper = Keeper(log, "Water", "첨벙", V(-3.3f, 0, -0.6f), 50f, 3.2f);
            Says(log.keeper, "통나무 타고 내려가 볼래?", "그래, 물이 차갑긴 하지. 다음에 타자!",
                new[] { "첨벙! 난 이 강에서 제일 빠른 첨벙이야.", "통나무만 있으면 저 아래까지 눈 깜짝할 새야!" },
                new[] { "좌우로 움직여서 바위를 피하고 도토리를 모아 줘.", "나무가 가로막고 있으면 스페이스로 폴짝! 부딪히면 3개를 잃어." },
                "첨벙첨벙! 오늘 물살이 딱 좋아.");

            var leaf = content.GetComponentInChildren<LeafGlide>(true);
            leaf.keeper = Keeper(leaf, "Lians", "팔랑", V(0.05f, 0, -0.7f), -28f, 1.9f, 1f, false);
            Says(leaf.keeper, "단풍잎 타고 날아 볼래?", "괜찮아, 여긴 좀 높지? 마음먹으면 말해 줘.",
                new[] { "여기까지 올라오다니! 난 팔랑. 바람을 읽는 달팽이야.", "큰 단풍잎을 들고 뛰면 새처럼 날 수 있어." },
                new[] { "보는 쪽으로 날아가. 아래를 보면 빨리 내려가고.", "빛나는 고리를 차례로 지나가면 돼!" },
                "팔랑팔랑, 지금 바람이 아주 좋아.");

            var swim = content.GetComponentInChildren<SwimRings>(true).GetComponentInChildren<PlayHost>(true);
            swim.keeper = Keeper(swim, "Water", "뽀글", Vector3.zero, 0f, 3.4f);
            Says(swim.keeper, "물속 고리 헤엄, 해 볼래?", "뽀글… 물놀이가 하고 싶어지면 와!",
                new[] { "뽀글뽀글. 난 뽀글이야. 물속에 비밀 길을 숨겨 뒀어." },
                new[] { "부표 아래 첫 고리부터 차례로 지나가 줘.", "고리를 지나면 헤엄이 빨라지고 숨도 차올라. 누가 제일 빠른지 재 볼 거야!" },
                "뽀글! 더 빨리 헤엄칠 수 있겠어?");

            var glide = content.GetComponentInChildren<GlideRings>(true).GetComponentInChildren<PlayHost>(true);
            glide.keeper = Keeper(glide, "Wind", "휘리", Vector3.zero, 0f, 3.4f);
            Says(glide.keeper, "바람 고리, 통과해 볼래?", "휘리릭. 바람은 내일도 부니까!",
                new[] { "휘리릭! 난 휘리. 바람으로 고리를 만들 줄 알아." },
                new[] { "저 활공대에서 뛰면 보는 쪽으로 날아가.", "고리를 모두 지나면, 내려앉는 자리의 상자를 감싼 바람을 걷어 줄게." },
                "휘리릭! 고리를 다시 띄워 줄까?");
        }

        static void Says(PlayKeeper keeper, string ask, string bye, string[] first, string[] rule, params string[] again)
        {
            keeper.ask = ask; keeper.bye = bye; keeper.first = first; keeper.rule = rule; keeper.again = again;
        }

        static PlayKeeper Keeper(TownPlace place, string friend, string name, Vector3 at, float yaw, float reach, float size = 1.35f, bool ground = true)
        {
            var spot = place.transform;
            foreach (var old in spot.Cast<Transform>().Where(c => c.name == "Keeper" || c.name == "Edge" || c.name == "Watcher" && !(place is DrumGame)).ToArray()) Object.DestroyImmediate(old.gameObject);
            var t = Group("Keeper", spot, at, V(0, yaw, 0));
            // 놓인 자리가 기울어 있어도 땅에 맞춘다
            if (ground) t.position = WorldLayout.OnGround(new Vector2(t.position.x, t.position.z));
            Set(KeeperStump(), t, Vector3.zero, size / 1.35f);
            float top = 0.36f * size / 1.35f;
            var keeper = t.gameObject.AddComponent<PlayKeeper>();
            keeper.speaker = name;
            keeper.model = Group("Model", Group("Body", t, V(0, top, 0)));
            Set(friend == "Apple" ? M.AppleSnail() : M.Friend(friend), keeper.model, Vector3.zero, size);
            keeper.sprout = Group("Sprout", t, V(0, top + 2.05f * size, 0));
            Set(KeeperSprout(), keeper.sprout, Vector3.zero);
            keeper.nameTag = Group("NameTag", t, V(0, top + 1.6f * size, 0)).gameObject.AddComponent<WorldLabel>();
            keeper.nameTag.text = name;
            keeper.nameTag.size = 0.07f;
            place.point.position = t.TransformPoint(V(0, 0.4f, 1.9f * size / 1.35f));
            place.reach = reach;
            place.before = Group("Edge", t).gameObject; // 얼굴이 잘 보이게 파란 테두리를 두르지 않는다
            return keeper;
        }

        // 놀이 달팽이가 올라서는 이끼 낀 그루터기. 어디서든 놀이 자리인 줄 알아보게 모두 같다
        static GameObject KeeperStump() => Kit.Model("Play Stump", kit =>
        {
            kit.Use("paint").Lathe(V(0, -0.5f, 0), 48, new[] { Kit.P(1.3f, 0), Kit.P(1.14f, 0.34f), Kit.P(1.03f, 0.6f), Kit.P(1.02f, 0.78f), Kit.P(0.95f, 0.86f), Kit.P(0, 0.86f) },
                (u, v) => v > 0.8f ? Kit.Hex("E3BE86") : Color.Lerp(Kit.Hex("5E3D28"), Kit.Hex("9C6E48"), 0.5f + 0.5f * Mathf.Sin(u * 113f + v * 4f)));
            foreach (float r in new[] { 0.28f, 0.52f, 0.76f }) kit.Tint("B98A5E").Ring(V(0, 0.362f, 0), r, 0.018f, default, 40, 5);
            // 가장자리를 덮은 이끼와 버섯
            for (int i = 0; i < 9; i++) { float a = 150f + i * 17f, s = 0.8f + 0.35f * Mathf.Sin(i * 2.1f); kit.Tint(i % 2 == 0 ? "7FB04A" : "93C255").Ball(Quaternion.Euler(0, a, 0) * V(0, 0.3f, 0.98f), V(0.24f * s, 0.12f * s, 0.2f * s), V(0, a, 0), 14, 9); }
            foreach (var (a, s, tone) in new[] { (118f, 1f, "E8504A"), (100f, 0.7f, "F2A03C"), (-112f, 0.85f, "E8504A") })
            {
                var at = Quaternion.Euler(0, a, 0) * V(0, -0.1f, 1.28f);
                kit.Tint("F3E6C2").Rod(at, at + V(0, 0.42f * s, 0), 0.09f * s, 0.07f * s, 10).Cap(at + V(0, 0.36f * s, 0), 0.24f * s, 0.2f * s, tone, "FFE9C8", "FFF6E2", 5, 0.17f, (int)a + 200, 0.12f);
            }
        }, true);

        // 머리 위에 떠서 도는 새싹: 말을 걸면 놀 수 있다는 표시
        static GameObject KeeperSprout() => Kit.Model("Play Sprout", kit =>
        {
            kit.Use("bright#FFD65A").Ball(Vector3.zero, 0.17f, 20, 12);
            kit.Use("paint").Tint("6FA544").Tube(new[] { V(0, 0.12f, 0), V(0.02f, 0.3f, 0), V(0, 0.44f, 0) }, q => 0.04f - 0.012f * q, 9);
            foreach (int s in new[] { -1, 1 })
                Both(kit.Use("paint"), 14, 16, (u, v) =>
                {
                    float wide = 0.2f * Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Lerp(0.04f, 0.98f, v)), 0.75f);
                    return V(s * v * 0.52f, 0.42f + 0.3f * Mathf.Sin(v * 2.1f) - 0.05f * Mathf.Cos((u - 0.5f) * Mathf.PI), (u - 0.5f) * 2f * wide);
                }, (u, v) => Color.Lerp(Kit.Hex("5FA33C"), Kit.Hex("B9E07A"), v) * (Mathf.Abs(u - 0.5f) < 0.06f ? 1.15f : 1f));
        });
    }
}
