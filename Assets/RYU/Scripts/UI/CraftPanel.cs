using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace TinyWorld
{
    public class CraftPanel : MonoBehaviour
    {
        public Button[] buttons;
        public RawImage[] pictures;
        public Text[] names;
        public Text[] costs;
        public Text[] counts;

        static GameManager Game => GameManager.Instance;

        Craft CraftAt(int index) => index < (int)Craft.LongNet ? (Craft)index : Game.Workshop.NextWeapon ?? Craft.NetGun;

        GameObject ModelOf(Craft craft)
        {
            var database = Game.database;
            switch (craft)
            {
                case Craft.Net: case Craft.StrongNet: return database.netCover;
                case Craft.Cake: return database.cake;
                case Craft.Saddle: return database.saddle;
                default: return database.weapons[craft - Craft.LongNet + 1];
            }
        }

        string HelpOf(Craft craft)
        {
            if (craft >= Craft.LongNet && Game.Workshop.NextWeapon == null) return "무기를 모두 만들었습니다";
            if (craft >= Craft.LongNet && !Game.Workshop.WeaponOpen(Game.Vivarium)) return "수호신을 더 이기면 만들 수 있습니다";
            return Workshop.Recipes[(int)craft].help;
        }

        void Awake()
        {
            for (int i = 0; i < buttons.Length; i++)
            {
                int index = i;
                buttons[i].onClick.AddListener(() => Make(index));
            }
            pictures[(int)Craft.StrongNet].color = Palette.Gold;
        }

        void OnEnable() => Refresh();

        void Make(int index)
        {
            if (!Game.Craft(CraftAt(index))) return;
            Refresh();
            StartCoroutine(Ease.Tween(0.3f, t => pictures[index].transform.localScale = Vector3.one * (1f + Mathf.Sin(t * Mathf.PI) * 0.25f)));
        }

        void Refresh()
        {
            string few = ColorUtility.ToHtmlStringRGB(Color.Lerp(Palette.Danger, Palette.Cream, 0.35f));
            for (int i = 0; i < buttons.Length; i++)
            {
                var craft = CraftAt(i);
                var recipe = Workshop.Recipes[(int)craft];
                pictures[i].texture = Portraits.Of(ModelOf(craft));
                names[i].text = $"{recipe.name}{(recipe.makes > 1 ? $" {recipe.makes}개" : "")}\n<size=20>{HelpOf(craft)}</size>";
                costs[i].text = string.Join("   ", recipe.costs.Select(c =>
                {
                    int have = Game.Vivarium.Whole(c.mat);
                    string line = $"{Materials.Name(c.mat)} {have}/{c.count}";
                    return have < c.count ? $"<color=#{few}>{line}</color>" : line;
                }));
                counts[i].text = Game.Workshop.Count(craft).ToString();
                buttons[i].interactable = Game.Workshop.CanMake(craft, Game.Vivarium);
            }
        }
    }
}
