using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace TinyWorld
{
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
        const float StackGap = 0.35f;

        static readonly Dictionary<PropData, float> footprints = new Dictionary<PropData, float>();

        static float Footprint(PropData data)
        {
            if (footprints.TryGetValue(data, out float radius)) return radius;
            var origin = data.model.transform.position;
            float wide = 0f;
            foreach (var r in data.model.GetComponentsInChildren<Renderer>())
            {
                var off = r.bounds.center - origin;
                wide = Mathf.Max(wide, r.bounds.extents.x + Mathf.Abs(off.x), r.bounds.extents.z + Mathf.Abs(off.z));
            }
            return footprints[data] = data.tree ? Mathf.Min(0.32f / data.tankScale, wide * 0.4f) : wide * 0.6f;
        }

        public static float Radius(PropData data, float scale) => Footprint(data) * data.tankScale * scale;

        public static bool Overlaps(IEnumerable<PlacedProp> props, PropData data, float x, float z, float scale, float lift, PlacedProp ignore) =>
            props.Any(p =>
            {
                if (p == ignore || p.data.floats != data.floats || Mathf.Abs(p.lift - lift) > StackGap) return false;
                float near = (Radius(p.data, p.scale) + Radius(data, scale)) * 0.8f;
                return new Vector2(p.x - x, p.z - z).sqrMagnitude < near * near;
            });

        public static WorldScore Score(Vivarium home) => new WorldScore
        {
            kinds = home.Props.Select(p => p.data).Distinct().Count(),
            green = home.Stats.grass + home.Stats.water,
            comfort = home.Residents.Select(c => home.Comfort(c.species)).DefaultIfEmpty(0f).Average()
        };
    }
}
