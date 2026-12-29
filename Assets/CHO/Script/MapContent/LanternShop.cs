namespace TinyWorld
{
    /// <summary>등불 가게: 늪 안개 속에서 멀리 보이는 등불을 준다.</summary>
    public class LanternShop : TownPlace
    {
        protected override void Open()
        {
            if (SwampLantern.Owned)
                PlacePage.Talk(title, new[] { "등불이 잘 타고 있네요. 늪에 오면 저절로 켜져서 두 배 멀리 보일 거예요." });
            else
                PlacePage.Talk(title, new[]
                {
                    "늪 안개는 아주 짙어요. 길을 잃지 않으려면 등불이 꼭 있어야 해요.",
                    "이 등불을 들고 있으면 두 배 멀리 보여요. 꺼진 등불에 불을 옮길 수도 있고요. 그냥 줄게요!"
                }, new PlaceChoice { name = "등불 받기", pick = Take });
        }

        static void Take()
        {
            SwampLantern.Owned = true;
            Game.ClosePage();
            Fx.LevelUp(Game.player.transform.position, 1.6f);
            Sfx.Play(Sound.Birth, 0.8f, 0f);
            GameUI.Instance.Toast("늪 등불을 얻었습니다. 늪에서 두 배 멀리 보입니다");
        }
    }
}
