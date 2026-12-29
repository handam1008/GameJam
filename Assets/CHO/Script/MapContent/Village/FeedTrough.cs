using System.Linq;
using UnityEngine;

namespace TinyWorld
{
    /// <summary>먹이통: 뽑은 양배추를 비바리움 달팽이에게 먹인다. 체력이 차고 경험치를 얻는다.</summary>
    public class FeedTrough : TownPlace
    {
        [Tooltip("양배추가 있으면 보이는 것")] public GameObject filled;

        void Update()
        {
            if (filled != null && filled.activeSelf != Cabbages.Count > 0) filled.SetActive(Cabbages.Count > 0);
        }

        protected override void Open()
        {
            var snails = Game.Vivarium.Residents.Take(3).ToArray();
            var rows = snails.Select(Row).ToList();
            if (snails.Length > 0)
                rows.Insert(0, new PlaceChoice
                {
                    name = "모두에게 하나씩 먹이기",
                    help = "비바리움에 있는 달팽이가 한 마리씩 먹습니다",
                    side = () => $"양배추 {Game.Vivarium.Residents.Count()}개",
                    can = () => Cabbages.Count >= Game.Vivarium.Residents.Count(),
                    pick = () => { foreach (var c in Game.Vivarium.Residents.ToArray()) Cabbages.Feed(c); Cheer(); }
                });
            rows.Add(PlacePage.Close("그만 먹이기"));
            PlacePage.Open(title, () => (snails.Length == 0 ? "비바리움에 달팽이가 없습니다." : Cabbages.Count == 0 ? "양배추가 없습니다. 촌장 집 옆 밭에서 뽑아 오세요."
                : $"양배추 하나에 체력이 {Cabbages.Hp * 100f:0}% 차고 경험치를 {Cabbages.Exp} 얻습니다.") + $"\n<size=24>가진 양배추 {Cabbages.Count}개</size>", rows.ToArray());
        }

        PlaceChoice Row(CreatureInstance snail) => new PlaceChoice
        {
            name = snail.Label,
            model = snail.species.model,
            side = () => $"체력 {snail.HpRatio * 100f:0}%   레벨 {snail.Level}",
            can = () => Cabbages.Count > 0,
            pick = () => { if (Cabbages.Feed(snail)) Cheer(); }
        };

        void Cheer() => Fx.Burst(point.position + Vector3.up, Palette.Heal, 14, 3f);
    }
}
