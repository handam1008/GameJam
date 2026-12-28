using NUnit.Framework;
using UnityEngine;

namespace TinyWorld
{
    public class TerrariumTests
    {
        static readonly Vector2 Spot = new Vector2(4f, 4f);

        [Test]
        public void AddSoil_RaisesAndDigsWithinLimits()
        {
            var land = new Terrarium();
            for (int i = 0; i < 200; i++) land.AddSoil(Spot, 2f, 0.1f);
            Assert.Greater(land.SoilAt(Spot), 1f);
            Assert.LessOrEqual(land.SoilAt(Spot), Terrarium.MaxSoil);
            for (int i = 0; i < 400; i++) land.AddSoil(Spot, 2f, -0.1f);
            Assert.GreaterOrEqual(land.SoilAt(Spot), Terrarium.MinSoil);
            Assert.Less(land.SoilAt(Spot), 0f);
        }

        [Test]
        public void EntryAndExit_StayFlat()
        {
            var land = new Terrarium();
            foreach (var p in new[] { new Vector2(0f, -9.5f), new Vector2(6.8f, -8.4f) })
            {
                for (int i = 0; i < 50; i++) land.AddSoil(p, 2f, 0.1f);
                Assert.AreEqual(0f, land.SoilAt(p), 0.02f);
            }
        }

        [Test]
        public void Water_FlowsDownIntoHole_AndKeepsItsAmount()
        {
            var land = new Terrarium();
            for (int i = 0; i < 30; i++) land.AddSoil(Spot, 2f, -0.1f);
            Assert.IsTrue(land.AddWater(Spot + Vector2.right * 2f, 1.5f, 0.6f));
            float before = land.TotalWater, dry = land.WaterAt(Spot);
            for (int i = 0; i < 400; i++) land.Flow();
            Assert.AreEqual(before, land.TotalWater, before * 0.001f);
            Assert.Greater(land.WaterAt(Spot), dry + 0.1f);
            for (int i = 0; i < Terrarium.Size * Terrarium.Size; i++) Assert.GreaterOrEqual(land.Water(i), 0f);
        }

        [Test]
        public void Water_StopsWhenJarIsFull()
        {
            var land = new Terrarium();
            int poured = 0;
            while (poured < 5000 && land.AddWater(Spot, 2f, 0.2f)) poured++;
            Assert.Less(poured, 5000);
            Assert.IsTrue(land.AddWater(Spot, 2f, -0.2f));
        }
    }
}
