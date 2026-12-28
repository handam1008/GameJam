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
