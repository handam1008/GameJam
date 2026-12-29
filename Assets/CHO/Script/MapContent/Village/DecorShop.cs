using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace TinyWorld
{
    /// <summary>골드로 비바리움 장식을 파는 가게. 무엇을 파는지는 VillageGoods의 선반에 적혀 있다.</summary>
    public class DecorShop : TownPlace
    {
        const int Rows = 5;
        const int Bundle = 5;

        // 재료 하나의 값(골드). Mat과 같은 차례다
        static readonly int[] Worth = { 1, 1, 2, 1, 6, 2, 3, 8, 8 };
        const int CabbageWorth = 5;

        [Tooltip("VillageGoods 선반 이름")] public string shelf;
        [TextArea] public string words;
        [Tooltip("재료를 골드로 사 준다")] public bool buys;
        [Tooltip("늪 등불을 그냥 준다")] public bool givesLantern;

        VillageGoods.Shelf Shelf => VillageGoods.Of(shelf);

        protected override void Open() => Show(0);

        void Show(int from)
        {
            var goods = Shelf;
            int count = goods == null ? 0 : goods.props.Length;
            var rows = new List<PlaceChoice>();
            if (givesLantern && !SwampLantern.Owned) rows.Add(new PlaceChoice { name = "늪 등불 받기", help = "안개 늪에서 두 배 멀리 보입니다. 꺼진 등불에 불도 옮깁니다", side = () => SwampLantern.Owned ? "받았습니다" : "그냥 드려요", can = () => !SwampLantern.Owned, pick = TakeLantern });
            int room = Rows - rows.Count - (buys ? 1 : 0);
            bool pages = count > room;
            if (pages) room--;
            for (int i = from; i < Mathf.Min(count, from + room); i++) rows.Add(Item(goods.props[i], goods.prices[i]));
            int next = from + room >= count ? 0 : from + room;
            if (pages) rows.Add(new PlaceChoice { name = "다른 물건 보기", side = () => $"{from / room + 1}/{Mathf.CeilToInt(count / (float)room)}", pick = () => Show(next) });
            if (buys) rows.Add(new PlaceChoice { name = "모은 재료 팔기", help = "재료와 양배추를 골드로 바꿉니다", pick = () => Sell(0) });
            if (rows.Count == 0) rows.Add(PlacePage.Close("다음에 올게요"));
            string say = count == 0 ? "아직 물건이 들어오지 않았어요. 조금만 기다려 주세요." : words;
            PlacePage.Open(title, () => $"{say}\n<size=24>가진 골드 {Game.Gold}</size>", rows.ToArray());
        }

        static PlaceChoice Item(PropData prop, int price) => new PlaceChoice
        {
            name = prop.displayName,
            help = $"{ElementChart.Name(prop.element)} 달팽이가 {prop.bonus * 100f:0}% 강해지는 비바리움 장식",
            model = prop.model,
            side = () => $"가진 것 {Game.Vivarium.CountOf(prop)}   {GoldPrice(price)}",
            can = () => Game.Gold >= price,
            pick = () =>
            {
                Game.Gold -= price;
                Game.Vivarium.Give(prop, 1);
                Sfx.Play(Sound.Craft, 0.7f);
                GameUI.Instance.Toast($"{prop.displayName} 구입. Tab 비바리움에서 놓으세요");
            }
        };

        void Sell(int page)
        {
            const int room = Rows - 2;
            var sales = new List<PlaceChoice> { Sale("양배추", () => Cabbages.Count, () => Cabbages.Count -= Bundle, Bundle * CabbageWorth) };
            foreach (var mat in Enumerable.Range(0, Materials.Count).Select(i => (Mat)i).OrderByDescending(m => Worth[(int)m]))
                sales.Add(Sale(Materials.Name(mat), () => Game.Vivarium.Whole(mat), () => Game.Vivarium.Give(mat, -Bundle), Bundle * Worth[(int)mat]));
            int pages = Mathf.CeilToInt(sales.Count / (float)room);
            var rows = sales.Skip(page * room).Take(room).ToList();
            rows.Add(new PlaceChoice { name = "다른 재료 보기", side = () => $"{page + 1}/{pages}", pick = () => Sell((page + 1) % pages) });
            rows.Add(new PlaceChoice { name = "돌아가기", pick = () => Show(0) });
            PlacePage.Open(title, () => $"{Bundle}개씩 묶어서 살게요.\n<size=24>가진 골드 {Game.Gold}</size>", rows.ToArray());
        }

        static PlaceChoice Sale(string name, Func<int> have, Action take, int gold) => new PlaceChoice
        {
            name = $"{name} {Bundle}개",
            side = () => $"가진 것 {have()}   +{gold}골드",
            can = () => have() >= Bundle,
            pick = () => { take(); Earn(gold); }
        };

        static void TakeLantern()
        {
            SwampLantern.Owned = true;
            Sfx.Play(Sound.Birth, 0.8f, 0f);
            GameUI.Instance.Toast("늪 등불을 얻었습니다. 늪에서 두 배 멀리 보입니다");
        }
    }
}
