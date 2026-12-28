using NUnit.Framework;
using UnityEditor;

namespace TinyWorld
{
    public class GameDatabaseTests
    {
        [TestCase(Element.Fire, "불도마뱀", "폭탄먼지벌레")]
        [TestCase(Element.Water, "물방울이", "소금쟁이")]
        [TestCase(Element.Wind, "바람새", "잠자리")]
        [TestCase(Element.Earth, "돌거북", "장수풍뎅이")]
        public void EachElement_HasOriginalFirstThenBug(Element element, string original, string bug)
        {
            var database = AssetDatabase.LoadAssetAtPath<GameDatabase>("Assets/RYU/Data/GameDatabase.asset");
            var species = database.AllSpeciesOf(element);
            CollectionAssert.AreEqual(new[] { original, bug }, System.Array.ConvertAll(species, s => s.displayName));
            foreach (var s in species) Assert.IsNotNull(s.model, s.displayName);
            Assert.AreEqual(original, database.SpeciesOf(element).displayName);
        }
    }
}
