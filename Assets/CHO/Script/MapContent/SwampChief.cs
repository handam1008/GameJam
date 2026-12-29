using UnityEngine;

namespace TinyWorld
{
    /// <summary>등불마을 촌장: 물에 잠긴 사당과 꺼진 등불 세 개를 알려 주고, 사당을 열면 선물을 준다.</summary>
    public class SwampChief : TownPlace
    {
        const string Key = "등불마을 촌장";
        const string Village = "등불마을";

        SwampShrine shrine;

        // 촌장은 집 안에 있고 사당은 늪에 있어서 처음 말할 때 찾는다
        void Awake() => shrine = FindAnyObjectByType<SwampShrine>(FindObjectsInactive.Include);

        protected override void Open()
        {
            if (Game.Places[Key] > 0) PlacePage.Talk(title, new[] { "사당의 물이 빠지니 늪도 조용해졌어요. 언제든 쉬어 가세요." }, More);
            else if (SwampShrine.Open)
                PlacePage.Talk(title, new[] { "사당의 물이 빠졌다고요? 할머니의 할머니 때부터 잠겨 있던 곳인데!", "마을을 대신해서 고마워요. 이걸 받으세요." },
                    new PlaceChoice { name = "튼튼한 그물 3개와 빛가루 5개 받기", pick = Reward });
            else if (shrine.Lit == shrine.lamps.Length)
                PlacePage.Talk(title, new[] { "등불 세 개가 모두 켜졌네요! 마을 남서쪽 사당으로 가서 제단에 불을 옮겨 보세요." }, More);
            else
                PlacePage.Talk(title, new[]
                {
                    "안개 늪의 등불마을이에요. 마을 남서쪽에는 물에 잠긴 사당이 있어요.",
                    "옛날에는 등불 세 개가 사당을 지켰는데, 불이 꺼지면서 물이 차올랐대요. 그 뒤로 안개도 짙어졌고요.",
                    $"등불은 {Where()}에 있어요. 작은 등불버섯이 늘어선 길로 가면 독웅덩이를 밟지 않아요.",
                    SwampLantern.Owned ? "가진 등불로 불을 옮기면 돼요. 부탁할게요." : "먼저 옆집 등불 가게에서 등불을 받아 가세요. 부탁할게요."
                }, More);
        }

        PlaceChoice[] More => new[] { Errands.Choice(title, Village), PlacePage.Close("알겠어요") };

        // 아직 켜지 않은 등불이 있는 곳
        string Where()
        {
            string line = "";
            foreach (var lamp in shrine.lamps) if (!lamp.Lit) line += (line == "" ? "" : ", ") + lamp.title.Replace(" 등불", "");
            return line;
        }

        static void Reward()
        {
            Game.Places[Key] = 1;
            Game.Workshop.Give(Craft.StrongNet, 3);
            Game.Vivarium.Give(Mat.Glow, 5);
            Game.ClosePage();
            Sfx.Play(Sound.Birth, 0.8f, 0f);
            GameUI.Instance.Toast("튼튼한 그물 3개와 빛가루 5개를 얻었습니다");
        }
    }
}
