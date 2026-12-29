using System.Linq;
using NUnit.Framework;
using UnityEditor;

namespace TinyWorld
{
    public class GameDatabaseTests
    {
        [TestCase(Element.Fire, "화산달팽이", "사막달팽이", "반딧불달팽이", "불 달팽이", "흑요석 달팽이")]
        [TestCase(Element.Water, "왕우렁이", "청자고둥", "뿔소라", "해변달팽이", "심해달팽이", "물 달팽이")]
        [TestCase(Element.Wind, "보라고둥", "바다나비", "푸른갯민숭이", "바람 달팽이", "외도 팽이")]
        [TestCase(Element.Earth, "휘두름달팽이", "아프리카왕달팽이", "땅 달팽이", "화석 달팽이", "보석달팽이")]
        [TestCase(Element.Ice, "눈덩이달팽이", "빙하달팽이", "빙산달팽이", "얼음 달팽이")]
        [TestCase(Element.Grass, "버섯달팽이", "거목달팽이", "꽃 달팽이")]
        [TestCase(Element.None, "민달팽이", "살인달팽이", "팽이달", "터보 달팽이", "핑핑이", "달", "태양팽이")]
        public void EachElement_HasItsSnails(Element element, params string[] names)
        {
            var database = AssetDatabase.LoadAssetAtPath<GameDatabase>("Assets/RYU/Data/GameDatabase.asset");
            var species = database.AllSpeciesOf(element);
            CollectionAssert.AreEqual(names, System.Array.ConvertAll(species, s => s.displayName));
            foreach (var s in species)
            {
                Assert.IsNotNull(s.model, s.displayName);
                Assert.IsNotEmpty(s.story, s.displayName);
                Assert.IsNotEmpty(s.home, s.displayName);
            }
            Assert.AreEqual(names[0], database.SpeciesOf(element).displayName);
        }

        [Test]
        public void EveryElement_HasAGiftProp([Values(Element.Fire, Element.Water, Element.Wind, Element.Earth, Element.Ice, Element.Grass)] Element element)
        {
            var props = AssetDatabase.LoadAssetAtPath<GameDatabase>("Assets/RYU/Data/GameDatabase.asset").props;
            Assert.IsTrue(props.Any(p => p.element == element && p.bonus == 0f));
        }

        [Test]
        public void EverySnail_HasItsOwnSkillName()
        {
            var species = AssetDatabase.LoadAssetAtPath<GameDatabase>("Assets/RYU/Data/GameDatabase.asset").species;
            CollectionAssert.AllItemsAreUnique(species.Select(s => s.skillName));
            foreach (var s in species)
            {
                Assert.IsNotEmpty(s.skillText, s.displayName);
                Assert.Greater(s.skillCooldown, 0f, s.displayName);
            }
        }
    }
}
