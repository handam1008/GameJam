using NUnit.Framework;
using UnityEngine;

namespace TinyWorld
{
    public class WorldLayoutTests
    {
        [Test]
        public void Rivers_AreDeepEnoughToSwim()
        {
            foreach (var bridge in WorldLayout.Bridges)
            {
                var middle = (bridge.from + bridge.to) / 2f;
                if (WorldLayout.RegionAt(middle.x, middle.z).key == "swamp") continue;
                float deepest = float.MaxValue;
                for (float k = 0.35f; k < 0.66f; k += 0.05f)
                {
                    var point = Vector3.Lerp(bridge.from, bridge.to, k);
                    deepest = Mathf.Min(deepest, WorldLayout.Height(point.x, point.z));
                }
                Assert.Less(deepest, WorldLayout.WaterLevel - 1.4f, middle.ToString());
            }
        }

        [Test]
        public void SwampPools_StayShallow()
        {
            for (float x = -100f; x < 100f; x += 2f)
                for (float z = -340f; z < -220f; z += 2f)
                    if (WorldLayout.RegionAt(x, z).key == "swamp" && WorldLayout.SurfaceAt(x, z) == Surface.Water)
                        Assert.Greater(WorldLayout.Height(x, z), WorldLayout.WaterLevel - 1.26f);
        }

        [Test]
        public void ArenaAndGate_SitOnTheMountain()
        {
            var arena = WorldLayout.Arena;
            Assert.AreEqual(arena.y, WorldLayout.Height(arena.x, arena.z), 0.3f);
            Assert.AreEqual(WorldLayout.Gate.y, WorldLayout.Height(WorldLayout.Gate.x, WorldLayout.Gate.z), 0.3f);
        }
    }
}
