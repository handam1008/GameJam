using System;
using System.IO;
using UnityEngine;

namespace TinyWorld
{
    [Serializable]
    public class SaveData
    {
        public const int StartGold = 500;
        const int CurrentVersion = 1;

        [Serializable]
        public class CreatureRecord
        {
            public string species;
            public int level, exp, generation;
            public float potential, hpRatio, rest;
            public bool fainted;
            public Trait traits;
            public Color tint;

            public CreatureRecord(CreatureInstance c)
            {
                if (c == null) return;
                species = c.species.name;
                level = c.Level;
                exp = c.growth.Exp;
                generation = c.generation;
                potential = c.potential;
                hpRatio = c.HpRatio;
                fainted = c.Fainted;
                rest = c.rest;
                traits = c.traits;
                tint = c.tint;
            }

            public CreatureInstance Load(GameDatabase database)
            {
                var kind = database.SpeciesNamed(species);
                if (kind == null) return null;
                var c = new CreatureInstance { species = kind, growth = new Growth(level, CreatureInstance.MaxLevel, exp), generation = generation, potential = potential, rest = rest, traits = traits, tint = tint.a > 0f ? tint : Color.white };
                if (fainted) c.HpRatio = 0f;
                c.HpRatio = hpRatio;
                return c;
            }
        }

        [Serializable]
        public class EggRecord
        {
            public CreatureRecord child;
            public float left, total;
        }

        [Serializable]
        public class PlacedRecord
        {
            public string prop;
            public float x, z, yaw, lift, scale, growth;

            public PlacedProp Load(GameDatabase database)
            {
                var data = database.PropNamed(prop);
                return data == null ? null : new PlacedProp { data = data, x = x, z = z, yaw = yaw, lift = lift, scale = scale, growth = growth };
            }
        }

        [Serializable]
        public class BagRecord
        {
            public string prop;
            public int count;
        }

        [Serializable]
        public class DexRecord
        {
            public string species;
            public int owned, best;
        }

        public int version = CurrentVersion;
        public int level, exp;
        public int gold = StartGold;
        public Vector3 position;
        public float yaw, playTime, mapWidth;
        public int creaturesCaught, propsCaught, births;
        public bool openedVivarium, summoned;
        public int[] crafts;
        public int[] blueprints;
        public int held = -1;
        public float[] mats;
        public CreatureRecord[] slots, box;
        public EggRecord[] eggs;
        public PlacedRecord[] placed;
        public BagRecord[] bag;
        public Element[] blessings;
        public DexRecord[] dex;
        public string[] landmarks;
        public MapProgress.Record[] places;
        public NoteRecord[] notes;
        public string explored;
        public string[] tank;
        public int backdrop = 1, lamp;

        public static string FilePath => Path.Combine(Application.persistentDataPath, "save.json");

        public static SaveData Load()
        {
            if (!File.Exists(FilePath)) return null;
            var data = JsonUtility.FromJson<SaveData>(File.ReadAllText(FilePath));
            return data.version == CurrentVersion ? data : null;
        }

        public void Write()
        {
            string draft = FilePath + ".tmp";
            File.WriteAllText(draft, JsonUtility.ToJson(this));
            File.Delete(FilePath);
            File.Move(draft, FilePath);
        }

        public static void Delete() => File.Delete(FilePath);

        public static string Pack(float[] values)
        {
            var bytes = new byte[values.Length * sizeof(float)];
            Buffer.BlockCopy(values, 0, bytes, 0, bytes.Length);
            return Convert.ToBase64String(bytes);
        }

        public static float[] Unpack(string text)
        {
            var bytes = Convert.FromBase64String(text);
            var values = new float[bytes.Length / sizeof(float)];
            Buffer.BlockCopy(bytes, 0, values, 0, bytes.Length);
            return values;
        }
    }
}
