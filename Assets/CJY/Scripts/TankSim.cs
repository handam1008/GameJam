using System;
using UnityEngine;

namespace TinyPalworld
{
    /// <summary>
    /// 비바리움 내부의 지형·액체 시뮬레이션 (렌더링과 분리된 순수 계산).
    /// 물  : 칸 사이 '가상 파이프'에 흐르는 유량을 적분하는 얕은 물 모델. 흐름·파도·출렁임이 생기고 총량이 보존됨.
    /// 꿀  : 관성이 없고 끈적한 액체. 물보다 무거워 물 밑에 깔림.
    /// 흙·모래·돌 : 재질마다 다른 안식각으로 무너짐. 젖은 흙에서는 풀이 자라 번짐.
    /// </summary>
    public class TankSim
    {
        public const int Stone = 0, Soil = 1, Sand = 2;
        public const float Margin = 0.5f;     // 벽 위쪽 여유
        const float WaveSpeed2 = 7f;          // 물결 속도의 제곱
        const float MaxSpeed = 2.6f;          // 물살의 최대 속도
        static readonly float[] Repose = { 4f, 1.5f, 0.62f }; // 돌, 흙, 모래의 최대 경사

        public int N;
        public float size, cell, wall;
        public float[][] mat = new float[3][]; // 칸별 재질 높이
        public float[][] top = new float[3][]; // 표면에 보이는 재질 비율(합 1)
        public float[] rock; // 놓은 바위가 지면 위로 막는 높이 (Vivarium이 매 프레임 갱신)
        public float[] h, water, honey, wet, grass, vx, vz;
        float[] fL, fR, fD, fU, delta;
        public bool terrainDirty = true;
        int frame;

        public TankSim(int n, float cellSize, float wallHeight) { Alloc(n, cellSize, wallHeight); }

        void Alloc(int n, float c, float w)
        {
            N = n; cell = c; size = n * c; wall = w;
            int k = n * n;
            for (int m = 0; m < 3; m++) { mat[m] = new float[k]; top[m] = new float[k]; }
            rock = new float[k]; h = new float[k]; water = new float[k]; honey = new float[k]; wet = new float[k]; grass = new float[k];
            vx = new float[k]; vz = new float[k]; delta = new float[k];
            fL = new float[k]; fR = new float[k]; fD = new float[k]; fU = new float[k];
        }

        // ---------- 좌표 ----------
        public float Pos(int i) => -size * 0.5f + size * i / (N - 1);
        public int Cell(float p) => Mathf.Clamp(Mathf.RoundToInt((p + size * 0.5f) / size * (N - 1)), 0, N - 1);
        public int Index(float x, float z) => Cell(z) * N + Cell(x);

        public float Sample(float[] a, float x, float z)
        {
            float fx = Mathf.Clamp((x + size * 0.5f) / size * (N - 1), 0, N - 1.001f), fz = Mathf.Clamp((z + size * 0.5f) / size * (N - 1), 0, N - 1.001f);
            int ix = (int)fx, iz = (int)fz, i = iz * N + ix;
            fx -= ix; fz -= iz;
            return Mathf.Lerp(Mathf.Lerp(a[i], a[i + 1], fx), Mathf.Lerp(a[i + N], a[i + N + 1], fx), fz);
        }

        public float Ground(float x, float z) => Sample(h, x, z);
        public float WaterDepth(float x, float z) => Sample(water, x, z);
        public float Surface(float x, float z) => Sample(h, x, z) + Sample(honey, x, z) + Sample(water, x, z) + (WaterDepth(x, z) + Sample(honey, x, z) > 0.03f ? Sample(rock, x, z) : 0);
        public int TopOf(int i) => top[Sand][i] > top[Soil][i] ? (top[Sand][i] > top[Stone][i] ? Sand : Stone) : (top[Soil][i] >= top[Stone][i] ? Soil : Stone);
        public float Volume(float[] a) { double s = 0; foreach (var v in a) s += v; return (float)(s * cell * cell); }

        // ---------- 초기 지형 / 확장 ----------
        public void Starter()
        {
            for (int z = 0; z < N; z++)
                for (int x = 0; x < N; x++)
                {
                    int i = z * N + x;
                    float px = Pos(x) / size * 2, pz = Pos(z) / size * 2;
                    float pond = Mathf.Clamp01(1 - new Vector2(px - 0.42f, pz + 0.3f).magnitude / 0.62f);
                    mat[Stone][i] = 0.3f;
                    mat[Soil][i] = Mathf.Max(0.12f, 0.75f + Mathf.PerlinNoise(px * 1.7f + 3, pz * 1.7f + 8) * 0.55f + Mathf.Clamp01(-px * 0.6f + pz * 0.4f) * 0.9f - pond * 1.7f);
                    top[Soil][i] = 1;
                    if (pond > 0.02f) { mat[Sand][i] = 0.08f; top[Soil][i] = 0; top[Sand][i] = 1; }
                    h[i] = mat[0][i] + mat[1][i] + mat[2][i];
                }
            for (int i = 0; i < h.Length; i++) water[i] = Mathf.Max(0, 0.95f - h[i]);
        }

        /// <summary>가운데를 유지한 채 넓힙니다. 새 가장자리는 기존 가장자리 지형을 이어 붙입니다.</summary>
        public void Resize(int n, float newWall)
        {
            var o = (TankSim)MemberwiseClone();
            o.mat = (float[][])mat.Clone(); o.top = (float[][])top.Clone();
            mat = new float[3][]; top = new float[3][];
            Alloc(n, o.cell, newWall);
            int off = (n - o.N) / 2;
            for (int z = 0; z < n; z++)
                for (int x = 0; x < n; x++)
                {
                    int ox = Mathf.Clamp(x - off, 0, o.N - 1), oz = Mathf.Clamp(z - off, 0, o.N - 1);
                    int i = z * n + x, j = oz * o.N + ox;
                    for (int m = 0; m < 3; m++) { mat[m][i] = o.mat[m][j]; top[m][i] = o.top[m][j]; }
                    h[i] = o.h[j]; wet[i] = o.wet[j]; grass[i] = o.grass[j];
                    if (ox != x - off || oz != z - off) continue; // 액체는 늘리지 않음
                    water[i] = o.water[j]; honey[i] = o.honey[j];
                }
            terrainDirty = true;
        }

        // ---------- 바위 ----------
        public void ClearRocks() => Array.Clear(rock, 0, rock.Length);

        /// <summary>타원체 바위 하나를 장애물로 새깁니다. c = 중심(비바리움 좌표), r = 반지름, yaw = 회전(도).</summary>
        public void StampRock(Vector3 c, Vector3 r, float yaw)
        {
            float cos = Mathf.Cos(yaw * Mathf.Deg2Rad), sin = Mathf.Sin(yaw * Mathf.Deg2Rad);
            ForBrush(c.x, c.z, Mathf.Max(r.x, r.z) + cell * 0.5f, (i, w) =>
            {
                float dx = Pos(i % N) - c.x, dz = Pos(i / N) - c.z;
                float lx = (dx * cos - dz * sin) / r.x, lz = (dx * sin + dz * cos) / r.z, q = 1 - lx * lx - lz * lz;
                if (q > 0) rock[i] = Mathf.Max(rock[i], c.y + r.y * Mathf.Sqrt(q) - h[i]);
            });
        }

        // ---------- 진행 ----------
        /// <summary>tiltX/Z: 등에 멘 채 움직일 때 수면이 기울어지는 정도(경사).</summary>
        public void Step(float dt, float tiltX, float tiltZ)
        {
            frame++;
            StepWater(dt, tiltX * cell, tiltZ * cell);
            StepHoney(dt);
            if (frame % 2 == 0) Slump();
        }

        void StepWater(float dt, float tx, float tz)
        {
            int n = N;
            float k = dt * WaveSpeed2, area = cell * cell, inv = dt / area;
            for (int z = 0; z < n; z++)
                for (int x = 0; x < n; x++)
                {
                    int i = z * n + x;
                    float w = water[i];
                    if (w < 1e-5f) { fL[i] = fR[i] = fD[i] = fU[i] = 0; continue; }
                    float s = h[i] + rock[i] + honey[i] + w;
                    float damp = Mathf.Lerp(0.955f, 0.996f, w * 2.5f), cap = w * cell * MaxSpeed; // 얕은 물은 바닥 마찰로 느려짐
                    float l = x > 0 ? Mathf.Clamp(fL[i] * damp + k * (s - Top(i - 1) - tx), 0, cap) : 0;
                    float r = x < n - 1 ? Mathf.Clamp(fR[i] * damp + k * (s - Top(i + 1) + tx), 0, cap) : 0;
                    float d = z > 0 ? Mathf.Clamp(fD[i] * damp + k * (s - Top(i - n) - tz), 0, cap) : 0;
                    float u = z < n - 1 ? Mathf.Clamp(fU[i] * damp + k * (s - Top(i + n) + tz), 0, cap) : 0;
                    float sum = (l + r + d + u) * inv;
                    if (sum > w) { float q = w / sum; l *= q; r *= q; d *= q; u *= q; } // 있는 물보다 많이 흘리지 않음
                    fL[i] = l; fR[i] = r; fD[i] = d; fU[i] = u;
                }
            for (int z = 0; z < n; z++)
                for (int x = 0; x < n; x++)
                {
                    int i = z * n + x;
                    float inL = x > 0 ? fR[i - 1] : 0, inR = x < n - 1 ? fL[i + 1] : 0, inD = z > 0 ? fU[i - n] : 0, inU = z < n - 1 ? fD[i + n] : 0;
                    water[i] = Mathf.Max(0, water[i] + (inL + inR + inD + inU - fL[i] - fR[i] - fD[i] - fU[i]) * inv);
                    float den = 0.5f / (cell * Mathf.Max(water[i], 0.06f));
                    vx[i] = (inL - fL[i] + fR[i] - inR) * den;
                    vz[i] = (inD - fD[i] + fU[i] - inU) * den;
                }
        }

        float Top(int i) => h[i] + rock[i] + honey[i] + water[i];

        void StepHoney(float dt)
        {
            int n = N;
            float k = dt * 0.35f / (cell * cell);
            Array.Clear(delta, 0, delta.Length);
            for (int z = 0; z < n; z++)
                for (int x = 0; x < n; x++)
                {
                    int i = z * n + x;
                    if (x < n - 1) Creep(i, i + 1, k);
                    if (z < n - 1) Creep(i, i + n, k);
                }
            for (int i = 0; i < delta.Length; i++) honey[i] = Mathf.Max(0, honey[i] + delta[i]);
        }

        void Creep(int a, int b, float k)
        {
            float d = h[a] + rock[a] + honey[a] - h[b] - rock[b] - honey[b];
            if (d < 0) { (a, b) = (b, a); d = -d; }
            if (honey[a] < 1e-4f || d < 0.012f) return; // 끈적해서 작은 기울기에서는 멈춤
            float m = Mathf.Min(k * Mathf.Min(honey[a], 0.5f) * (d - 0.012f), honey[a] * 0.22f, d * 0.22f);
            delta[a] -= m; delta[b] += m;
        }

        void Slump()
        {
            int n = N; bool moved = false;
            for (int z = 0; z < n; z++)
                for (int x = 0; x < n; x++)
                {
                    int i = z * n + x;
                    if (x < n - 1) moved |= Slide(i, i + 1, -1);
                    if (z < n - 1) moved |= Slide(i, i + n, -1);
                }
            if (moved) terrainDirty = true;
        }

        bool Slide(int a, int b, float limitOverride, float rate = 0.24f)
        {
            float d = h[a] - h[b];
            if (d < 0) { (a, b) = (b, a); d = -d; }
            int m = TopOf(a);
            float lim = (limitOverride >= 0 ? limitOverride : Repose[m]) * cell;
            if (d <= lim + 1e-4f) return false;
            float v = Mathf.Min((d - lim) * rate, mat[m][a]);
            if (v < 1e-5f) { if (mat[m][a] < 1e-4f) FixTop(a); return false; }
            mat[m][a] -= v; h[a] -= v;
            Deposit(b, m, v);
            return true;
        }

        void Deposit(int i, int m, float v)
        {
            mat[m][i] += v; h[i] += v;
            float k = Mathf.Clamp01(v * 14);
            for (int j = 0; j < 3; j++) top[j][i] = Mathf.Lerp(top[j][i], j == m ? 1 : 0, k);
            if (m != Soil || v > 0.02f) grass[i] *= 1 - k;
        }

        void FixTop(int i)
        {
            int best = mat[Sand][i] > 0.01f ? Sand : mat[Soil][i] > 0.01f ? Soil : Stone;
            for (int j = 0; j < 3; j++) top[j][i] = j == best ? 1 : 0;
            if (best != Soil) grass[i] = 0;
        }

        /// <summary>습기와 풀. 0.5초마다 호출.</summary>
        public void Grow(System.Random rng)
        {
            int n = N;
            for (int z = 0; z < n; z++)
                for (int x = 0; x < n; x++)
                {
                    int i = z * n + x;
                    float near = 0, seed = 0;
                    if (x > 0) { near = wet[i - 1]; seed = grass[i - 1]; }
                    if (x < n - 1) { near = Mathf.Max(near, wet[i + 1]); seed = Mathf.Max(seed, grass[i + 1]); }
                    if (z > 0) { near = Mathf.Max(near, wet[i - n]); seed = Mathf.Max(seed, grass[i - n]); }
                    if (z < n - 1) { near = Mathf.Max(near, wet[i + n]); seed = Mathf.Max(seed, grass[i + n]); }
                    float target = water[i] > 0.015f ? 1 : near * (top[Stone][i] > 0.5f ? 0.6f : 0.94f);
                    wet[i] = Mathf.MoveTowards(wet[i], target, target > wet[i] ? 0.12f : 0.02f);

                    bool fertile = top[Soil][i] > 0.6f && honey[i] < 0.03f;
                    if (!fertile || water[i] > 0.45f) grass[i] = Mathf.Max(0, grass[i] - 0.15f);
                    else if (grass[i] > 0) grass[i] = Mathf.MoveTowards(grass[i], wet[i] > 0.35f ? 1 : 0.3f, 0.03f);
                    else if (wet[i] > 0.35f && water[i] < 0.12f && seed > 0.6f && rng.NextDouble() < 0.05) grass[i] = 0.08f;
                }
            terrainDirty = true;
        }

        // ---------- 브러시 ----------
        void ForBrush(float px, float pz, float radius, Action<int, float> act)
        {
            int r = Mathf.CeilToInt(radius / size * (N - 1)), cx = Cell(px), cz = Cell(pz);
            for (int z = Mathf.Max(0, cz - r); z <= Mathf.Min(N - 1, cz + r); z++)
                for (int x = Mathf.Max(0, cx - r); x <= Mathf.Min(N - 1, cx + r); x++)
                {
                    float q = 1 - (new Vector2(Pos(x) - px, Pos(z) - pz).sqrMagnitude) / (radius * radius);
                    if (q > 0) act(z * N + x, q * q);
                }
        }

        float BrushArea(float px, float pz, float radius)
        {
            float s = 0;
            ForBrush(px, pz, radius, (i, w) => s += w);
            return s * cell * cell;
        }

        /// <summary>부피(m³)만큼 뿌립니다. target: 0~2 지형, 3 물, 4 꿀. 실제로 들어간 부피를 돌려줍니다.</summary>
        public float Add(int target, float px, float pz, float radius, float volume)
        {
            float area = BrushArea(px, pz, radius);
            if (area <= 0) return 0;
            float per = volume / area, placed = 0;
            ForBrush(px, pz, radius, (i, w) =>
            {
                float v = Mathf.Min(per * w, wall - Margin - Top(i));
                if (v <= 0) return;
                if (target < 3) { Deposit(i, target, v); terrainDirty = true; }
                else if (target == 3) water[i] += v;
                else honey[i] += v;
                placed += v;
            });
            return placed * cell * cell;
        }

        /// <summary>표면 재질을 파냅니다. 재질별로 파낸 부피를 돌려줍니다.</summary>
        public float[] Dig(float px, float pz, float radius, float volume)
        {
            var got = new float[3];
            float area = BrushArea(px, pz, radius);
            if (area <= 0) return got;
            float per = volume / area;
            ForBrush(px, pz, radius, (i, w) =>
            {
                float left = Mathf.Min(per * w, h[i] - 0.1f); // 바닥 한 겹은 남김
                for (int guard = 0; guard < 3 && left > 1e-5f; guard++)
                {
                    int m = TopOf(i);
                    float v = Mathf.Min(left, mat[m][i]);
                    mat[m][i] -= v; h[i] -= v; left -= v; got[m] += v;
                    if (mat[m][i] < 1e-4f) FixTop(i);
                }
                grass[i] *= 1 - w * 0.5f;
            });
            for (int m = 0; m < 3; m++) got[m] *= cell * cell;
            terrainDirty = true;
            return got;
        }

        /// <summary>액체를 빨아들입니다. x = 물, y = 꿀 부피.</summary>
        public Vector2 Suck(float px, float pz, float radius, float volume)
        {
            float area = BrushArea(px, pz, radius), a = 0, b = 0;
            if (area <= 0) return Vector2.zero;
            float per = volume / area;
            ForBrush(px, pz, radius, (i, w) =>
            {
                float v = Mathf.Min(per * w, water[i]);
                water[i] -= v; a += v;
                float q = Mathf.Min(per * w - v, honey[i]);
                honey[i] -= q; b += q;
            });
            return new Vector2(a, b) * cell * cell;
        }

        public void Smooth(float px, float pz, float radius)
        {
            ForBrush(px, pz, radius, (i, w) =>
            {
                if (i % N < N - 1) Slide(i, i + 1, 0, 0.2f * w);
                if (i / N < N - 1) Slide(i, i + N, 0, 0.2f * w);
            });
            terrainDirty = true;
        }

        /// <summary>풀을 심고 새로 심은 칸 수를 돌려줍니다.</summary>
        public int Seed(float px, float pz, float radius, int maxCells)
        {
            int c = 0;
            ForBrush(px, pz, radius, (i, w) =>
            {
                if (c >= maxCells || grass[i] > 0.3f || top[Soil][i] < 0.6f || water[i] > 0.3f) return;
                grass[i] = 0.4f; c++;
            });
            if (c > 0) terrainDirty = true;
            return c;
        }

        /// <summary>총량을 바꾸지 않고 수면을 눌러 물결을 만듭니다.</summary>
        public void Ripple(float px, float pz, float amount)
        {
            int x = Cell(px), z = Cell(pz), i = z * N + x;
            if (x < 1 || z < 1 || x > N - 2 || z > N - 2) return;
            float a = Mathf.Min(amount, water[i] * 0.4f);
            water[i] -= a;
            water[i - 1] += a / 4; water[i + 1] += a / 4; water[i - N] += a / 4; water[i + N] += a / 4;
        }

        /// <summary>샘: 가장 깊은 곳에서 물을 퍼 올려 (x,z)로 내보냅니다. 총량은 그대로입니다.</summary>
        public bool Pump(float px, float pz, float volume, System.Random rng)
        {
            int best = -1; float depth = 0.25f;
            for (int k = 0; k < 40; k++)
            {
                int i = rng.Next(water.Length);
                if (water[i] <= depth) continue;
                if (new Vector2(Pos(i % N) - px, Pos(i / N) - pz).sqrMagnitude < 1.2f) continue;
                depth = water[i]; best = i;
            }
            if (best < 0) return false;
            float got = Suck(Pos(best % N), Pos(best / N), cell * 4, volume).x;
            float put = Add(3, px, pz, cell * 2.2f, got);
            if (put < got) water[best] += (got - put) / (cell * cell);
            return put > 0;
        }

        // ---------- 되돌리기 ----------
        public float[][] Snapshot()
        {
            var src = Fields();
            var s = new float[src.Length][];
            for (int i = 0; i < src.Length; i++) s[i] = (float[])src[i].Clone();
            return s;
        }

        public bool Restore(float[][] s)
        {
            var dst = Fields();
            if (s[0].Length != dst[0].Length) return false;
            for (int i = 0; i < dst.Length; i++) Array.Copy(s[i], dst[i], dst[i].Length);
            foreach (var f in new[] { fL, fR, fD, fU }) Array.Clear(f, 0, f.Length);
            terrainDirty = true;
            return true;
        }

        float[][] Fields() => new[] { mat[0], mat[1], mat[2], top[0], top[1], top[2], h, water, honey, wet, grass };
    }
}
