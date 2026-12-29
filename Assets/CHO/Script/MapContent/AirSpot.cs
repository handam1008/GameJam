using System.Collections.Generic;
using UnityEngine;

namespace TinyWorld
{
    /// <summary>가까이 있으면 숨이 차는 공기 방울 자리.</summary>
    public class AirSpot : MonoBehaviour
    {
        static readonly List<AirSpot> all = new List<AirSpot>();

        public float radius = 5f;

        public static bool Near(Vector3 at)
        {
            foreach (var spot in all)
                if ((spot.transform.position - at).sqrMagnitude < spot.radius * spot.radius) return true;
            return false;
        }

        void OnEnable() => all.Add(this);
        void OnDisable() => all.Remove(this);
    }
}
