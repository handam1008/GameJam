using System;
using System.IO;
using SnailPlus;
using TinyWorld;
using UnityEngine;

namespace BasePlus
{
    [Serializable]
    public class BaseSave
    {
        [Serializable]
        public class JarRecord
        {
            public string name;
            public bool active, placed;
            public Vector3 position;
            public float yaw;
            public SaveData.CreatureRecord[] slots = new SaveData.CreatureRecord[0];
            public SnailRecord[] notes = new SnailRecord[0];
            public SaveData.EggRecord[] eggs = new SaveData.EggRecord[0];
            public SaveData.PlacedRecord[] props = new SaveData.PlacedRecord[0];
            public string[] tank = new string[0];
            public int backdrop, lamp;
        }

        public int kits;
        public JarRecord[] jars = new JarRecord[0];
        public Vector3[] pins = new Vector3[0];
        public bool tutorial;
        public float heldFiber, heldWood;

        static string FilePath => Path.Combine(Application.persistentDataPath, "baseplus.json");

        public static BaseSave Load()
        {
            if (!File.Exists(FilePath)) return new BaseSave();
            try { return JsonUtility.FromJson<BaseSave>(File.ReadAllText(FilePath)) ?? new BaseSave(); }
            catch (ArgumentException) { return new BaseSave(); }
        }

        public void Write()
        {
            string draft = FilePath + ".tmp";
            File.WriteAllText(draft, JsonUtility.ToJson(this));
            File.Delete(FilePath);
            File.Move(draft, FilePath);
        }

        public static void Delete() => File.Delete(FilePath);
    }
}
