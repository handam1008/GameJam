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

        [Header("고른 달팽이")]
        public RawImage portrait;
        public Text title;
        public Text home;
        public Text stats;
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
            for (int i = 0; i < cells.Length; i++)
            {
                int index = i;
                cells[i].onClick.AddListener(() => { chosen = index; Refresh(); });
            }
        }

        void OnEnable() => Refresh();

        static Color Tint(SpeciesData species) => Game.Dex.Owned(species) > 0 ? Color.white : Game.Dex.Seen(species) ? new Color(0.35f, 0.33f, 0.42f) : Color.black.Alpha(0.75f);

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
            }

            var species = all[chosen];
            bool seen = Game.Dex.Seen(species), owned = Game.Dex.Owned(species) > 0;
            portrait.texture = Portraits.Of(species.model);
            portrait.color = Tint(species);
            title.text = seen ? species.displayName : "아직 못 본 달팽이";
            title.color = seen ? Color.Lerp(ElementChart.Color(species.element), Palette.Cream, 0.6f) : Palette.Cream;
            for (int i = 0; i < elementMarks.Length; i++) elementMarks[i].enabled = seen && Cycle[i] == species.element;
            home.text = $"{species.home}에 삽니다";
            stats.text = owned ? $"체력 {species.maxHp:0}   공격 {species.attack:0}   빠르기 {species.moveSpeed:0.#}\n만난 수 {Game.Dex.Owned(species)}   최고 레벨 {Game.Dex.BestLevel(species)}" : "";
            story.text = owned ? $"R {species.skillName}: {species.skillText}\n\n{species.story}" : seen ? "잡으면 더 알 수 있습니다"
                : Game.Dex.Found == 0 ? "숲에 빈 껍데기만 늘고 있습니다.\n남은 달팽이를 찾아 비바리움에서 돌봐 주세요." : "";
        }
    }
}
