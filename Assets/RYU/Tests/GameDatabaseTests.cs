using System.Linq;
using NUnit.Framework;
using UnityEditor;

namespace TinyWorld
{
    public class GameDatabaseTests
    {
        [TestCase(Element.Fire, "불 달팽이", "화산달팽이", "흑요석 달팽이")]
        [TestCase(Element.Water, "물 달팽이", "거북팽이", "해변달팽이", "심해달팽이", "뿔소라", "산호 왕달팽이", "서핑팽이")]
        [TestCase(Element.Wind, "바람 달팽이", "바다나비", "외도 팽이", "태풍팽이", "바람보스", "슝슝팽이", "제트팽이")]
        [TestCase(Element.Earth, "땅 달팽이", "화석 달팽이", "보석달팽이", "지진팽이", "부릉팽이", "석가팽이")]
        [TestCase(Element.Ice, "얼음 달팽이", "눈덩이달팽이", "빙산달팽이", "빙하달팽이")]
        [TestCase(Element.Grass, "꽃 달팽이", "버섯달팽이", "거목달팽이", "잊혀진 왕 왕팽이", "수박팽이", "풀 달팽이", "봄바람팽이")]
        [TestCase(Element.None, "민달팽이", "팽이달", "핑핑이", "살인달팽이", "터보 달팽이", "달", "태양팽이")]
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
