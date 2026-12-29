using System;
using System.Linq;
using UnityEngine;

namespace TinyWorld
{
    /// <summary>E를 누르면 말을 걸거나 화면이 열리는 마을의 한 곳.</summary>
    public abstract class TownPlace : Landmark
    {
        [Serializable]
        public class Cost
        {
            public Mat mat;
            public int count = 1;
        }

        protected static GameManager Game => GameManager.Instance;

        public override string Prompt => $"E {title}";

        public override bool Use()
        {
            Open();
            return true;
        }

        protected abstract void Open();

        protected static bool Has(Cost[] costs) => costs.All(c => Game.Vivarium.Whole(c.mat) >= c.count);

        protected static void Pay(Cost[] costs)
        {
            foreach (var c in costs) Game.Vivarium.Give(c.mat, -c.count);
            Sfx.Play(Sound.Craft, 0.7f);
        }

        protected static string Purse => $"골드 {Game.Gold}   모자란 재료는 골드로 채울 수 있어요";

        static int Fill(Cost[] costs) => costs.Sum(c => Mathf.Max(0, c.count - Game.Vivarium.Whole(c.mat)) * Materials.Worth(c.mat));

        protected static bool Affords(Cost[] costs) => Fill(costs) <= Game.Gold;

        protected static void Buy(Cost[] costs)
        {
            Game.Gold -= Fill(costs);
            foreach (var c in costs) Game.Vivarium.Give(c.mat, -Mathf.Min(c.count, Game.Vivarium.Whole(c.mat)));
            Sfx.Play(Sound.Craft, 0.7f);
        }

        protected static string Tag(Cost[] costs)
        {
            int gold = Fill(costs);
            if (gold == 0) return Price(costs);
            string line = $"+ 골드 {gold}";
            return $"{Price(costs)}\n{(gold > Game.Gold ? line.Paint(Color.Lerp(Palette.Danger, Palette.Cream, 0.35f)) : line.Paint(Palette.Gold))}";
        }

        /// <summary>"물방울구슬 3/5". 모자란 재료는 붉은 글자다</summary>
        protected static string Price(Cost[] costs) => string.Join("   ", costs.Select(c =>
        {
            int have = Game.Vivarium.Whole(c.mat);
            string line = $"{Materials.Name(c.mat)} {have}/{c.count}";
            return have < c.count ? line.Paint(Color.Lerp(Palette.Danger, Palette.Cream, 0.35f)) : line;
        }));
    }
}
