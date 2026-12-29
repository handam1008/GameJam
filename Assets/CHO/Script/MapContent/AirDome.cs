using UnityEngine;

namespace TinyWorld
{
    public static class AirDome
    {
        public static bool Holds(Vector3 at) => Depth(at) > 0f;

        public static float Depth(Vector3 at)
        {
            float deepest = 0f;
            foreach (var place in WorldLayout.Places)
            {
                float height = Height(place.kind);
                if (height == 0f) continue;
                float reach = Hazards.AirReach(place.kind);
                var flat = (new Vector2(at.x, at.z) - place.position) / reach;
                if (flat.sqrMagnitude >= 1f) continue;
                float up = Mathf.Max(0f, at.y - WorldLayout.Height(place.position.x, place.position.y)) / height;
                deepest = Mathf.Max(deepest, 1f - Mathf.Sqrt(flat.sqrMagnitude + up * up));
            }
            return deepest;
        }

        static float Height(string kind) => kind == "city" ? 16.4f : kind == "palace" ? 18.5f : 0f;
    }
}
