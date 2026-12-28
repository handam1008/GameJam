using System.Collections.Generic;
using UnityEngine;

namespace TinyWorld
{
    public class Ladder : MonoBehaviour
    {
        static readonly List<Ladder> all = new List<Ladder>();

        public float height = 9f;

        void OnEnable() => all.Add(this);
        void OnDisable() => all.Remove(this);

        public static Ladder At(Vector3 position)
        {
            foreach (var ladder in all)
            {
                var p = ladder.transform.InverseTransformPoint(position);
                if (Mathf.Abs(p.x) < 1f && p.z > -1.2f && p.z < 0.6f && p.y > -1f && p.y < ladder.height) return ladder;
            }
            return null;
        }
    }
}
