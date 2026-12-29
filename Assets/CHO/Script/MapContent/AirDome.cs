using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace TinyWorld
{
    /// <summary>바다 밑에서 공기가 찬 큰 방울. 안에서는 헤엄치지 않고 땅에서처럼 걷는다.</summary>
    public static class AirDome
    {
        struct Dome { public Vector3 centre; public float radius, height; }

        // 맵에 보이는 방울과 같은 크기다
        static readonly (string kind, float radius, float height)[] Sizes = { ("city", 38f, 16.4f), ("palace", 23.5f, 18.5f) };

        // 물이 빠진 곳. 수면 아래지만 마른 땅처럼 다룬다
        static readonly List<(Vector2 centre, float radius)> dry = new List<(Vector2, float)>();

        static WorldLayout.Place[] read;
        static Dome[] domes;

        /// <summary>방울 밖이면 0, 안쪽으로 조금만 들어가도 1</summary>
        public static float Inside(Vector3 at)
        {
            if (read != WorldLayout.Places) Read();
            float most = 0f;
            foreach (var dome in domes)
            {
                Vector3 away = at - dome.centre;
                if (away.y < -4f || away.y > dome.height) continue;
                away = new Vector3(away.x / dome.radius, Mathf.Max(0f, away.y) / dome.height, away.z / dome.radius);
                most = Mathf.Max(most, Mathf.Clamp01((1f - away.magnitude) * 8f));
            }
            return most;
        }

        public static bool Holds(Vector3 at) => Dry(at) || Inside(at) > 0f;

        public static bool Dry(Vector3 at)
        {
            foreach (var place in dry)
                if ((new Vector2(at.x, at.z) - place.centre).sqrMagnitude < place.radius * place.radius) return true;
            return false;
        }

        public static void Drain(Vector2 centre, float radius) => dry.Add((centre, radius));
        public static void Fill(Vector2 centre) => dry.RemoveAll(d => d.centre == centre);

        static void Read()
        {
            read = WorldLayout.Places;
            domes = read.SelectMany(p => Sizes.Where(s => s.kind == p.kind).Select(s => new Dome
            {
                centre = new Vector3(p.position.x, WorldLayout.Height(p.position.x, p.position.y) - 0.3f, p.position.y), radius = s.radius, height = s.height
            })).ToArray();
        }
    }
}
