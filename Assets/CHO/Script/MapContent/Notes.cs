using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace TinyWorld
{
    [Serializable]
    public class NoteRecord
    {
        public string key;
        public float value;
    }

    public class Notes
    {
        readonly Dictionary<string, float> values = new Dictionary<string, float>();

        public static string PlaceKey(Transform place) => $"{place.name}@{Mathf.RoundToInt(place.position.x)},{Mathf.RoundToInt(place.position.z)}";

        public bool Has(string key) => values.ContainsKey(key);
        public float Read(string key) => values[key];
        public void Write(string key, float value) => values[key] = value;

        public NoteRecord[] Save() => values.Select(v => new NoteRecord { key = v.Key, value = v.Value }).ToArray();

        public void Load(NoteRecord[] records)
        {
            if (records == null) return;
            foreach (var record in records) values[record.key] = record.value;
        }
    }
}
