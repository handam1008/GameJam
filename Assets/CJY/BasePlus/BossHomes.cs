using TinyWorld;
using UnityEngine;

namespace BasePlus
{
    /// 우두머리는 나올 자리를 고를 때 지역을 따지지 않아서, 경계 가까이 사는 것은 옆 지역에서 나오기도 한다.
    /// 그런 우두머리만 나오는 범위를 자기 지역 안으로 줄이고, 자리가 너무 좁으면 가운데를 안쪽으로 옮긴다.
    public static class BossHomes
    {
        // Stroll은 나온 자리에서 어슬렁거리는 거리, Move는 가운데를 옮길 수 있는 거리
        const float Stroll = 7f, Smallest = 3f, Move = 16f, Grid = 2f;

        /// 달팽이가 나오기 전, 씬이 열리자마자 부른다.
        public static void Settle()
        {
            foreach (var zone in WildZone.All)
            {
                if (string.IsNullOrEmpty(zone.alphaName)) continue;
                var at = zone.transform.position;
                string home = WorldLayout.RegionAt(at.x, at.z).key;
                if (Clear(at, home, zone.radius) >= zone.radius) continue;
                float reach = zone.radius + Stroll, clear = Clear(at, home, reach);
                if (clear < Smallest + Stroll) (at, clear) = Inside(at, home, reach);
                zone.transform.position = at;
                zone.radius = Mathf.Max(1f, clear - Stroll);
            }
        }

        /// 다른 지역까지의 거리. 멀면 reach
        static float Clear(Vector3 at, string home, float reach)
        {
            float best = reach;
            for (float x = -reach; x <= reach; x += Grid)
                for (float z = -reach; z <= reach; z += Grid)
                {
                    float far = Mathf.Sqrt(x * x + z * z);
                    if (far < best && WorldLayout.RegionAt(at.x + x, at.z + z).key != home) best = far;
                }
            return best;
        }

        /// 원래 자리에서 멀지 않으면서 지역 안쪽인, 설 수 있는 곳
        static (Vector3, float) Inside(Vector3 at, string home, float reach)
        {
            var best = at;
            float widest = Clear(at, home, reach), score = widest;
            for (float x = -Move; x <= Move; x += Grid * 2f)
                for (float z = -Move; z <= Move; z += Grid * 2f)
                {
                    float px = at.x + x, pz = at.z + z;
                    if (WorldLayout.RegionAt(px, pz).key != home || !WorldLayout.CanStand(px, pz)) continue;
                    float clear = Clear(new Vector3(px, 0f, pz), home, reach), worth = clear - Mathf.Sqrt(x * x + z * z) * 0.3f;
                    if (worth <= score) continue;
                    (score, widest) = (worth, clear);
                    best = WorldLayout.OnGround(new Vector2(px, pz), 0.05f);
                }
            return (best, widest);
        }
    }
}
