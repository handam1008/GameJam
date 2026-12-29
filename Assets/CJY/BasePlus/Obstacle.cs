using System.Collections.Generic;
using SnailPlus;
using TinyWorld;
using UnityEngine;

namespace BasePlus
{
    /// 달팽이가 지나갈 수 없는 환경물의 바닥 자리. 모델에서 달팽이 키보다 낮은 부분만 재므로 높은 나뭇잎 밑으로는 지나간다.
    public static class Obstacle
    {
        const float Low = 0.6f, Snug = 0.9f;

        /// 달팽이가 밟거나 헤치고 지나가는 것
        static readonly HashSet<string> Soft = new HashSet<string>
        {
            "Nature_Daisy", "Nature_Tulip", "Nature_Fern", "Nature_Reed", "Nature_Weed", "Nature_Lily", "Nature_Branch"
        };

        static readonly Dictionary<(PropData, GameObject), Foot[]> known = new Dictionary<(PropData, GameObject), Foot[]>();

        public static Foot[] InTank(PropData data) => Of(data, data.model);
        public static Foot[] Outside(PropData data) => Of(data, TankNature.Wild(data));

        static Foot[] Of(PropData data, GameObject model)
        {
            if (known.TryGetValue((data, model), out var feet)) return feet;
            return known[(data, model)] = Soft.Contains(data.name) ? new Foot[0] : data.name == "Nature_Arch" ? Pillars(data) : Measure(model);
        }

        /// 아치는 가운데로 지나갈 수 있어야 하므로 두 기둥만 막는다.
        static Foot[] Pillars(PropData data)
        {
            var feet = new Foot[data.solids.Length];
            for (int i = 0; i < feet.Length; i++)
            {
                var s = data.solids[i];
                feet[i] = new Foot { centre = new Vector2(s.center.x, s.center.z), half = new Vector2(s.radius.x, s.radius.z), height = s.center.y + s.radius.y };
            }
            return feet;
        }

        static Foot[] Measure(GameObject model)
        {
            Vector2 min = Vector2.positiveInfinity, max = Vector2.negativeInfinity;
            float top = 0f;
            var home = model.transform.worldToLocalMatrix;
            foreach (var filter in model.GetComponentsInChildren<MeshFilter>())
            {
                var mesh = filter.sharedMesh;
                if (mesh == null || !mesh.isReadable) continue;
                var matrix = home * filter.transform.localToWorldMatrix;
                foreach (var v in mesh.vertices)
                {
                    var p = matrix.MultiplyPoint3x4(v);
                    top = Mathf.Max(top, p.y);
                    if (p.y > Low) continue;
                    min = Vector2.Min(min, new Vector2(p.x, p.z));
                    max = Vector2.Max(max, new Vector2(p.x, p.z));
                }
            }
            if (min.x > max.x) return new Foot[0];
            return new[] { new Foot { centre = (min + max) * 0.5f, half = Vector2.Max((max - min) * (0.5f * Snug), Vector2.one * 0.08f), height = top } };
        }
    }
}
