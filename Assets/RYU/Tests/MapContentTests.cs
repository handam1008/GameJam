using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace TinyWorld
{
    public class MapContentTests
    {
        [Test]
        public void Track_GoesOnceAroundAndKeepsLanesApart()
        {
            var track = new GameObject("Track").AddComponent<RaceTrack>();
            track.transform.localScale = new Vector3(30f, 1f, 20f);
            track.Measure();
            Assert.AreEqual(158.7f, track.Length, 1f);
            Assert.Less(Vector3.Distance(track.At(0f, 1f), track.At(track.Length, 1f)), 0.1f);
            Assert.Greater(Vector3.Distance(track.At(40f, 0.8f), track.At(40f, 0.88f)), 1.2f);
            Assert.Greater(Vector3.Dot(track.Facing(0f, 1f) * Vector3.forward, Vector3.right), 0.9f);
            Object.DestroyImmediate(track.gameObject);
        }

        [Test]
        public void Race_HasTwentyDifferentEvents()
        {
            Assert.AreEqual(20, RaceEvent.All.Select(e => e.Title).Distinct().Count());
        }

        [TestCase(1, 200)]
        [TestCase(2, 150)]
        [TestCase(3, 100)]
        [TestCase(4, 0)]
        [TestCase(0, 0)]
        public void Bet_PaysByPlace(int place, int expected)
        {
            var race = new GameObject("Race").AddComponent<SnailRace>();
            Assert.AreEqual(expected, race.Payout(100, place));
            Object.DestroyImmediate(race.gameObject);
        }

        [TestCase(0, 0, 0)]
        [TestCase(1, 0, 60)]
        [TestCase(3, 0, 330)]
        [TestCase(3, 3, 30)]
        [TestCase(1, 3, 10)]
        public void MiniGame_PaysMoreForFirstMedals(int medal, int had, int expected)
        {
            Assert.AreEqual(expected, MiniGame.Prize(medal, had));
        }

        [Test]
        public void OldSave_StartsWithGold()
        {
            Assert.AreEqual(SaveData.StartGold, JsonUtility.FromJson<SaveData>("{\"level\":3}").gold);
            Assert.AreEqual(70, JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(new SaveData { gold = 70 })).gold);
        }

        [Test]
        public void Notes_SurviveSaveAndOldSavesOpen()
        {
            var notes = new Notes();
            notes.Write("met.someone", 14.25f);
            var file = JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(new SaveData { notes = notes.Save() }));
            var loaded = new Notes();
            loaded.Load(file.notes);
            Assert.AreEqual(14.25f, loaded.Read("met.someone"));

            var old = new Notes();
            old.Load(JsonUtility.FromJson<SaveData>("{\"version\":1}").notes);
            Assert.IsFalse(old.Has("met.someone"));
        }

        [Test]
        public void SameNamedPlaces_AreSavedApartAndOldSavesOpen()
        {
            var first = new GameObject("우두머리 뒤").AddComponent<Landmark>();
            var second = new GameObject("우두머리 뒤").AddComponent<Landmark>();
            second.transform.position = new Vector3(133f, 0f, -345f);
            Assert.IsTrue(first.SavedIn(new[] { first.SaveKey }));
            Assert.IsFalse(second.SavedIn(new[] { first.SaveKey }));
            Assert.IsTrue(second.SavedIn(new[] { "우두머리 뒤" }));
            Object.DestroyImmediate(first.gameObject);
            Object.DestroyImmediate(second.gameObject);
        }

        [Test]
        public void AirDomes_HoldAirOnlyInside()
        {
            var palace = System.Array.Find(WorldLayout.Places, p => p.kind == "palace");
            if (palace.kind == null) Assert.Ignore("큰 맵이 열려 있지 않습니다");
            var center = new Vector3(palace.position.x, WorldLayout.Height(palace.position.x, palace.position.y), palace.position.y);
            Assert.IsTrue(AirDome.Holds(center + Vector3.up));
            Assert.IsTrue(AirDome.Holds(center + Vector3.right * 19f));
            Assert.IsFalse(AirDome.Holds(center + Vector3.right * 24f));
            Assert.IsFalse(AirDome.Holds(center + Vector3.up * 19f));
        }

        [Test]
        public void KillerSnail_HidesNameAndKnivesUntilAccepted()
        {
            var content = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CHO/MapContent/Map Content.prefab");
            var killer = content.GetComponentInChildren<KillerSnail>();
            Assert.AreEqual("???", killer.dialogue.alias);
            Assert.AreEqual("살인달팽이", killer.dialogue.speaker);
            Assert.AreEqual(1, killer.dialogue.choices.Count(c => c.startsChase));
            Assert.AreEqual(3, killer.knives.Length);
            Assert.IsTrue(killer.knives.All(k => !k.gameObject.activeSelf));
            Assert.IsNotEmpty(killer.shouts);
        }

        [Test]
        public void KillerSnail_OnlyComesFromSurvivingThirtyMinutes()
        {
            var content = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CHO/MapContent/Map Content.prefab");
            Assert.AreEqual(1800f, content.GetComponentInChildren<KillerSnail>().friendSeconds);
            var database = AssetDatabase.LoadAssetAtPath<GameDatabase>("Assets/RYU/Data/GameDatabase.asset");
            Assert.IsTrue(database.SpeciesNamed("Snail_Killer").notWild);
        }

        [Test]
        public void NoticeBoard_PaysTheSameForTheSamePaper()
        {
            for (int number = 1; number <= 60; number++)
            {
                Job job = NoticeBoard.Paper(number), again = NoticeBoard.Paper(number);
                Assert.Greater(job.count, 0);
                Assert.Greater(job.gold, 0);
                Assert.AreEqual((job.kind, job.mat, job.count, job.gold), (again.kind, again.mat, again.count, again.gold));
            }
        }

        [Test]
        public void VillageGoods_FillEveryShelf()
        {
            var goods = AssetDatabase.LoadAssetAtPath<VillageGoods>("Assets/CHO/MapContent/Resources/Village Goods.asset");
            Assume.That(goods != null, "TinyWorld/마을 물건 만들기를 아직 돌리지 않았습니다");
            var database = AssetDatabase.LoadAssetAtPath<GameDatabase>("Assets/RYU/Data/GameDatabase.asset");
            foreach (var weapon in goods.weapons) Assert.IsTrue(weapon != null);
            foreach (string shop in new[] { "잡화점", "산호 꽃집", "등불 가게", "용암 공방" })
            {
                var shelf = System.Array.Find(goods.shelves, s => s.shop == shop);
                Assert.IsNotNull(shelf, shop);
                Assert.AreEqual(shelf.props.Length, shelf.prices.Length, shop);
                foreach (var prop in shelf.props)
                {
                    Assert.IsTrue(prop.sold && prop.bonus > 0f && prop.model != null, prop.displayName);
                    Assert.AreSame(prop, database.PropNamed(prop.name));
                }
            }
        }

        [Test]
        public void EveryNpc_CanTalk()
        {
            var content = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CHO/MapContent/Map Content.prefab");
            foreach (var npc in content.GetComponentsInChildren<SnailNpc>())
            {
                Assert.IsNotEmpty(npc.dialogue.speaker);
                Assert.IsNotEmpty(npc.dialogue.first);
                Assert.IsNotEmpty(npc.dialogue.again);
                foreach (var choice in npc.dialogue.choices)
                    if (choice.startsJob) { Assert.IsNotNull(npc.job); Assert.IsNotEmpty(choice.notReady); }
            }
        }
    }
}
