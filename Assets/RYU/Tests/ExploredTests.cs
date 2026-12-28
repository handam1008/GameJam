using NUnit.Framework;
using UnityEngine;

namespace TinyWorld
{
    public class ExploredTests
    {
        [Test]
        public void Reveal_LightsOnlyNearby()
        {
            var map = new Explored(new Vector2(-100f, -50f), new Vector2(200f, 100f), 2f);
            Assert.IsFalse(map.Seen(0f, 0f));
            map.Reveal(0f, 0f, 20f);
            Assert.IsTrue(map.Seen(15f, 0f));
            Assert.IsFalse(map.Seen(60f, 0f));
            Assert.IsFalse(map.Seen(500f, 0f));
        }
    }
}
