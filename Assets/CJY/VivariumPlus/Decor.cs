using System.Collections.Generic;
using System.Linq;
using TinyWorld;
using UnityEngine;

namespace VivariumPlus
{
    /// <summary>높이까지 정한 환경물. Copy()가 얕은 복사라 되돌리기에도 높이가 남는다.</summary>
    public class DecorProp : PlacedProp
    {
        public new float lift;

        public static DecorProp From(PlacedProp p) => p as DecorProp ?? new DecorProp
        {
            data = p.data, x = p.x, z = p.z, yaw = p.yaw, scale = p.scale, growth = p.growth
        };
    }

    public enum DecorGroup { Ground, Plants, Structures, Mood }

    public struct WorldScore
    {
        public int kinds;
        public float green, comfort;
        public float Total => Mathf.Clamp01(kinds / (float)Decor.KindsGoal) * 0.4f + Mathf.Clamp01(green / Decor.GreenGoal) * 0.2f + comfort * 0.4f;
    }

    public static class Decor
    {
        public const int KindsGoal = 8;
        public const float GreenGoal = 0.5f;
        public const float MinLift = -0.6f, MaxLift = 1.2f;

        static readonly Dictionary<PropData, float> footprints = new Dictionary<PropData, float>();

        public static DecorGroup GroupOf(PropData p) =>
            p.tree || p.flower || p.grows || p.floats && p.element == Element.Water ? DecorGroup.Plants : DecorGroup.Structures;

        /// <summary>바닥에서 차지하는 반지름. 나무는 잎이 넓으니 줄기만 센다.</summary>
        public static float Footprint(PropData data)
        {
            if (footprints.TryGetValue(data, out float radius)) return radius;
            var size = Vector3.zero;
            foreach (var r in data.model.GetComponentsInChildren<Renderer>()) size = Vector3.Max(size, r.bounds.extents + Abs(r.bounds.center - data.model.transform.position));
            float wide = Mathf.Max(size.x, size.z);
            return footprints[data] = data.tree ? Mathf.Min(0.32f / data.tankScale, wide * 0.4f) : wide * 0.6f;
        }

        static Vector3 Abs(Vector3 v) => new Vector3(Mathf.Abs(v.x), Mathf.Abs(v.y), Mathf.Abs(v.z));

        public static float Radius(PropData data, float scale) => Footprint(data) * data.tankScale * scale;

        public static PlacedProp Overlap(IEnumerable<PlacedProp> props, PropData data, float x, float z, float scale, float lift, PlacedProp ignore)
        {
            foreach (var p in props)
            {
                if (p == ignore || p.data.floats != data.floats) continue;
                // 높이를 다르게 하면 위아래로 쌓을 수 있다.
                if (Mathf.Abs(((p as DecorProp)?.lift ?? 0f) - lift) > 0.35f) continue;
                float near = (Radius(p.data, p.scale) + Radius(data, scale)) * 0.8f;
                if ((new Vector2(p.x - x, p.z - z)).sqrMagnitude < near * near) return p;
            }
            return null;
        }

        public static WorldScore Score(Vivarium home)
        {
            var residents = home.Residents.ToList();
            return new WorldScore
            {
                kinds = home.Props.Select(p => p.data).Distinct().Count(),
                green = home.Stats.grass + home.Stats.water,
                comfort = residents.Count == 0 ? 0f : residents.Average(c => home.Comfort(c.species))
            };
        }
    }
}
