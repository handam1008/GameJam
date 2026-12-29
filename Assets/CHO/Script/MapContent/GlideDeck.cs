using System;
using UnityEngine;

namespace TinyWorld
{
    public static class GlideDeck
    {
        const float Reach = 7f, Floor = 0.2f;

        public static bool Holds(Vector3 at) => Array.Exists(WorldLayout.Places, place =>
            place.kind == "glide" && (place.position - new Vector2(at.x, at.z)).sqrMagnitude < Reach * Reach
            && at.y > WorldLayout.Height(place.position.x, place.position.y) + Floor);
    }
}
