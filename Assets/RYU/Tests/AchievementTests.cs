using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace TinyWorld
{
    public class AchievementTests
    {
        GameManager game;

        [SetUp]
        public void MakeGame()
        {
            game = new GameObject("game").AddComponent<GameManager>();
            game.player = new GameObject("player").AddComponent<PlayerController>();
            game.database = AssetDatabase.LoadAssetAtPath<GameDatabase>("Assets/RYU/Data/GameDatabase.asset");
        }

        [TearDown]
        public void ClearGame()
        {
            Object.DestroyImmediate(game.player.gameObject);
            Object.DestroyImmediate(game.gameObject);
        }

        string[] Fresh() => game.Achievements.Collect(game).Select(a => a.id).ToArray();

        [Test]
        public void List_HasTheAgreedCountsAndNoRepeats()
        {
            var all = AchievementList.All;
            Assert.AreEqual((33, 21, 5), (all.Count(a => a.tier == Tier.Easy), all.Count(a => a.tier == Tier.Normal), all.Count(a => a.tier == Tier.Hard)));
            Assert.AreEqual(all.Length, all.Select(a => a.id).Distinct().Count());
            Assert.AreEqual(all.Length, all.Select(a => a.title).Distinct().Count());
        }

        [Test]
        public void EveryAchievement_HasItsOwnPictureAndPlace()
        {
            foreach (var achievement in AchievementList.All) Assert.IsNotNull(achievement.Picture, achievement.id);
            var ui = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/RYU/Prefabs/UI/UI.prefab");
            Assert.AreEqual(AchievementList.All.Length, ui.GetComponentInChildren<AchievementPanel>(true).cells.Length);
        }

        [Test]
        public void NewGame_HasEarnedNothing() => Assert.IsEmpty(Fresh());

        [Test]
        public void Goals_FitTheGame()
        {
            int Goal(string id) => AchievementList.All.First(a => a.id == id).goal;
            Assert.AreEqual(Goal("dexfull"), game.database.species.Length);
            Assert.LessOrEqual(Goal("snail12"), CreatureInstance.MaxLevel);
            Assert.AreEqual(Goal("region10"), WorldLayout.Regions.Length);
        }

        [Test]
        public void RaceWins_AreCountedAndEarnedOnce()
        {
            game.Achievements.Add(Feats.RaceWin);
            CollectionAssert.AreEquivalent(new[] { "racewin1" }, Fresh());
            Assert.IsEmpty(Fresh());
            game.Achievements.Add(Feats.RaceWin, 2f);
            CollectionAssert.AreEquivalent(new[] { "racewin3" }, Fresh());
        }

        [Test]
        public void SamePlace_CountsOnce()
        {
            for (int i = 0; i < 5; i++) game.Achievements.Visit(Feats.House, "잡화점");
            Assert.AreEqual(1, game.Achievements.Count(Feats.House));
            game.Achievements.Visit(Feats.House, "촌장 집");
            Assert.AreEqual(2, game.Achievements.Count(Feats.House));
        }

        [Test]
        public void ShinyThirdGeneration_IsFoundInTheBox()
        {
            game.Vivarium.Box.Add(new CreatureInstance { species = game.database.species[0], generation = 3, traits = Trait.Shiny });
            CollectionAssert.AreEquivalent(new[] { "shiny", "generation3" }, Fresh());
        }

        [Test]
        public void FirstSnails_KeepTheirOrderAfterSaving()
        {
            var species = game.database.species;
            foreach (int i in new[] { 4, 2, 2, 7, 0, 5 })
            {
                game.Achievements.Catch(species[i]);
                game.Dex.Own(new CreatureInstance { species = species[i] });
            }
            Fresh();
            var back = new Achievements();
            back.FromJson(game.Achievements.ToJson());
            string[] Stars(string id) => back.Stars(AchievementList.All.First(a => a.id == id)).ToArray();
            CollectionAssert.AreEqual(new[] { 4, 2, 2, 7, 0 }.Select(i => species[i].name), Stars("catch5"));
            CollectionAssert.AreEqual(new[] { 4, 2, 7 }.Select(i => species[i].name), Stars("dex3"));
        }

        [Test]
        public void Record_ComesBackTheSame()
        {
            game.Achievements.Add(Feats.RaceWin);
            Fresh();
            var back = new Achievements();
            back.FromJson(game.Achievements.ToJson());
            Assert.IsTrue(back.Earned(AchievementList.All.First(a => a.id == "racewin1")));
            Assert.AreEqual(1, back.Count(Feats.RaceWin));
        }
    }
}
