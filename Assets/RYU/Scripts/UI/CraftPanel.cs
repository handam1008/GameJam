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

        void Awake()
        {
            var database = Game.database;
            var models = new[] { database.netCover, database.netCover, database.cake, database.saddle };
            for (int i = 0; i < buttons.Length; i++)
            {
                int index = i;
                pictures[i].texture = Portraits.Of(models[i]);
                buttons[i].onClick.AddListener(() => Make(index));
            }
            pictures[(int)Craft.StrongNet].color = Palette.Gold;
        }

        void OnEnable() => Refresh();

        void Make(int index)
        {
            if (!Game.Craft((Craft)index)) return;
            Refresh();
            StartCoroutine(Ease.Tween(0.3f, t => pictures[index].transform.localScale = Vector3.one * (1f + Mathf.Sin(t * Mathf.PI) * 0.25f)));
        }

        void Refresh()
        {
            string few = ColorUtility.ToHtmlStringRGB(Color.Lerp(Palette.Danger, Palette.Cream, 0.35f));
            for (int i = 0; i < buttons.Length; i++)
            {
                var recipe = Workshop.Recipes[i];
                names[i].text = $"{recipe.name}{(recipe.makes > 1 ? $" {recipe.makes}개" : "")}\n<size=20>{recipe.help}</size>";
                costs[i].text = string.Join("   ", recipe.costs.Select(c =>
                {
                    int have = Game.Vivarium.Whole(c.mat);
                    string line = $"{Materials.Name(c.mat)} {have}/{c.count}";
                    return have < c.count ? $"<color=#{few}>{line}</color>" : line;
                }));
                counts[i].text = Game.Workshop.Count((Craft)i).ToString();
                buttons[i].interactable = Game.Workshop.CanMake((Craft)i, Game.Vivarium);
            }
        }
    }
}
