using NUnit.Framework;
using UnityEditor;

namespace TinyWorld
{
    public class GameDatabaseTests
    {
        [TestCase(Element.Fire, "화산달팽이", "사막달팽이")]
        [TestCase(Element.Water, "왕우렁이", "청자고둥")]
        [TestCase(Element.Wind, "보라고둥", "바다나비")]
        [TestCase(Element.Earth, "휘두름달팽이", "아프리카왕달팽이")]
        public void EachElement_HasTwoSnails(Element element, string guardian, string other)
        {
            var database = AssetDatabase.LoadAssetAtPath<GameDatabase>("Assets/RYU/Data/GameDatabase.asset");
            var species = database.AllSpeciesOf(element);
            CollectionAssert.AreEqual(new[] { guardian, other }, System.Array.ConvertAll(species, s => s.displayName));
            foreach (var s in species) Assert.IsNotNull(s.model, s.displayName);
            Assert.AreEqual(guardian, database.SpeciesOf(element).displayName);
        }
    }
}
