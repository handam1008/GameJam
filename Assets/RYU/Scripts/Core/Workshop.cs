using System;
using System.Collections.Generic;
using System.Linq;

namespace TinyWorld
{
    // 저장 파일에 차례대로 적히므로 새것은 맨 뒤에 붙인다
    public enum Craft { Net, StrongNet, Cake, Saddle, LongNet, BigNet, NetGun, Slingshot, LavaSword, PearlWand }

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
            new Recipe { name = "긴 나비채", help = "더 멀리, 더 세게 때립니다", limit = 1, costs = new[] { (Mat.Wood, 6), (Mat.Fiber, 6), (Mat.Pearl, 2) } },
            new Recipe { name = "대형 뜰채", help = "넓게 휘둘러 여럿을 때립니다", limit = 1, costs = new[] { (Mat.Wood, 8), (Mat.Fiber, 10), (Mat.Stone, 6) } },
            new Recipe { name = "그물 총", help = "멀리서 솜뭉치를 쏘고 그물을 던집니다", limit = 1, costs = new[] { (Mat.Stone, 8), (Mat.Honey, 4), (Mat.Glow, 4) } },
            new Recipe { name = "반딧불 새총", help = "멀리 쏩니다. 빛나는 돌이 옆 달팽이에게 두 번 튕깁니다", limit = 1, costs = new[] { (Mat.Wood, 10), (Mat.Fiber, 8), (Mat.Glow, 5) } },
            new Recipe { name = "용암 이빨 검", help = "세 번 이어 벱니다. 마지막은 한 바퀴 돌며 불길을 날립니다", limit = 1, costs = new[] { (Mat.Stone, 14), (Mat.Honey, 5), (Mat.Glow, 6) } },
            new Recipe { name = "진주 마법봉", help = "따라가는 물방울이 터져 여럿을 때리고 느리게 만듭니다", limit = 1, costs = new[] { (Mat.Pearl, 10), (Mat.Water, 12), (Mat.Glow, 4) } },
        };

        /// <summary>설계도가 있어야 만드는 무기</summary>
        public static readonly Craft[] Drawn = { Craft.Slingshot, Craft.LavaSword, Craft.PearlWand };

        readonly int[] have = new int[Recipes.Length];
        readonly HashSet<Craft> blueprints = new HashSet<Craft>();

        /// <summary>손에 든 설계도 무기. 비어 있으면 잠자리채를 든다.</summary>
        public Craft? Held { get; private set; }

        public int Count(Craft craft) => have[(int)craft];
        public int WeaponTier => Count(Craft.NetGun) > 0 ? 3 : Count(Craft.BigNet) > 0 ? 2 : Count(Craft.LongNet) > 0 ? 1 : 0;
        public Weapon Weapon => Held is Craft held ? Weapon.Drawn[held - Craft.Slingshot] : Weapon.All[WeaponTier];
        /// <summary>손에 보이는 모양의 차례. 채 네 가지 다음에 설계도 무기가 온다.</summary>
        public int WeaponLook => Held is Craft held ? Weapon.All.Length + (held - Craft.Slingshot) : WeaponTier;
        /// <summary>그물이 닿는 거리. 설계도 무기를 들어도 만들어 둔 채보다 짧아지지 않는다.</summary>
        public float CatchReach => Math.Max(Weapon.catchReach, Weapon.All[WeaponTier].catchReach);
        public Craft? NextWeapon => WeaponTier < Weapon.All.Length - 1 ? Craft.LongNet + WeaponTier : (Craft?)null;
        public bool WeaponOpen(Vivarium store) => store.Blessings.Count > WeaponTier;
        public bool AnyNet => Count(Craft.Net) + Count(Craft.StrongNet) > 0;
        public void Give(Craft craft, int count) => have[(int)craft] += count;

        public static bool NeedsBlueprint(Craft craft) => Array.IndexOf(Drawn, craft) >= 0;
        public bool Knows(Craft craft) => blueprints.Contains(craft);
        public void Learn(Craft craft) => blueprints.Add(craft);

        /// <summary>설계도 무기를 든다. 비우면 잠자리채로 돌아간다. 없는 무기는 들 수 없다.</summary>
        public bool Hold(Craft? craft)
        {
            if (craft is Craft wanted && (!NeedsBlueprint(wanted) || Count(wanted) == 0)) return false;
            Held = craft;
            return true;
        }

        /// <summary>잠자리채와 가진 설계도 무기를 차례로 바꿔 든다. 바꿀 것이 없으면 false</summary>
        public bool HoldNext()
        {
            var own = new Craft?[] { null }.Concat(Drawn.Where(c => Count(c) > 0).Select(c => (Craft?)c)).ToArray();
            if (own.Length == 1) return false;
            return Hold(own[(Array.IndexOf(own, Held) + 1) % own.Length]);
        }

        public string HeldName => Held is Craft held ? Recipes[(int)held].name : WeaponTier == 0 ? "잠자리채" : Recipes[(int)Craft.LongNet + WeaponTier - 1].name;

        public void Save(SaveData data)
        {
            data.crafts = (int[])have.Clone();
            data.blueprints = blueprints.Select(b => (int)b).ToArray();
            data.held = Held is Craft held ? (int)held : -1;
        }

        public void Load(SaveData data)
        {
            Array.Copy(data.crafts, have, Math.Min(data.crafts.Length, have.Length));
            blueprints.Clear();
            foreach (int b in data.blueprints ?? new int[0]) if (NeedsBlueprint((Craft)b)) blueprints.Add((Craft)b);
            Held = null;
            if (data.held >= 0) Hold((Craft)data.held);
        }

        public bool CanMake(Craft craft, Vivarium store)
        {
            var recipe = Recipes[(int)craft];
            if (NeedsBlueprint(craft)) { if (!Knows(craft)) return false; }
            else if (craft >= Craft.LongNet && (craft != NextWeapon || !WeaponOpen(store))) return false;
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
