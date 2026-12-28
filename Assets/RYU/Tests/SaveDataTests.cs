using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace TinyWorld
{
    public class SaveDataTests
    {
        static GameDatabase Database => AssetDatabase.LoadAssetAtPath<GameDatabase>("Assets/RYU/Data/GameDatabase.asset");

        static SaveData ThroughJson(SaveData data) => JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(data));

        [Test]
        public void Vivarium_ComesBackTheSame()
        {
            var database = Database;
            var prop = System.Array.Find(database.props, p => !p.fromMaterial);
            var before = new Vivarium();
            before.Give(Mat.Honey, 7.5f);
            before.Give(prop, 3);
            before.Blessings.Add(Element.Wind);
            before.Slots[2] = new CreatureInstance { species = database.species[1], growth = new Growth(6, CreatureInstance.MaxLevel, 11), potential = 1.3f, generation = 2, HpRatio = 0.6f, traits = Trait.Big | Trait.Shiny, tint = Color.red, rest = 9f };
            before.Box.Add(new CreatureInstance { species = database.species[4] });
            before.AddEgg(new CreatureInstance { species = database.species[3], potential = 1.2f }, 60f);
            before.Eggs[0].left = 12f;

            var data = new SaveData();
            before.Save(data);
            var after = new Vivarium();
            after.Load(ThroughJson(data), database);

            Assert.AreEqual(7.5f, after.Mats[(int)Mat.Honey]);
            Assert.AreEqual(3, after.CountOf(prop));
            Assert.IsTrue(after.Blessings.Contains(Element.Wind));
            Assert.IsNull(after.Slots[0]);
            var c = after.Slots[2];
            Assert.AreSame(database.species[1], c.species);
            Assert.AreEqual((6, 11, 2), (c.Level, c.growth.Exp, c.generation));
            Assert.AreEqual(1.3f, c.potential);
            Assert.AreEqual(0.6f, c.HpRatio);
            Assert.AreSame(database.species[4], after.Box[0].species);
            Assert.AreSame(database.species[3], after.Eggs[0].child.species);
            Assert.AreEqual((12f, 60f), (after.Eggs[0].left, after.Eggs[0].total));
            Assert.AreEqual((Trait.Big | Trait.Shiny, Color.red, 9f), (c.traits, c.tint, c.rest));
        }

        [Test]
        public void SaveFromBeforeTraits_StillLoads()
        {
            var record = JsonUtility.FromJson<SaveData.CreatureRecord>("{\"species\":\"" + Database.species[0].name + "\",\"level\":3,\"potential\":1.0,\"hpRatio\":1.0}");
            Assert.AreEqual(Color.white, record.Load(Database).tint);
            Assert.AreEqual(1, JsonUtility.FromJson<SaveData>("{\"version\":1}").backdrop);
        }

        [Test]
        public void FaintedCreature_StaysFaintedUntilHealed()
        {
            var c = new CreatureInstance { species = Database.species[0], HpRatio = 0f };
            c.HpRatio = 0.2f;
            var back = new SaveData.CreatureRecord(c).Load(Database);
            Assert.IsTrue(back.Fainted);
            Assert.AreEqual(0.2f, back.HpRatio);
        }

        [Test]
        public void MissingSpecies_IsLeftOut()
        {
            var data = new SaveData();
            var before = new Vivarium();
            before.Slots[0] = new CreatureInstance { species = Database.species[0] };
            before.Box.Add(new CreatureInstance { species = Database.species[0] });
            before.Save(data);
            data.slots[0].species = data.box[0].species = "없는 달팽이";
            var after = new Vivarium();
            after.Load(ThroughJson(data), Database);
            Assert.IsNull(after.Slots[0]);
            Assert.IsEmpty(after.Box);
        }

        [Test]
        public void Tank_KeepsItsShape()
        {
            var sim = new TankSim(16, 0.2f, 4f);
            sim.Starter();
            var saved = System.Array.ConvertAll(sim.Snapshot(), SaveData.Pack);
            var back = new TankSim(16, 0.2f, 4f);
            Assert.IsTrue(back.Restore(System.Array.ConvertAll(saved, SaveData.Unpack)));
            CollectionAssert.AreEqual(sim.h, back.h);
            CollectionAssert.AreEqual(sim.water, back.water);
        }

        [Test]
        public void WorkshopAndDex_ComeBackTheSame()
        {
            var database = Database;
            var workshop = new Workshop();
            workshop.Give(Craft.Net, 5);
            var dex = new Dex();
            dex.See(database.species[2]);
            dex.Own(new CreatureInstance { species = database.species[0], growth = CreatureInstance.NewGrowth(4) });
            var data = new SaveData();
            workshop.Save(data);
            dex.Save(data);
            data = ThroughJson(data);
            var workshopBack = new Workshop();
            workshopBack.Load(data);
            var dexBack = new Dex();
            dexBack.Load(data, database);

            Assert.AreEqual(5, workshopBack.Count(Craft.Net));
            Assert.IsTrue(dexBack.Seen(database.species[2]));
            Assert.AreEqual(1, dexBack.Found);
            Assert.AreEqual((1, 4), (dexBack.Owned(database.species[0]), dexBack.BestLevel(database.species[0])));
        }
    }
}
