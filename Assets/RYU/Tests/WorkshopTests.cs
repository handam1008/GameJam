using NUnit.Framework;

namespace TinyWorld
{
    public class WorkshopTests
    {
        [Test]
        public void Make_SpendsMaterialsAndStopsWhenShort()
        {
            var store = new Vivarium();
            store.Give(Mat.Fiber, 2);
            store.Give(Mat.Wood, 1);
            var workshop = new Workshop();

            Assert.IsTrue(workshop.Make(Craft.Net, store));

            Assert.AreEqual(3, workshop.Count(Craft.Net));
            Assert.AreEqual(0, store.Whole(Mat.Fiber));
            Assert.IsFalse(workshop.Make(Craft.Net, store));
        }

        [Test]
        public void Saddle_IsMadeOnce()
        {
            var store = new Vivarium();
            foreach (var mat in new[] { Mat.Wood, Mat.Fiber, Mat.Honey }) store.Give(mat, 50);
            var workshop = new Workshop();
            Assert.IsTrue(workshop.Make(Craft.Saddle, store));
            Assert.IsFalse(workshop.CanMake(Craft.Saddle, store));
        }

        [Test]
        public void Weapons_OpenWithGuardiansInOrder()
        {
            var store = new Vivarium();
            foreach (Mat mat in System.Enum.GetValues(typeof(Mat))) store.Give(mat, 100);
            var workshop = new Workshop();
            Assert.IsFalse(workshop.CanMake(Craft.LongNet, store));
            store.Blessings.Add(Element.Water);
            Assert.IsFalse(workshop.CanMake(Craft.BigNet, store));
            Assert.IsTrue(workshop.Make(Craft.LongNet, store));
            Assert.IsFalse(workshop.CanMake(Craft.LongNet, store));
            Assert.IsFalse(workshop.CanMake(Craft.BigNet, store));
            store.Blessings.Add(Element.Fire);
            store.Blessings.Add(Element.Wind);
            Assert.IsFalse(workshop.CanMake(Craft.NetGun, store));
            Assert.IsTrue(workshop.Make(Craft.BigNet, store));
            Assert.IsTrue(workshop.Make(Craft.NetGun, store));
            Assert.AreEqual(3, workshop.WeaponTier);
            Assert.IsNull(workshop.NextWeapon);
        }

        [Test]
        public void Weapon_IsKeptInTheSave()
        {
            var workshop = new Workshop();
            workshop.Give(Craft.LongNet, 1);
            var data = new SaveData();
            workshop.Save(data);
            var loaded = new Workshop();
            loaded.Load(data);
            Assert.AreEqual(1, loaded.WeaponTier);
            data.crafts = new[] { 3, 0, 1, 1 };
            loaded = new Workshop();
            loaded.Load(data);
            Assert.AreEqual(0, loaded.WeaponTier);
        }

        [Test]
        public void EveryWeapon_HitsHarderPerSecond()
        {
            for (int i = 1; i < Weapon.All.Length; i++)
                Assert.Greater(Weapon.All[i].damage / Weapon.All[i].interval, Weapon.All[i - 1].damage / Weapon.All[i - 1].interval);
        }

        [Test]
        public void StrongNet_IsSavedForStrongOnes()
        {
            var workshop = new Workshop();
            workshop.Give(Craft.Net, 1);
            workshop.Give(Craft.StrongNet, 1);
            Assert.IsFalse(workshop.StrongNetFor(Rank.Normal));
            Assert.IsTrue(workshop.StrongNetFor(Rank.Guardian));
            workshop.Use(Craft.Net);
            Assert.IsTrue(workshop.StrongNetFor(Rank.Normal));
        }
    }
}
