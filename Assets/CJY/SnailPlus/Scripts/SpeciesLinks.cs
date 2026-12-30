using System;
using System.Collections.Generic;
using System.Reflection;
using TinyWorld;
using UnityEngine;

namespace SnailPlus
{
    /// 씬에 놓인 것들이 들고 있는 원본 달팽이 데이터를 사본으로 바꿔 준다.
    /// 게임은 사본을 쓰므로, 그대로 두면 같은 달팽이를 다른 종으로 알아 도감에 안 적히고 외도팽이도 쫓기지 않는다.
    public static class SpeciesLinks
    {
        const BindingFlags Own = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
        static readonly Dictionary<Type, FieldInfo[]> known = new Dictionary<Type, FieldInfo[]>();

        public static void Renew(Func<SpeciesData, SpeciesData> current)
        {
            foreach (var one in UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include))
                if (one != null && one.GetType().Assembly == typeof(GameManager).Assembly) Walk(one, current, 0);
        }

        static void Walk(object owner, Func<SpeciesData, SpeciesData> current, int depth)
        {
            foreach (var field in Fields(owner.GetType()))
            {
                object value = field.GetValue(owner);
                if (value is SpeciesData species) { if (species != null) field.SetValue(owner, current(species) ?? species); }
                else if (value is SpeciesData[] list)
                {
                    for (int i = 0; i < list.Length; i++)
                        if (list[i] != null) list[i] = current(list[i]) ?? list[i];
                }
                else if (depth > 3 || value == null) continue;
                else if (value is Array many)
                {
                    foreach (var item in many)
                        if (item != null) Walk(item, current, depth + 1);
                }
                else Walk(value, current, depth + 1);
            }
        }

        /// 달팽이 데이터이거나, 그것을 담을 수 있는 묶음만 본다.
        static FieldInfo[] Fields(Type type)
        {
            if (known.TryGetValue(type, out var fields)) return fields;
            var found = new List<FieldInfo>();
            for (var t = type; t != null && t.Assembly == typeof(GameManager).Assembly; t = t.BaseType)
                foreach (var field in t.GetFields(Own))
                {
                    if (!field.IsPublic && !field.IsDefined(typeof(SerializeField), true)) continue;
                    var kind = field.FieldType.IsArray ? field.FieldType.GetElementType() : field.FieldType;
                    if (kind == typeof(SpeciesData) || kind.IsClass && kind.IsDefined(typeof(SerializableAttribute), false) && kind.Assembly == t.Assembly && !typeof(UnityEngine.Object).IsAssignableFrom(kind)) found.Add(field);
                }
            return known[type] = found.ToArray();
        }
    }
}
