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
        public static string Price(Cost[] costs) => string.Join("   ", costs.Select(c =>
        {
            int have = Game.Vivarium.Whole(c.mat);
            string line = $"{Materials.Name(c.mat)} {have}/{c.count}";
            return have < c.count ? line.Paint(Color.Lerp(Palette.Danger, Palette.Cream, 0.35f)) : line;
        }));

        /// <summary>만들기 표의 재료값도 같은 모양으로 쓴다</summary>
        public static string Price((Mat mat, int count)[] costs) => Price(costs.Select(c => new Cost { mat = c.mat, count = c.count }).ToArray());

        /// <summary>"300골드". 모자라면 붉은 글자다</summary>
        public static string GoldPrice(int gold) => Game.Gold < gold ? $"{gold}골드".Paint(Color.Lerp(Palette.Danger, Palette.Cream, 0.35f)) : $"{gold}골드";

        protected static void Earn(int gold)
        {
            Game.Gold += gold;
            Sfx.Play(Sound.Orb, 0.7f, 0.05f, 1.1f);
        }
    }
}
