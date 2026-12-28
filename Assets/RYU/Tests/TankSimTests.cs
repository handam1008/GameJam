using NUnit.Framework;

namespace TinyWorld
{
    public class TankSimTests
    {
        static TankSim Sim()
        {
            var sim = new TankSim(40, 0.2f, 4.2f);
            sim.Starter();
            return sim;
        }

        static float Land(TankSim sim) => sim.Volume(sim.h);

        [Test]
        public void Water_KeepsItsVolumeWhileFlowing()
        {
            var sim = Sim();
            sim.Add(3, -2f, 2f, 0.8f, 1.5f);
            float before = sim.Volume(sim.water);
            for (int i = 0; i < 300; i++) sim.Step(1f / 60f, 0.1f, 0f);
            Assert.AreEqual(before, sim.Volume(sim.water), before * 0.01f);
        }

        [Test]
        public void Water_FlowsToLowGround()
        {
            var sim = Sim();
            sim.Add(3, -2f, 2f, 0.8f, 1.5f);
            float before = sim.WaterDepth(-2f, 2f);
            for (int i = 0; i < 300; i++) sim.Step(1f / 60f, 0f, 0f);
            Assert.Less(sim.WaterDepth(-2f, 2f), before);
        }

        [Test]
        public void AddThenDig_ReturnsWhatWasTaken()
        {
            var sim = Sim();
            float before = Land(sim);
            float put = sim.Add(TankSim.Soil, 0f, 0f, 1f, 1f);
            Assert.AreEqual(before + put, Land(sim), 0.01f);
            var got = sim.Dig(0f, 0f, 1f, 1f);
            Assert.AreEqual(before + put - got[0] - got[1] - got[2], Land(sim), 0.01f);
        }

        [Test]
        public void Restore_BringsBackSnapshot()
        {
            var sim = Sim();
            var snapshot = sim.Snapshot();
            float before = Land(sim);
            sim.Add(TankSim.Sand, 1f, 1f, 1f, 2f);
            Assert.IsTrue(sim.Restore(snapshot));
            Assert.AreEqual(before, Land(sim), 0.001f);
        }

        [Test]
        public void Resize_KeepsMiddleAndWater()
        {
            var sim = Sim();
            float ground = sim.Ground(0f, 0f), water = sim.Volume(sim.water);
            sim.Resize(48, 4.55f);
            Assert.AreEqual(48 * 0.2f, sim.size, 0.001f);
            Assert.AreEqual(ground, sim.Ground(0f, 0f), 0.05f);
            Assert.AreEqual(water, sim.Volume(sim.water), 0.01f);
        }
    }
}
