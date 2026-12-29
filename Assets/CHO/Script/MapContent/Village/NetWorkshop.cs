namespace TinyWorld
{
    /// <summary>그물 공방: 그물을 꾸러미로 엮어 주고, 설계도 무기를 만드는 작업대를 빌려준다.</summary>
    public class NetWorkshop : TownPlace
    {
        static readonly Cost[] Weave = { new Cost { mat = Mat.Fiber, count = 5 }, new Cost { mat = Mat.Wood, count = 2 } };
        const int Nets = 12, NetGold = 60, Strong = 3, StrongGold = 90;

        protected override void Open()
        {
            var shop = Game.Workshop;
            PlacePage.Open(title,
                () => $"재료를 가져오면 혼자 엮을 때보다 그물을 훨씬 많이 엮어 드려요.\n<size=24>그물 {shop.Count(Craft.Net)}   튼튼한 그물 {shop.Count(Craft.StrongNet)}   골드 {Game.Gold}</size>",
                new PlaceChoice
                {
                    name = $"그물 {Nets}개 엮기", help = "혼자 엮을 때보다 거의 두 배가 나옵니다", model = Game.database.netCover,
                    side = () => Price(Weave), can = () => Has(Weave), pick = () => { Pay(Weave); shop.Give(Craft.Net, Nets); }
                },
                new PlaceChoice { name = $"그물 {Nets}개 사기", side = () => GoldPrice(NetGold), can = () => Game.Gold >= NetGold, pick = () => Buy(Craft.Net, Nets, NetGold) },
                new PlaceChoice { name = $"튼튼한 그물 {Strong}개 사기", help = "수호신과 우두머리에게 먼저 씁니다", side = () => GoldPrice(StrongGold), can = () => Game.Gold >= StrongGold, pick = () => Buy(Craft.StrongNet, Strong, StrongGold) },
                new PlaceChoice { name = "설계도 무기 만들기", help = "작업대를 빌려 무기를 만들거나 바꿔 듭니다", model = VillageGoods.Now != null ? VillageGoods.Now.blueprint : null, pick = WeaponBench.Open },
                PlacePage.Close("나가기"));
        }

        static void Buy(Craft craft, int count, int gold)
        {
            Game.Gold -= gold;
            Game.Workshop.Give(craft, count);
            Sfx.Play(Sound.Craft, 0.7f);
        }
    }
}
