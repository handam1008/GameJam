using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace TinyWorld
{
    public class AchievementPanel : MonoBehaviour
    {
        static readonly string[] TierNames = { "쉬움", "보통", "어려움" };

        public Text heading;
        [Tooltip("쉬움, 보통, 어려움 순서")] public Text[] tierLabels;
        [Tooltip("업적 목록과 같은 순서")] public AchievementCell[] cells;

        [Header("고른 업적")]
        public RawImage picture;
        public Text title;
        public Text help;
        public Text amount;

        int chosen;

        static GameManager Game => GameManager.Instance;

        void Awake()
        {
            chosen = System.Array.FindIndex(AchievementList.All, a => a.tier == Tier.Hard);
            for (int i = 0; i < cells.Length; i++)
            {
                int index = i;
                cells[i].hovered = () => Choose(index);
            }
        }

        void OnEnable()
        {
            var all = AchievementList.All;
            heading.text = $"업적 {all.Count(Game.Achievements.Earned)}/{all.Length}";
            for (int i = 0; i < tierLabels.Length; i++)
            {
                var group = all.Where(a => a.tier == (Tier)i).ToList();
                tierLabels[i].text = $"{TierNames[i]} {group.Count(Game.Achievements.Earned)}/{group.Count}";
            }
            for (int i = 0; i < cells.Length; i++)
            {
                cells[i].picture.texture = all[i].PictureIn(Game);
                cells[i].picture.color = Tint(all[i]);
            }
            ShowChosen();
        }

        void Update()
        {
            for (int i = 0; i < cells.Length; i++) cells[i].Move(i == chosen);
        }

        static Color Tint(Achievement achievement) => Game.Achievements.Earned(achievement) ? Color.white : Color.black;

        void Choose(int index)
        {
            if (index == chosen) return;
            chosen = index;
            Sfx.Play(Sound.Hover, 0.35f);
            ShowChosen();
        }

        void ShowChosen()
        {
            var achievement = AchievementList.All[chosen];
            bool earned = Game.Achievements.Earned(achievement);
            picture.texture = achievement.PictureIn(Game);
            picture.color = Tint(achievement);
            title.text = achievement.title;
            title.color = earned ? Palette.Gold : Palette.Cream;
            help.text = achievement.help;
            amount.text = earned || achievement.goal == 1 ? "" : $"{achievement.Progress(Game):N0} / {achievement.goal:N0}";
        }
    }
}
