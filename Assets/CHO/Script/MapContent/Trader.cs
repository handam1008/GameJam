using System;
using System.Linq;
using UnityEngine;

namespace TinyWorld
{
    /// <summary>재료를 다른 재료나 비바리움 장식으로 바꿔 주는 곳. 돈은 없다.</summary>
    public class Trader : TownPlace
    {
        [Serializable]
        public class Offer
        {
            [Tooltip("비바리움 장식을 줄 때. 비우면 재료를 준다")] public PropData prop;
            public Mat mat;
            public int count = 1;
            public Cost[] costs;

            public string Name => $"{(prop != null ? prop.displayName : Materials.Name(mat))} {count}개";
            public int Have => prop != null ? Game.Vivarium.CountOf(prop) : Game.Vivarium.Whole(mat);
        }

        [TextArea] public string words;
        public Offer[] offers = new Offer[0];

        protected override void Open() => PlacePage.Open(title, () => $"{words}\n<size=24>{Bag()}</size>", offers.Select(o => new PlaceChoice
        {
            name = o.Name,
            model = o.prop != null ? o.prop.model : null,
            side = () => Price(o.costs),
            can = () => Has(o.costs),
            pick = () =>
            {
                Pay(o.costs);
                if (o.prop != null) Game.Vivarium.Give(o.prop, o.count);
                else Game.Vivarium.Give(o.mat, o.count);
            }
        }).ToArray());

        // 바꿔서 받는 것이 지금 몇 개 있는지
        string Bag() => "가진 것   " + string.Join("   ", offers.GroupBy(o => o.prop != null ? o.prop.displayName : Materials.Name(o.mat)).Select(g => $"{g.Key} {g.First().Have}"));
    }
}
