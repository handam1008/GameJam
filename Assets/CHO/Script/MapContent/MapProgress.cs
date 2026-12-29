using System;
using System.Collections.Generic;
using System.Linq;

namespace TinyWorld
{
    /// <summary>장소마다 어디까지 했는지 이름과 숫자로 적어 둔다. 저장 파일에 함께 들어간다.</summary>
    public class MapProgress
    {
        [Serializable]
        public class Record
        {
            public string name;
            public int value;
        }

        readonly Dictionary<string, int> steps = new Dictionary<string, int>();

        public int this[string name]
        {
            get => steps.TryGetValue(name, out int value) ? value : 0;
            set => steps[name] = value;
        }

        public void Save(SaveData data) => data.places = steps.Select(s => new Record { name = s.Key, value = s.Value }).ToArray();

        public void Load(SaveData data)
        {
            foreach (var record in data.places ?? new Record[0]) steps[record.name] = record.value;
        }
    }
}
