using System.Collections.Generic;
using TinyWorld;
using UnityEngine;

namespace BasePlus
{
    /// 물을 이어진 덩어리로 나눈다. 지도 끝까지 이어지면 바다와 강, 늪에 갇혀 있으면 독웅덩이다.
    public static class WaterMap
    {
        enum Kind : byte { None, Open, Poison, Pond }

        static Kind[] kinds;
        static int columns, rows;

        static int Index(float x, float z) =>
            Mathf.Clamp(Mathf.RoundToInt((z - WorldLayout.Origin.y) / WorldLayout.Cell), 0, rows - 1) * columns
            + Mathf.Clamp(Mathf.RoundToInt((x - WorldLayout.Origin.x) / WorldLayout.Cell), 0, columns - 1);

        static Vector2 Point(int i) => WorldLayout.Origin + new Vector2(i % columns, i / columns) * WorldLayout.Cell;

        public static void Build()
        {
            columns = WorldLayout.Columns;
            rows = WorldLayout.Rows;
            kinds = new Kind[columns * rows];
            var seen = new bool[kinds.Length];
            var body = new List<int>();
            for (int start = 0; start < kinds.Length; start++)
            {
                if (seen[start] || !IsWater(start)) continue;
                body.Clear();
                body.Add(start);
                seen[start] = true;
                bool open = false;
                int swamp = 0;
                for (int k = 0; k < body.Count; k++)
                {
                    int i = body[k], x = i % columns, z = i / columns;
                    var at = Point(i);
                    if (WorldLayout.RegionAt(at.x, at.y).key == "swamp") swamp++;
                    if (x == 0 || z == 0 || x == columns - 1 || z == rows - 1) open = true;
                    if (x > 0) Visit(i - 1);
                    if (x < columns - 1) Visit(i + 1);
                    if (z > 0) Visit(i - columns);
                    if (z < rows - 1) Visit(i + columns);
                }
                var kind = open ? Kind.Open : swamp * 2 > body.Count ? Kind.Poison : Kind.Pond;
                foreach (int i in body) kinds[i] = kind;
            }

            void Visit(int i)
            {
                if (seen[i] || !IsWater(i)) return;
                seen[i] = true;
                body.Add(i);
            }
        }

        static bool IsWater(int i)
        {
            var at = Point(i);
            return WorldLayout.SurfaceAt(at.x, at.y) == Surface.Water;
        }

        /// 이 자리에서 위험을 따질 때 써야 할 지역 이름. 바꿀 것이 없으면 null
        public static string HazardRegion(Vector3 at, string region)
        {
            var kind = kinds[Index(at.x, at.z)];
            if (kind == Kind.None) return null;
            bool wet = at.y < WorldLayout.WaterLevel + 0.1f;
            if (kind == Kind.Poison && wet) return region == "swamp" ? null : "swamp";
            return region == "swamp" || region == "fire" && wet ? "water" : null;
        }
    }

    /// 위험 판정(Hazards, 0)은 지역 이름만 본다. 판정하는 동안만 이름을 실제 물에 맞게 바꾼다.
    [DefaultExecutionOrder(-1)]
    public class WaterBefore : MonoBehaviour
    {
        static int swapped = -1;
        static string original;

        void Awake() => WaterMap.Build();

        void Update()
        {
            Restore();
            var at = GameManager.Instance.player.transform.position;
            string key = WorldLayout.RegionAt(at.x, at.z).key;
            string wanted = WaterMap.HazardRegion(at, key);
            if (wanted == null) return;
            var regions = WorldLayout.Regions;
            for (int i = 0; i < regions.Length; i++)
                if (regions[i].key == key) { swapped = i; break; }
            original = key;
            regions[swapped].key = wanted;
        }

        public static void Restore()
        {
            if (swapped < 0) return;
            WorldLayout.Regions[swapped].key = original;
            swapped = -1;
        }

        void OnDisable() => Restore();
    }

    [DefaultExecutionOrder(1)]
    public class WaterAfter : MonoBehaviour
    {
        void Update() => WaterBefore.Restore();
    }
}
