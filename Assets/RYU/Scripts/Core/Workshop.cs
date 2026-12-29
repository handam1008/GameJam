using System;

namespace TinyWorld
{
    public enum Craft { Net, StrongNet, Cake, Saddle }

    public class Workshop : ISupplies
    {
        public class Recipe
        {
            public string name, help;
            public int makes = 1, limit = 99;
            public (Mat mat, int count)[] costs;
        }

        public static readonly Recipe[] Recipes =
        {
            new Recipe { name = "그물", help = "달팽이를 한 번 잡을 때 하나씩 씁니다", makes = 3, costs = new[] { (Mat.Fiber, 2), (Mat.Wood, 1) } },
            new Recipe { name = "튼튼한 그물", help = "더 잘 잡힙니다. 수호신과 우두머리에게 먼저 씁니다", costs = new[] { (Mat.Fiber, 3), (Mat.Pearl, 1) } },
            new Recipe { name = "꿀떡", help = "G로 먹으면 체력이 절반 찹니다", costs = new[] { (Mat.Honey, 1), (Mat.Fiber, 1) } },
            new Recipe { name = "달팽이 안장", help = "꺼낸 달팽이 옆에서 F로 탑니다", limit = 1, costs = new[] { (Mat.Wood, 5), (Mat.Fiber, 5), (Mat.Honey, 2) } },
        };

        readonly int[] have = new int[Recipes.Length];

        public int Count(Craft craft) => have[(int)craft];
        public bool AnyNet => Count(Craft.Net) + Count(Craft.StrongNet) > 0;
        public void Give(Craft craft, int count) => have[(int)craft] += count;
        public void Save(SaveData data) => data.crafts = (int[])have.Clone();
        public void Load(SaveData data) => Array.Copy(data.crafts, have, Math.Min(data.crafts.Length, have.Length));

        public bool CanMake(Craft craft, Vivarium store)
        {
            var recipe = Recipes[(int)craft];
            return Count(craft) < recipe.limit && Array.TrueForAll(recipe.costs, c => store.Whole(c.mat) >= c.count);
        }

        public bool Make(Craft craft, Vivarium store)
        {
            if (!CanMake(craft, store)) return false;
            foreach (var (mat, count) in Recipes[(int)craft].costs) store.Give(mat, -count);
            Give(craft, Recipes[(int)craft].makes);
            return true;
        }

        public bool Use(Craft craft)
        {
            if (Count(craft) == 0) return false;
            have[(int)craft]--;
            return true;
        }

        public bool StrongNetFor(Rank rank) =>
            Count(Craft.StrongNet) > 0 && (rank != Rank.Normal || Count(Craft.Net) == 0);
    }
}
