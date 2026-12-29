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
            public bool active;
            public int seat = -1;
            public SaveData.CreatureRecord[] slots = new SaveData.CreatureRecord[0];
            public SnailRecord[] notes = new SnailRecord[0];
            public SaveData.EggRecord[] eggs = new SaveData.EggRecord[0];
            public SaveData.PlacedRecord[] props = new SaveData.PlacedRecord[0];
            public string[] tank = new string[0];
            public int backdrop, lamp;
        }

        /// 예전 저장에만 있다. 만들고 아직 놓지 않은 비바리움 수
        public int kits;
        public JarRecord[] jars = new JarRecord[0];
        public Vector3[] pins = new Vector3[0];
        public bool tutorial;
        /// 튜토리얼 도중이라도 첫 비바리움을 이미 만들었다.
        public bool owned;
        /// 튜토리얼의 조작 편을 마쳤다.
        public bool controls;
        /// 물에 처음 들어갔을 때 나오는 수영 편을 마쳤다.
        public bool swim;
        /// 처음 교배할 때 나오는 교배 편을 마쳤다.
        public bool breed;
        public float heldFiber, heldWood;

        /// 아직 첫 비바리움을 만들지 않아 등이 비어 있다.
        public bool Bare => tutorial && !owned && kits == 0 && jars.Length <= 1;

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
