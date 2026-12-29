using System.Collections.Generic;
using UnityEngine;

namespace TinyWorld
{
    /// <summary>무기 설계도를 파는 곳. 마을마다 파는 무기가 다르다. 재료가 있으면 그 자리에서 만들 수도 있다.</summary>
    public class BlueprintShop : TownPlace
    {
        public Craft weapon = Craft.Slingshot;
        public int gold = 300;
        [TextArea] public string words;
        [TextArea, Tooltip("설계도를 산 다음에 하는 말")] public string thanks;
        [Tooltip("여기서 배도 탈 수 있으면 넣는다")] public CurrentStop ferry;

        protected override void Open()
        {
            var shop = Game.Workshop;
            var rows = new List<PlaceChoice>
            {
                new PlaceChoice
                {
                    name = $"{Workshop.Recipes[(int)weapon].name} 설계도",
                    help = "사 두면 언제든 만들 수 있습니다",
                    model = VillageGoods.Now != null ? VillageGoods.Now.blueprint : null,
                    side = () => shop.Knows(weapon) ? "가지고 있음" : GoldPrice(gold),
                    can = () => !shop.Knows(weapon) && Game.Gold >= gold,
                    pick = Buy
                },
                WeaponBench.Row(weapon)
            };
            if (ferry != null) rows.Add(new PlaceChoice { name = "배 타기", help = "다른 마을로 갑니다", pick = () => ferry.Use() });
            rows.Add(PlacePage.Close("나가기"));
            PlacePage.Open(title, () => $"{(shop.Knows(weapon) ? thanks : words)}\n<size=24>가진 골드 {Game.Gold}</size>", rows.ToArray());
        }

        void Buy()
        {
            Game.Gold -= gold;
            Game.Workshop.Learn(weapon);
            Sfx.Play(Sound.Fanfare, 0.7f, 0f);
            GameUI.Instance.Toast($"{Workshop.Recipes[(int)weapon].name} 설계도를 얻었습니다. 재료를 모아 만드세요");
            // 말과 줄의 설명이 바뀌므로 화면을 다시 채운다
            Open();
        }
    }
}
