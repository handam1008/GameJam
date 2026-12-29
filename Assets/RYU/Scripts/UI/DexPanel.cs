using UnityEngine;
using UnityEngine.UI;

namespace TinyWorld
{
    public class DexPanel : MonoBehaviour
    {
        public Text heading;
        public Button[] cells;
        public RawImage[] portraits;
        public Image[] marks;
        public Text[] names;
        public Text[] kinds;

        [Header("고른 달팽이")]
        public DexStage stage;
        public Text unknown;
        public Text title;
        public Text home;
        public Text stats;
        public Text skill;
        public Text story;

        [Header("상성표")]
        [Tooltip("물, 불, 바람, 땅, 물, 물, 불, 얼음, 풀, 물 순서의 밑줄")] public Image[] elementMarks;

        static readonly Element[] Cycle =
        {
            Element.Water, Element.Fire, Element.Wind, Element.Earth, Element.Water,
            Element.Water, Element.Fire, Element.Ice, Element.Grass, Element.Water
        };

        int chosen;

        static GameManager Game => GameManager.Instance;

        void Awake()
        {
            ExpandList(Game.database.species.Length);
            for (int i = 0; i < cells.Length; i++)
            {
                int index = i;
                cells[i].onClick.AddListener(() => { chosen = index; Refresh(); });
            }
        }

        void ExpandList(int count)
        {
            int start = cells.Length;
            if (count <= start) return;

            var last = (RectTransform)cells[start - 1].transform;
            var content = (RectTransform)last.parent;
            float spacing = cells[start - 2].GetComponent<RectTransform>().anchoredPosition.y - last.anchoredPosition.y;
            System.Array.Resize(ref cells, count);
            System.Array.Resize(ref portraits, count);
            System.Array.Resize(ref marks, count);
            System.Array.Resize(ref names, count);
            System.Array.Resize(ref kinds, count);
            for (int i = start; i < count; i++)
            {
                var row = Instantiate(last, content);
                row.name = $"Snail{i + 1:000}";
                row.anchoredPosition = last.anchoredPosition + Vector2.down * (spacing * (i - start + 1));
                row.Find("Number").GetComponent<Text>().text = $"No.{i + 1:000}";
                cells[i] = row.GetComponent<Button>();
                portraits[i] = row.Find("Portrait").GetComponent<RawImage>();
                marks[i] = row.Find("Mark").GetComponent<Image>();
                names[i] = row.Find("Name").GetComponent<Text>();
                kinds[i] = row.Find("Kind").GetComponent<Text>();
            }
            content.sizeDelta += Vector2.up * (spacing * (count - start));
        }

        void OnEnable() => Refresh();

        void Update()
        {
            for (int i = 0; i < portraits.Length; i++)
            {
                float wave = Mathf.Sin(Time.time * 2.6f + i * 0.9f) * 0.04f;
                float hop = i == chosen ? Mathf.Abs(Mathf.Sin(Time.time * 4f)) * 7f : 0f;
                portraits[i].rectTransform.localScale = new Vector3(1f - wave, 1f + wave, 1f);
                portraits[i].rectTransform.anchoredPosition = new Vector2(portraits[i].rectTransform.anchoredPosition.x, hop);
            }
        }

        static Color Tint(SpeciesData species) => Game.Dex.Owned(species) > 0 ? Color.white : Game.Dex.Seen(species) ? Color.black : Color.clear;

        static string BreedingHint(SpeciesData species)
        {
            var parents = species.parents;
            string first = Game.database.SpeciesNamed(parents[0].name).displayName;
            string second = Game.database.SpeciesNamed(parents[1].name).displayName;
            string pair = parents[0].name == parents[1].name ? $"{first} 두 마리" : $"{first} × {second}";
            return $"교배 조합   {pair}\n비바리움에서 두 마리를 교배한 뒤 알을 부화시키세요.";
        }

        void Refresh()
        {
            var all = Game.database.species;
            heading.text = $"도감 {Game.Dex.Found}/{all.Length}";
            for (int i = 0; i < cells.Length; i++)
            {
                cells[i].gameObject.SetActive(i < all.Length);
                if (i >= all.Length) continue;
                portraits[i].texture = Portraits.Of(all[i].model);
                portraits[i].color = Tint(all[i]);
                marks[i].enabled = i == chosen;
                bool met = Game.Dex.Seen(all[i]);
                names[i].text = met ? all[i].displayName : "?";
                kinds[i].text = met ? ElementChart.Name(all[i].element) : "";
            }

            var species = all[chosen];
            bool seen = Game.Dex.Seen(species), owned = Game.Dex.Owned(species) > 0;
            stage.Show(species.model, Tint(species));
            unknown.enabled = !seen;
            title.text = seen ? species.displayName : "아직 못 본 달팽이";
            title.color = seen ? Color.Lerp(ElementChart.Color(species.element), Palette.Cream, 0.6f) : Palette.Cream;
            for (int i = 0; i < elementMarks.Length; i++) elementMarks[i].enabled = seen && Cycle[i] == species.element;
            bool canBreed = species.parents.Length == 2;
            home.text = canBreed && species.notWild ? "교배로만 획득 가능"
                : species.notWild ? species.home : species.home + "에 삽니다".Paint(Palette.Muted);
            stats.text = owned ? $"{$"체력 {species.maxHp:0}".Paint(Palette.Heal)}   {$"공격 {species.attack:0}".Paint(Palette.Danger)}   {$"빠르기 {species.moveSpeed:0.#}".Paint(Palette.Gold)}\n{"만난 수".Paint(Palette.Muted)} {Game.Dex.Owned(species)}   {"최고 레벨".Paint(Palette.Muted)} {Game.Dex.BestLevel(species)}" : "";
            skill.text = owned ? $"{$"R {species.skillName}".Paint(Palette.Gold)}\n{species.skillText}" : "";
            story.text = canBreed ? BreedingHint(species)
                : owned ? species.story : seen && !species.notWild ? "야생에서 본 적 있음"
                : Game.Dex.Found == 0 ? "숲에 빈 껍데기만 늘고 있습니다.\n남은 달팽이를 찾아 비바리움에서 돌봐 주세요." : "";
        }
    }
}
