using UnityEngine;

namespace TinyWorld
{
    /// <summary>조개 도시 촌장: 깊은 구멍과 거울 신전 이야기를 하고 부탁을 하나 한다.</summary>
    public class SeaChief : TownPlace
    {
        const string Key = "조개 도시 촌장";
        const float Bottom = -52f;

        [Tooltip("깊은 구멍 한가운데")] public Vector2 hole;
        public float holeRadius = 34f;

        // 0 처음, 1 부탁을 받음, 2 바닥에 다녀옴, 3 선물을 받음
        static int Step { get => Game.Places[Key]; set => Game.Places[Key] = value; }

        void Update()
        {
            if (Step != 1 || !Game.CanControl) return;
            var at = Game.player.transform.position;
            if (at.y > Bottom || (new Vector2(at.x, at.z) - hole).sqrMagnitude > holeRadius * holeRadius) return;
            Step = 2;
            Sfx.Play(Sound.Fanfare, 0.6f, 0f);
            GameUI.Instance.Banner("깊은 구멍 바닥", "조개 도시 촌장에게 알려 주세요");
        }

        protected override void Open()
        {
            if (Step == 0)
                PlacePage.Talk(title, new[]
                {
                    "조개 도시에 잘 왔어요. 이 방울 안에는 공기가 가득해서 걸어 다녀도 괜찮아요.",
                    "도시 동쪽에는 깊은 구멍이 있어요. 바닥에서 파란 빛이 난다는데, 아무도 끝까지 가 보지 못했어요.",
                    "구멍 북쪽에는 거울 신전이 있어요. 돌기둥의 무늬를 바닥에 비친 무늬와 똑같이 맞추면 안쪽 방이 열린대요.",
                    "부탁이 하나 있어요. 깊은 구멍 바닥까지 내려가서 무엇이 있는지 보고 와 줄래요?"
                }, new PlaceChoice { name = "다녀올게요", pick = () => { Step = 1; Game.ClosePage(); GameUI.Instance.Toast("깊은 구멍 바닥까지 내려가 보세요"); } }, PlacePage.Close("다음에 할게요"));
            else if (Step == 1)
                PlacePage.Talk(title, new[] { "깊은 구멍은 도시 동쪽에 있어요. 숨이 모자라면 숨 공방에서 먼저 늘리고 가세요." });
            else if (Step == 2)
                PlacePage.Talk(title, new[] { "바닥에 빛나는 수정과 동굴이 있었다고요? 그 동굴은 산호 군도로 이어진다는 옛이야기가 있어요.", "정말 고마워요. 이걸 받으세요." },
                    new PlaceChoice { name = "튼튼한 그물 3개와 물방울구슬 5개 받기", pick = Reward });
            else PlacePage.Talk(title, new[] { Hint });
        }

        static void Reward()
        {
            Step = 3;
            Game.Workshop.Give(Craft.StrongNet, 3);
            Game.Vivarium.Give(Mat.Pearl, 5);
            Game.ClosePage();
            Sfx.Play(Sound.Birth, 0.8f, 0f);
            GameUI.Instance.Toast("튼튼한 그물 3개와 물방울구슬 5개를 얻었습니다");
        }

        static string Hint => Game.Places[MirrorPuzzle.Key] == 0 ? "거울 신전의 방은 아직 닫혀 있대요. 바닥에 비친 무늬를 잘 보세요."
            : !Game.Vivarium.Blessings.Contains(Element.Water) ? "거울 궁전에는 바다 수호신이 있어요. 궁전 안에도 공기가 차 있어서 땅에서처럼 싸울 수 있어요."
            : "바다가 조용해졌어요. 모두 덕분이에요.";
    }
}
