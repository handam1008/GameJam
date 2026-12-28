using UnityEngine;

namespace TinyWorld
{
    /// 비바리움 하나의 땅과 물. 칸마다 흙 높이와 물 깊이를 기억한다.
    public class Terrarium
    {
        public const int Size = 49;
        public const float Extent = 14f;
        public const float Cell = Extent * 2f / (Size - 1);
        public const float MinSoil = -0.6f, MaxSoil = 2.4f;
        const float MaxStep = 0.38f;       // 이웃 칸과의 흙 높이 차. 넘으면 무너진다 (걸어 오를 수 있는 경사)
        const float Film = 0.05f;          // 이만큼은 흐르지 않고 남는다
        const float WaterLimit = 90f;      // 한 병에 담을 수 있는 물의 양
        const float WaterRadius = 13.2f;

        // 들어오는 곳과 나가는 돌 주변은 평평하게 둔다.
        static readonly Vector2 Entry = new Vector2(0f, -9.5f), Exit = new Vector2(6.8f, -8.4f);

        readonly float[] soil = new float[Size * Size], water = new float[Size * Size];

        public Terrarium()
        {
            // 처음부터 얕은 연못 하나가 있다.
            var pond = new Vector2(-4.2f, 1.5f);
            for (int i = 0; i < soil.Length; i++)
            {
                float depth = 0.55f * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(1f, 3.6f, Vector2.Distance(At(i), pond))));
                soil[i] = -depth;
                water[i] = Mathf.Max(0f, depth - 0.25f);
            }
        }

        public static Vector2 At(int index) => new Vector2(index % Size * Cell - Extent, index / Size * Cell - Extent);
        public float Soil(int index) => soil[index];
        public float Water(int index) => water[index];

        public float TotalWater
        {
            get { float sum = 0f; foreach (float w in water) sum += w; return sum * Cell * Cell; }
        }

        public float SoilAt(Vector2 p) => Sample(soil, p);
        public float WaterAt(Vector2 p) => Sample(water, p);

        static float Sample(float[] map, Vector2 p)
        {
            float x = Mathf.Clamp((p.x + Extent) / Cell, 0f, Size - 1.001f), y = Mathf.Clamp((p.y + Extent) / Cell, 0f, Size - 1.001f);
            int i = (int)y * Size + (int)x;
            float fx = x % 1f, fy = y % 1f;
            return Mathf.Lerp(Mathf.Lerp(map[i], map[i + 1], fx), Mathf.Lerp(map[i + Size], map[i + Size + 1], fx), fy);
        }

        /// 0이면 고칠 수 없는 자리, 1이면 마음껏 고칠 수 있는 자리
        static float Editable(Vector2 p) =>
            (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(10f, 12.2f, p.magnitude)))
            * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(1.4f, 3f, Vector2.Distance(p, Entry)))
            * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(1.4f, 3f, Vector2.Distance(p, Exit)));

        /// amount가 음수면 판다.
        public void AddSoil(Vector2 center, float radius, float amount)
        {
            for (int i = 0; i < soil.Length; i++)
            {
                float near = 1f - Vector2.Distance(At(i), center) / radius;
                if (near > 0f) soil[i] += amount * Mathf.SmoothStep(0f, 1f, near);
            }
            for (int pass = 0; pass < 4; pass++)
                for (int i = 0; i < soil.Length; i++)
                {
                    if (i % Size < Size - 1) Crumble(i, i + 1);
                    if (i + Size < soil.Length) Crumble(i, i + Size);
                }
            for (int i = 0; i < soil.Length; i++)
            {
                float limit = Editable(At(i));
                soil[i] = Mathf.Clamp(soil[i], MinSoil * limit, MaxSoil * limit);
            }
        }

        void Crumble(int a, int b)
        {
            float difference = soil[a] - soil[b], extra = Mathf.Abs(difference) - MaxStep;
            if (extra <= 0f) return;
            float move = Mathf.Sign(difference) * extra * 0.5f;
            soil[a] -= move;
            soil[b] += move;
        }

        /// amount가 음수면 빨아들인다. 병이 물로 가득 차면 false.
        public bool AddWater(Vector2 center, float radius, float amount)
        {
            if (amount > 0f && TotalWater >= WaterLimit) return false;
            for (int i = 0; i < water.Length; i++)
            {
                var p = At(i);
                float near = 1f - Vector2.Distance(p, center) / radius;
                if (near > 0f && p.magnitude < WaterRadius) water[i] = Mathf.Max(0f, water[i] + amount * Mathf.SmoothStep(0f, 1f, near));
            }
            return true;
        }

        /// 물을 낮은 곳으로 한 번 흘린다. 물의 양은 변하지 않는다. 가장 많이 움직인 양을 돌려준다.
        public float Flow()
        {
            float most = 0f;
            for (int i = 0; i < water.Length; i++)
            {
                if (At(i).magnitude >= WaterRadius) continue;
                if (i % Size < Size - 1) most = Mathf.Max(most, Flow(i, i + 1));
                if (i + Size < water.Length) most = Mathf.Max(most, Flow(i, i + Size));
            }
            return most;
        }

        float Flow(int a, int b)
        {
            if (At(b).magnitude >= WaterRadius) return 0f;
            float move = (soil[a] + water[a] - soil[b] - water[b]) * 0.25f;
            move = Mathf.Clamp(move, -Mathf.Max(0f, water[b] - Film), Mathf.Max(0f, water[a] - Film));
            water[a] -= move;
            water[b] += move;
            return Mathf.Abs(move);
        }
    }
}
