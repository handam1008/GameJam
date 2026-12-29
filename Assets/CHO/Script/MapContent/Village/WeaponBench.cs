using System.Linq;
using UnityEngine;

namespace TinyWorld
{
    /// <summary>설계도 무기를 만들고 바꿔 드는 화면. 만들기 화면(C)과 그물 공방, 설계도를 파는 곳에서 열린다.</summary>
    public static class WeaponBench
    {
        static GameManager Game => GameManager.Instance;
        static Workshop Shop => Game.Workshop;

        /// <summary>설계도를 어디서 얻는지</summary>
        static string Where(Craft craft) => craft == Craft.Slingshot ? "등불마을 뱃사공" : craft == Craft.LavaSword ? "화덕마을 대장간" : "조개 도시 진주 무기고";

        public static void Open() => PlacePage.Open("설계도 무기",
            () => $"설계도를 얻고 재료를 모으면 여기서 만들 수 있습니다. 밖에서 X를 누르면 바꿔 듭니다.\n<size=24>지금 든 것   {Shop.HeldName}</size>",
            Workshop.Drawn.Select(Row).Append(new PlaceChoice
            {
                name = "잠자리채 들기",
                help = "달팽이를 때려 약하게 만드는 채입니다",
                model = Game.database.weapons[Shop.WeaponTier],
                side = () => Shop.Held == null ? "들고 있음" : "",
                can = () => Shop.Held != null,
                pick = () => Take(null)
            }).ToArray());

        /// <summary>무기 하나. 설계도가 없으면 얻는 곳을, 있으면 재료를, 만들었으면 들기를 보여 준다.</summary>
        public static PlaceChoice Row(Craft craft)
        {
            var recipe = Workshop.Recipes[(int)craft];
            return new PlaceChoice
            {
                name = recipe.name,
                help = Shop.Knows(craft) ? recipe.help : $"설계도가 필요합니다. {Where(craft)}에서 얻습니다",
                model = VillageGoods.Weapon(craft),
                side = () => Shop.Count(craft) > 0 ? Shop.Held == craft ? "들고 있음" : "손에 들기"
                    : Shop.Knows(craft) ? TownPlace.Price(recipe.costs) : "설계도 없음",
                can = () => Shop.Count(craft) > 0 ? Shop.Held != craft : Shop.CanMake(craft, Game.Vivarium),
                pick = () =>
                {
                    if (Shop.Count(craft) > 0) { Take(craft); return; }
                    if (!Game.Craft(craft)) return;
                    Shop.Hold(craft);
                    Sfx.Play(Sound.Fanfare, 0.7f, 0f);
                    GameUI.Instance.Toast($"{recipe.name} 완성! 밖에서 X를 누르면 채와 바꿔 듭니다");
                }
            };
        }

        static void Take(Craft? craft)
        {
            Shop.Hold(craft);
            Sfx.Play(Sound.Craft, 0.6f, 0f, 1.2f);
        }
    }
}
