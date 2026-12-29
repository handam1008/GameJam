using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace TinyWorld
{
    /// <summary>여러 모양을 재질별 한 덩어리로 모은다. 색은 꼭짓점에 칠해서 건물 하나가 재질 몇 개로 끝난다.</summary>
    sealed partial class Kit
    {
        sealed class Skin
        {
            public readonly List<Vector3> points = new List<Vector3>(), normals = new List<Vector3>();
            public readonly List<Color32> tones = new List<Color32>();
            public readonly List<int> faces = new List<int>();
        }

        readonly Dictionary<string, Skin> skins = new Dictionary<string, Skin>();
        Matrix4x4 place = Matrix4x4.identity, turn = Matrix4x4.identity;
        Skin skin;
        Color tone = Color.white;

        public Kit() { Use("paint", "FFFFFF"); }

        static readonly Dictionary<string, Color> hexes = new Dictionary<string, Color>();
        public static Color Hex(string code)
        {
            if (!hexes.TryGetValue(code, out var color)) hexes[code] = color = Big.Hex(code);
            return color;
        }

        public Kit Use(string material, string hex = null)
        {
            if (!skins.TryGetValue(material, out skin)) skins[material] = skin = new Skin();
            tone = hex != null ? Hex(hex) : material.StartsWith("glow") ? Color.white : tone;
            return this;
        }

        public Kit Tint(string hex, float shade = 1f)
        {
            tone = Hex(hex) * shade;
            return this;
        }

        public static Color Mix(string a, string b, float t) => Color.Lerp(Hex(a), Hex(b), t);

        public Kit Within(Vector3 position, Vector3 euler, Vector3 scale, Action build)
        {
            var before = (place, turn);
            place *= Matrix4x4.TRS(position, Quaternion.Euler(euler), scale);
            turn = place.inverse.transpose;
            build();
            (place, turn) = before;
            return this;
        }

        public Kit Within(Vector3 position, float yaw, Action build) => Within(position, new Vector3(0f, yaw, 0f), Vector3.one, build);

        int Point(Vector3 p, Vector3 n, Color c)
        {
            skin.points.Add(place.MultiplyPoint3x4(p));
            skin.normals.Add(turn.MultiplyVector(n).normalized);
            c.a = 1f;
            skin.tones.Add(c.linear);
            return skin.points.Count - 1;
        }

        void Face(int a, int b, int c)
        {
            var normal = Vector3.Cross(skin.points[b] - skin.points[a], skin.points[c] - skin.points[a]);
            if (normal.sqrMagnitude < 1e-14f) return;
            bool flip = Vector3.Dot(normal, skin.normals[a] + skin.normals[b] + skin.normals[c]) < 0f;
            skin.faces.Add(a);
            skin.faces.Add(flip ? c : b);
            skin.faces.Add(flip ? b : c);
        }

        void Four(int a, int b, int c, int d) { Face(a, b, c); Face(a, c, d); }

        // 모서리를 깎은 상자. top은 윗면을 줄이는 비율
        public Kit Box(Vector3 center, Vector3 size, Vector3 euler = default, float bevel = -1f, float top = 1f, float topZ = -1f)
        {
            if (bevel < 0f) bevel = Mathf.Min(0.07f, Mathf.Min(size.x, Mathf.Min(size.y, size.z)) * 0.24f);
            var spin = Quaternion.Euler(euler);
            var corner = new Vector3[8];
            for (int i = 0; i < 8; i++)
            {
                float x = (i & 1) == 0 ? -0.5f : 0.5f, y = (i & 2) == 0 ? -0.5f : 0.5f, z = (i & 4) == 0 ? -0.5f : 0.5f;
                if (y > 0f) { x *= top; z *= topZ < 0f ? top : topZ; }
                corner[i] = center + spin * new Vector3(x * size.x, y * size.y, z * size.z);
            }
            return Block(corner, bevel);
        }

        static readonly int[][] sides = { new[] { 0, 2, 6, 4 }, new[] { 1, 3, 7, 5 }, new[] { 0, 1, 5, 4 }, new[] { 2, 3, 7, 6 }, new[] { 0, 1, 3, 2 }, new[] { 4, 5, 7, 6 } };

        public Kit Block(Vector3[] corner, float bevel)
        {
            var middle = corner.Aggregate(Vector3.zero, (s, v) => s + v) / 8f;
            var id = new int[6, 8];
            for (int f = 0; f < 6; f++)
            {
                var loop = sides[f];
                var normal = Vector3.Cross(corner[loop[2]] - corner[loop[0]], corner[loop[3]] - corner[loop[1]]).normalized;
                var face = (corner[loop[0]] + corner[loop[1]] + corner[loop[2]] + corner[loop[3]]) / 4f;
                if (Vector3.Dot(normal, face - middle) < 0f) normal = -normal;
                for (int k = 0; k < 8; k++) id[f, k] = -1;
                for (int k = 0; k < 4; k++)
                {
                    Vector3 p = corner[loop[k]], a = corner[loop[(k + 1) % 4]] - p, b = corner[loop[(k + 3) % 4]] - p;
                    id[f, loop[k]] = Point(p + Vector3.ClampMagnitude(a.normalized * bevel, a.magnitude * 0.5f) + Vector3.ClampMagnitude(b.normalized * bevel, b.magnitude * 0.5f), normal, tone);
                }
                Four(id[f, loop[0]], id[f, loop[1]], id[f, loop[2]], id[f, loop[3]]);
            }
            if (bevel <= 0f) return this;
            for (int i = 0; i < 8; i++)
            {
                var near = Enumerable.Range(0, 6).Where(f => id[f, i] >= 0).ToArray();
                Face(id[near[0], i], id[near[1], i], id[near[2], i]);
                for (int bit = 1; bit < 8; bit <<= 1)
                {
                    int j = i | bit;
                    if (j == i) continue;
                    var both = near.Where(f => id[f, j] >= 0).ToArray();
                    Four(id[both[0], i], id[both[0], j], id[both[1], j], id[both[1], i]);
                }
            }
            return this;
        }

        // 두 점을 잇는 각재
        public Kit Beam(Vector3 from, Vector3 to, float width, float height, float bevel = -1f)
        {
            var way = to - from;
            var look = Quaternion.LookRotation(way, Mathf.Abs(way.normalized.y) > 0.98f ? Vector3.forward : Vector3.up);
            return Box((from + to) / 2f, new Vector3(width, height, way.magnitude), look.eulerAngles, bevel);
        }

        public static Vector2 P(float r, float y) => new Vector2(r, y);

        // 옆모습을 돌려 만든다. profile은 아래 가운데에서 바깥을 거쳐 위로 간다
        public Kit Lathe(Vector3 at, int around, Vector2[] profile, Func<float, float, Color> paint = null, Vector3 euler = default, float soft = 50f)
        {
            var spin = Quaternion.Euler(euler);
            int n = profile.Length;
            var edge = new Vector2[n - 1];
            for (int i = 0; i < n - 1; i++) { var t = (profile[i + 1] - profile[i]).normalized; edge[i] = new Vector2(t.y, -t.x); }
            int last = -1;
            float whole = 0f, run = 0f;
            for (int i = 0; i < n - 1; i++) whole += (profile[i + 1] - profile[i]).magnitude;
            int Row(int i, Vector2 normal)
            {
                int start = skin.points.Count;
                if (profile[i].x < 1e-4f) normal = new Vector2(0f, normal.y >= 0f ? 1f : -1f);
                for (int s = 0; s < around; s++)
                {
                    float a = s * Mathf.PI * 2f / around;
                    var out_ = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                    Point(at + spin * (out_ * profile[i].x + Vector3.up * profile[i].y), spin * (out_ * normal.x + Vector3.up * normal.y), paint == null ? tone : paint((float)s / around, run / whole));
                }
                return start;
            }
            for (int i = 0; i < n; i++)
            {
                if (i > 0) run += (profile[i] - profile[i - 1]).magnitude;
                bool hard = i > 0 && i < n - 1 && Vector2.Angle(edge[i - 1], edge[i]) > soft;
                var joined = i == 0 ? edge[0] : i == n - 1 ? edge[n - 2] : hard ? edge[i - 1] : (edge[i - 1] + edge[i]).normalized;
                int row = Row(i, joined);
                if (last >= 0) for (int s = 0; s < around; s++) { int k = (s + 1) % around; Four(last + s, last + k, row + k, row + s); }
                last = hard ? Row(i, edge[i]) : row;
            }
            return this;
        }

        public Kit Rod(Vector3 from, Vector3 to, float start, float end, int around = 10) => Tube(new[] { from, to }, t => Mathf.Lerp(start, end, t), around);

        public Kit Drum(Vector3 bottom, float radius, float height, int around = 20, float bevel = 0.06f, float top = -1f) =>
            Lathe(bottom, around, new[] { P(0f, 0f), P(radius - bevel, 0f), P(radius, bevel), P((top < 0f ? radius : top), height - bevel), P((top < 0f ? radius : top) - bevel, height), P(0f, height) }, null, default, 38f);

        // 길을 따라가는 둥근 관
        public Kit Tube(IList<Vector3> path, Func<float, float> radius, int around = 8, Func<float, float, Color> paint = null, bool caps = true)
        {
            int n = path.Count;
            var lengths = new float[n];
            for (int i = 1; i < n; i++) lengths[i] = lengths[i - 1] + (path[i] - path[i - 1]).magnitude;
            var tangents = new Vector3[n];
            for (int i = 0; i < n; i++) tangents[i] = (path[Mathf.Min(i + 1, n - 1)] - path[Mathf.Max(i - 1, 0)]).normalized;
            var side = Vector3.Cross(tangents[0], Mathf.Abs(tangents[0].y) > 0.9f ? Vector3.right : Vector3.up).normalized;
            int last = -1;
            void Ring(Vector3 center, Vector3 along, Vector3 across, float r, float lean, float t)
            {
                int start = skin.points.Count;
                var up = Vector3.Cross(along, across);
                for (int s = 0; s < around; s++)
                {
                    float a = s * Mathf.PI * 2f / around;
                    var o = across * Mathf.Cos(a) + up * Mathf.Sin(a);
                    Point(center + o * r, (o * Mathf.Sqrt(Mathf.Max(0f, 1f - lean * lean)) + along * lean).normalized, paint == null ? tone : paint((float)s / around, t));
                }
                if (last >= 0) for (int s = 0; s < around; s++) { int k = (s + 1) % around; Four(last + s, last + k, start + k, start + s); }
                last = start;
            }
            for (int i = 0; i < n; i++)
            {
                if (i > 0) side = Vector3.ProjectOnPlane(Quaternion.FromToRotation(tangents[i - 1], tangents[i]) * side, tangents[i]).normalized;
                float t = lengths[n - 1] > 0f ? lengths[i] / lengths[n - 1] : 0f, r = radius(t);
                if (i == 0 && caps) { Ring(path[0] - tangents[0] * r * 0.45f, tangents[0], side, r * 0.02f, -0.99f, 0f); Ring(path[0] - tangents[0] * r * 0.3f, tangents[0], side, r * 0.7f, -0.7f, 0f); }
                Ring(path[i], tangents[i], side, r, 0f, t);
                if (i == n - 1 && caps) { Ring(path[i] + tangents[i] * r * 0.3f, tangents[i], side, r * 0.7f, 0.7f, 1f); Ring(path[i] + tangents[i] * r * 0.45f, tangents[i], side, r * 0.02f, 0.99f, 1f); }
            }
            return this;
        }

        public Kit Ball(Vector3 center, Vector3 radius, Vector3 euler = default, int around = 16, int rows = 10, Func<Vector3, Color> paint = null)
        {
            var spin = Quaternion.Euler(euler);
            int start = skin.points.Count;
            for (int i = 0; i <= rows; i++)
                for (int s = 0; s < around; s++)
                {
                    float b = i * Mathf.PI / rows, a = s * Mathf.PI * 2f / around;
                    var d = new Vector3(Mathf.Sin(b) * Mathf.Cos(a), -Mathf.Cos(b), Mathf.Sin(b) * Mathf.Sin(a));
                    Point(center + spin * Vector3.Scale(d, radius), spin * new Vector3(d.x / radius.x, d.y / radius.y, d.z / radius.z), paint == null ? tone : paint(d));
                }
            for (int i = 0; i < rows; i++)
                for (int s = 0; s < around; s++) { int k = (s + 1) % around, a = start + i * around; Four(a + s, a + k, a + around + k, a + around + s); }
            return this;
        }

        public Kit Ball(Vector3 center, float radius, int around = 14, int rows = 8) => Ball(center, Vector3.one * radius, default, around, rows);

        // 식으로 정한 곡면. 법선은 이웃 면에서 구한다. face: 1이나 -1이면 그 방향, 0이면 바깥
        public Kit Surface(int across, int along, Func<float, float, Vector3> at, Func<float, float, Color> paint = null, bool loop = true, bool loopAlong = false, int face = 0)
        {
            int w = loop ? across : across + 1, h = loopAlong ? along : along + 1;
            var points = new Vector3[w * h];
            var normals = new Vector3[w * h];
            for (int j = 0; j < h; j++) for (int i = 0; i < w; i++) points[j * w + i] = at((float)i / across, (float)j / along);
            var middle = points.Aggregate(Vector3.zero, (s, v) => s + v) / points.Length;
            var cells = new List<(int a, int b, int c, int d)>();
            for (int j = 0; j < along; j++)
                for (int i = 0; i < across; i++)
                {
                    int k = (i + 1) % w, m = (j + 1) % h;
                    cells.Add((j * w + i, j * w + k, m * w + k, m * w + i));
                }
            foreach (var (a, b, c, d) in cells)
            {
                var n = Vector3.Cross(points[c] - points[a], points[d] - points[b]);
                normals[a] += n; normals[b] += n; normals[c] += n; normals[d] += n;
            }
            float outward = face != 0 ? face : Mathf.Sign(Enumerable.Range(0, points.Length).Sum(i => Vector3.Dot(normals[i].normalized, points[i] - middle)));
            int start = skin.points.Count;
            for (int j = 0; j < h; j++) for (int i = 0; i < w; i++) Point(points[j * w + i], normals[j * w + i].normalized * outward, paint == null ? tone : paint((float)i / across, (float)j / along));
            foreach (var (a, b, c, d) in cells) Four(start + a, start + b, start + c, start + d);
            return this;
        }

        public Kit Ring(Vector3 center, float radius, float thick, Vector3 euler = default, int around = 24, int sides_ = 8, float flat = 1f)
        {
            var spin = Quaternion.Euler(euler);
            return Surface(around, sides_, (u, v) =>
            {
                float a = u * Mathf.PI * 2f, b = v * Mathf.PI * 2f;
                return center + spin * new Vector3(Mathf.Cos(a) * (radius + Mathf.Cos(b) * thick), Mathf.Sin(b) * thick * flat, Mathf.Sin(a) * (radius + Mathf.Cos(b) * thick));
            }, null, true, true);
        }


        // 볼록한 윤곽을 앞(+z)으로 밀어낸다
        public Kit Extrude(Vector3 at, Vector2[] outline, float depth, Vector3 euler = default, float bevel = 0.03f, bool back = false)
        {
            var spin = Quaternion.Euler(euler);
            int n = outline.Length;
            var center = outline.Aggregate(Vector2.zero, (s, v) => s + v) / n;
            var edges = new Vector2[n];
            for (int i = 0; i < n; i++) { var t = (outline[(i + 1) % n] - outline[i]).normalized; edges[i] = new Vector2(t.y, -t.x); if (Vector2.Dot(edges[i], (outline[i] + outline[(i + 1) % n]) / 2f - center) < 0f) edges[i] = -edges[i]; }
            Vector3 At(Vector2 p, float z) => at + spin * new Vector3(p.x, p.y, z);
            var front = new int[n];
            var inner = new Vector2[n];
            for (int i = 0; i < n; i++) { var m = (edges[(i + n - 1) % n] + edges[i]).normalized; inner[i] = outline[i] - m * bevel / Mathf.Max(0.5f, Vector2.Dot(m, edges[i])); }
            int hub = Point(At(center, depth), spin * Vector3.forward, tone);
            for (int i = 0; i < n; i++) front[i] = Point(At(inner[i], depth), spin * Vector3.forward, tone);
            for (int i = 0; i < n; i++) Face(hub, front[i], front[(i + 1) % n]);
            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n;
                Vector2 a = edges[i], b = edges[i], before = edges[(i + n - 1) % n], after = edges[j];
                if (Vector2.Angle(before, a) < 40f) a = (before + a).normalized;
                if (Vector2.Angle(after, b) < 40f) b = (after + b).normalized;
                int p = Point(At(outline[i], depth - bevel), spin * a, tone), q = Point(At(outline[j], depth - bevel), spin * b, tone);
                int r = Point(At(outline[j], 0f), spin * b, tone), s = Point(At(outline[i], 0f), spin * a, tone);
                Four(p, q, r, s);
                Four(front[i], front[j], q, p);
            }
            if (!back) return this;
            int rear = Point(At(center, 0f), spin * Vector3.back, tone);
            var ring = outline.Select(p => Point(At(p, 0f), spin * Vector3.back, tone)).ToArray();
            for (int i = 0; i < n; i++) Face(rear, ring[i], ring[(i + 1) % n]);
            return this;
        }

        public static Vector2[] ArchLine(float width, float height, int steps = 10)
        {
            float r = width / 2f;
            var line = new List<Vector2> { new Vector2(-r, 0f), new Vector2(r, 0f) };
            for (int i = 0; i <= steps; i++) { float a = i * Mathf.PI / steps; line.Add(new Vector2(Mathf.Cos(a) * r, height - r + Mathf.Sin(a) * r)); }
            return line.ToArray();
        }

        public static Vector2[] Disc(float radius, int steps = 18, float squash = 1f) =>
            Enumerable.Range(0, steps).Select(i => new Vector2(Mathf.Cos(i * Mathf.PI * 2f / steps) * radius, Mathf.Sin(i * Mathf.PI * 2f / steps) * radius * squash)).ToArray();

        // 네 점을 잇는 두께 있는 판 (지붕, 천막)
        public Kit Slab(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float thick, float bevel = 0.04f)
        {
            var down = Vector3.Cross(c - a, d - b).normalized * thick;
            if (down.y > 0f) down = -down;
            return Block(new[] { a + down, b + down, a, b, d + down, c + down, d, c }, bevel);
        }

        // 나선 껍데기 (소라 집, 장식). a와 b는 줄무늬 두 색
        public Kit Conch(Vector3 at, float radius, float height, float turns, string a, string b, Vector3 euler = default, float swell = 0.2f, float taper = 0.95f, int around = 28, int rows = 40, float squash = 1f)
        {
            var spin = Quaternion.Euler(euler);
            Color main = Hex(a), band = Hex(b);
            float Wave(float u, float v) { float w = v * turns + u; return w - Mathf.Floor(w); }
            return Surface(around, rows, (u, v) =>
            {
                float f = Wave(u, v), puff = Pow(Mathf.Sin(Mathf.PI * f), 0.6f), angle = u * Mathf.PI * 2f;
                float r = radius * (Mathf.Pow(1f - v, taper) * (1f - swell + swell * 1.35f * puff) + 0.012f);
                return at + spin * new Vector3(Mathf.Cos(angle) * r, height * v, Mathf.Sin(angle) * r * squash);
            }, (u, v) =>
            {
                float f = Wave(u, v), groove = Mathf.Clamp01(Mathf.Min(f, 1f - f) * 7f);
                return Color.Lerp(main, band, Mathf.Clamp01(1f - Mathf.Abs(f - 0.36f) * 7f) * 0.85f) * Mathf.Lerp(0.72f, 1.04f, groove);
            });
        }

        // 버섯 갓. 점은 갓 위에 얹힌 납작한 조각이다
        public Kit Cap(Vector3 at, float radius, float height, string hex, string under = "F3E3C2", string dots = "FFF6E2", int count = 9, float dot = 0.17f, int seed = 1, float droop = 0.12f, Vector3 euler = default)
        {
            var spin = Quaternion.Euler(euler);
            var profile = new[] { P(0f, 0.02f), P(0.34f, 0.0f), P(0.9f, -droop), P(0.985f, -droop * 0.9f), P(1f, -droop * 0.35f), P(0.985f, 0.08f), P(0.93f, 0.26f), P(0.82f, 0.46f), P(0.66f, 0.67f), P(0.46f, 0.85f), P(0.23f, 0.965f), P(0f, 1f) }.Select(p => new Vector2(p.x * radius, p.y * height)).ToArray();
            Color skin_ = Hex(hex), gill = Hex(under);
            Lathe(at, 32, profile, (u, v) => v < 0.36f ? gill * (Mathf.RoundToInt(u * 32f) % 2 == 0 ? 1f : 0.86f) * Mathf.Lerp(0.72f, 1f, v * 2.6f) : skin_ * Mathf.Lerp(0.84f, 1.1f, Mathf.InverseLerp(0.4f, 0.95f, v)), euler, 70f);
            var random = new System.Random(seed);
            float R(float from, float to) => Mathf.Lerp(from, to, (float)random.NextDouble());
            var saved = tone;
            tone = Hex(dots);
            for (int i = 0; i < count; i++)
            {
                float t = i < count * 0.6f ? R(0.2f, 0.42f) : R(0.52f, 0.8f), a = (i * 137.5f + R(-16f, 16f)) * Mathf.Deg2Rad;
                float y = t, r = 0f;
                Vector2 slope = Vector2.up;
                for (int k = 5; k < profile.Length - 1; k++)
                    if (profile[k + 1].y / height >= y) { float m = Mathf.InverseLerp(profile[k].y, profile[k + 1].y, y * height); r = Mathf.Lerp(profile[k].x, profile[k + 1].x, m); var q = (profile[k + 1] - profile[k]).normalized; slope = new Vector2(q.y, -q.x); break; }
                var out_ = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                var normal = out_ * slope.x + Vector3.up * slope.y;
                float size = radius * dot * R(0.65f, 1.25f);
                Ball(at + spin * (out_ * r + Vector3.up * y * height), new Vector3(size, size * 0.2f, size), (spin * Quaternion.FromToRotation(Vector3.up, normal)).eulerAngles, 12, 6);
            }
            tone = saved;
            return this;
        }

        // 면이 각진 뾰족한 덩어리 (얼음 봉우리, 수정, 흑요석)
        public Kit Spire(Vector3 at, float radius, float height, int around, int seed, string low, string high, float rough = 0.16f, Vector3 euler = default, float[] waist = null)
        {
            var spin = Quaternion.Euler(euler);
            var random = new System.Random(seed);
            float R(float from, float to) => Mathf.Lerp(from, to, (float)random.NextDouble());
            waist = waist ?? new[] { 1f, 0.84f, 0.56f, 0.27f, 0f };
            int rows = waist.Length;
            var points = new Vector3[rows, around];
            for (int r = 0; r < rows; r++)
                for (int s = 0; s < around; s++)
                {
                    float t = r / (rows - 1f), a = (s + R(-0.16f, 0.16f)) * Mathf.PI * 2f / around, wide = radius * waist[r] * (1f + R(-rough, rough));
                    points[r, s] = new Vector3(Mathf.Cos(a) * wide, height * (r == 0 || r == rows - 1 ? t : t + R(-0.05f, 0.05f)), Mathf.Sin(a) * wide);
                }
            Color deep = Hex(low), light = Hex(high);
            void Flat(Vector3 a, Vector3 b, Vector3 c, Color color)
            {
                var n = Vector3.Cross(b - a, c - a);
                if (n.sqrMagnitude < 1e-10f) return;
                var middle = (a + b + c) / 3f;
                if (Vector3.Dot(n, new Vector3(middle.x, height * 0.02f, middle.z)) < 0f) n = -n;
                n = (spin * n).normalized;
                Face(Point(at + spin * a, n, color), Point(at + spin * b, n, color), Point(at + spin * c, n, color));
            }
            for (int r = 0; r + 1 < rows; r++)
                for (int s = 0; s < around; s++)
                {
                    int k = (s + 1) % around;
                    float t = (r + 0.5f) / (rows - 1f);
                    var color = Color.Lerp(deep, light, t) * R(0.88f, 1.08f);
                    Flat(points[r, s], points[r, k], points[r + 1, k], color);
                    Flat(points[r, s], points[r + 1, k], points[r + 1, s], color * R(0.94f, 1.05f));
                }
            return this;
        }

        // 사인과 코사인은 끝에서 아주 작은 음수가 되기도 해서, 그대로 거듭제곱하면 점이 깨진다
        public static float Pow(float value, float power) => Mathf.Pow(Mathf.Max(0f, value), power);

        // 입구가 +z로 시원하게 뚫린 바위 언덕. 겉면의 자리(turn 0 왼발~1 오른발, k 0 앞~1 뒤)를 돌려준다
        public Func<float, float, Vector3> Cave(float wide, float high, float thick, float depth, int seed, string low, string top, string moss = null, float rough = 0.3f, int around = 13, float foot = 2f)
        {
            var random = new System.Random(seed);
            float R(float from, float to) => Mathf.Lerp(from, to, (float)random.NextDouble());
            // (앞뒤, 구멍 밖으로 나온 두께, 구멍 크기)
            var rows = new[] { (-0.5f, 0f, 0.5f), (-0.24f, 0f, 0.74f), (0f, 0f, 0.94f), (0.12f, 0.12f, 1f), (0.2f, 0.5f, 1.02f), (0.12f, 0.92f, 1.02f), (-0.12f, 1.12f, 1f), (-0.4f, 1.05f, 0.98f), (-0.66f, 0.8f, 0.88f), (-0.86f, 0.36f, 0.66f), (-0.98f, 0f, 0.3f) };
            Vector3 At(float turn, float z, float out_, float size)
            {
                float a = Mathf.Clamp01(turn) * Mathf.PI, under = turn < 0f ? -turn : turn > 1f ? turn - 1f : 0f, c = -Mathf.Cos(a), s = Pow(Mathf.Sin(a), 0.8f);
                return new Vector3(c * (wide * 0.5f * size + out_ * thick + (under > 0f ? thick * 0.12f : 0f)), under > 0f ? -foot : s * (high * size + out_ * thick * 0.9f), z * depth);
            }
            int n = around + 2;
            var points = new Vector3[rows.Length, n];
            for (int r = 0; r < rows.Length; r++)
                for (int i = 0; i < n; i++)
                {
                    float turn = i == 0 ? -0.1f : i == n - 1 ? 1.1f : (i - 1f) / (around - 1f), shake = r < 3 ? 0.07f : r == 3 ? 0.12f : rough;
                    if (i > 1 && i < n - 2) turn += R(-0.22f, 0.22f) / (around - 1f);
                    points[r, i] = At(turn, rows[r].Item1, rows[r].Item2, rows[r].Item3) + new Vector3(R(-1f, 1f), i > 1 && i < n - 2 ? R(-1f, 1f) : 0f, R(-1f, 1f)) * shake * thick;
                }
            Color deep = Hex(low), light = Hex(top), green = moss == null ? light : Hex(moss), dark = Color.Lerp(deep, Color.black, 0.7f);
            float roof = high + thick;
            void Flat(Vector3 a, Vector3 b, Vector3 c, Vector3 look, int row)
            {
                var normal = Vector3.Cross(b - a, c - a);
                if (normal.sqrMagnitude < 1e-10f) return;
                if (Vector3.Dot(normal, look) < 0f) normal = -normal;
                normal.Normalize();
                var middle = (a + b + c) / 3f;
                var color = Color.Lerp(deep, light, Mathf.Clamp01(middle.y / roof)) * R(0.86f, 1.08f);
                if (moss != null && row > 3) color = Color.Lerp(color, green * R(0.9f, 1.1f), Mathf.Clamp01((normal.y - 0.42f) * 6f));
                if (row < 3) color = Color.Lerp(dark, color, new[] { 0f, 0.16f, 0.5f }[row] * R(0.8f, 1.2f));
                Face(Point(a, normal, color), Point(b, normal, color), Point(c, normal, color));
                // 울퉁불퉁하게 흔들려 접힌 자리도 비지 않게 뒷면까지 채운다
                Face(Point(a, -normal, color), Point(b, -normal, color), Point(c, -normal, color));
            }
            for (int r = 0; r + 1 < rows.Length; r++)
                for (int i = 0; i + 1 < n; i++)
                {
                    Vector3 a = points[r, i], b = points[r, i + 1], c = points[r + 1, i + 1], d = points[r + 1, i], m = (a + b + c + d) / 4f;
                    var look = r < 3 ? new Vector3(-m.x, high * 0.4f - m.y, 0f) : r < 5 ? new Vector3(m.x * 0.1f, m.y * 0.1f, 1f) : new Vector3(m.x, m.y + 0.2f, (m.z + depth * 0.3f) * 0.5f);
                    if ((r + i) % 2 == 0) { Flat(a, b, c, look, r); Flat(a, c, d, look, r); }
                    else { Flat(a, b, d, look, r); Flat(b, c, d, look, r); }
                }
            var hub = new Vector3(0f, high * 0.2f, rows[0].Item1 * depth);
            for (int i = 0; i + 1 < n; i++) Flat(points[0, i], points[0, i + 1], hub, Vector3.forward, 0);
            return (turn, k) =>
            {
                float f = 4f + Mathf.Clamp01(k) * (rows.Length - 5f);
                int r = Mathf.Min((int)f, rows.Length - 2);
                var (z0, o0, s0) = rows[r]; var (z1, o1, s1) = rows[r + 1];
                return At(turn, Mathf.Lerp(z0, z1, f - r), Mathf.Lerp(o0, o1, f - r), Mathf.Lerp(s0, s1, f - r));
            };
        }

        // 처진 줄
        public Kit Rope(Vector3 from, Vector3 to, float sag, float radius, int steps = 8) =>
            Tube(Enumerable.Range(0, steps + 1).Select(i => { float t = (float)i / steps; return Vector3.Lerp(from, to, t) + Vector3.down * sag * 4f * t * (1f - t); }).ToArray(), _ => radius, 5);

        // 줄무늬 차양: 벽(z=0)에서 앞으로 내려온다
        public Kit Awning(Vector3 at, float width, float depth, float drop, string a, string b, int stripes = 6, float yaw = 0f) => Within(at, yaw, () =>
        {
            float w = width / stripes, tilt = Mathf.Atan2(drop, depth) * Mathf.Rad2Deg, along = Mathf.Sqrt(depth * depth + drop * drop);
            for (int i = 0; i < stripes; i++)
            {
                Tint(i % 2 == 0 ? a : b);
                float x = (i + 0.5f) * w - width / 2f;
                Box(new Vector3(x, -drop / 2f, depth / 2f), new Vector3(w * 1.001f, 0.07f, along), new Vector3(tilt, 0f, 0f), 0.02f);
                Extrude(new Vector3(x, -drop + 0.02f, depth - 0.02f), Enumerable.Range(0, 9).Select(k => { float t = Mathf.PI + k * Mathf.PI / 8f; return new Vector2(Mathf.Cos(t) * w * 0.5f, Mathf.Sin(t) * w * 0.42f); }).ToArray(), 0.05f, default, 0.01f, true);
            }
        });

        static Material Look(string key)
        {
            string kind = key.Split('#')[0], hex = key.Contains("#") ? key.Split('#')[1] : "FFFFFF";
            switch (kind)
            {
                case "paint": return Big.Toon("Paint", "FFFFFF", null, 0f, 0f, 9f, 0.45f, 0.55f);
                case "wood": return Big.Toon("PaintWood", "FFFFFF", null, 0f, 0f, 6f, 0.42f);
                case "stone": return Big.Toon("PaintStone", "FFFFFF", null, 0f, 0f, 7f, 0.32f);
                case "rock": return Big.Toon("PaintRock", "FFFFFF", null, 0f, 0f, 4f, 0.22f);
                case "shell": return Big.Toon("PaintShell", "FFFFFF", null, 0f, 0f, 2f, 0.14f);
                case "plain": return Big.Toon("PaintPlain", "FFFFFF", null, 0f, 0f);
                case "soft": return Big.Toon("PaintSoft_" + hex, hex, null, 0f, 0.22f);
                case "glow": return Big.Shine("Glow_" + hex, hex, 0.35f, 0.95f);
                case "gem": return Big.Material("Gem_" + hex, "Toon", m => { m.SetColor("_BaseColor", Color.white); m.SetColor("_EmissionColor", (Hex(hex).linear * 0.3f).Alpha(1f)); m.SetFloat("_Smooth", 0.94f); });
                case "lit": return Big.Shine("Lit_" + hex, hex, 1f, 0.42f, true);
                case "bright": return Big.Shine("Bright_" + hex, hex, 0.3f, 1.7f);
                case "glass": return PlaceholderModels.Glass;
                case "bubble": return BigMapBuilder.BubbleSkin;
                case "drop": return BigMapBuilder.DropSkin;
                case "water": return BigMapBuilder.PoolSkin(hex);
                case "spring": return Big.Material("BigSpring", "BigSpring", m => { m.SetTexture("_WaveMap", Big.Picture("SeaWaves")); m.SetTexture("_FoamMap", Big.Picture("SeaFoam")); });
                default: throw new ArgumentException("모르는 재질 " + key);
            }
        }

        static bool SeeThrough(string key) => key.StartsWith("glass") || key.StartsWith("bubble") || key.StartsWith("drop") || key.StartsWith("water") || key == "spring";

        public int Count => skins.Values.Sum(s => s.points.Count);

        Mesh Bake(IEnumerable<string> keys)
        {
            var parts = keys.Select(k => skins[k]).ToArray();
            int total = parts.Sum(p => p.points.Count);
            var smooth = new Vector3[total];
            var sums = new Dictionary<(int, Vector3Int), Vector3>();
            Vector3Int Key(Vector3 v) => Vector3Int.RoundToInt(v * 500f);
            for (int s = 0; s < parts.Length; s++)
                for (int i = 0; i < parts[s].points.Count; i++)
                {
                    var key = (s, Key(parts[s].points[i]));
                    sums.TryGetValue(key, out var sum);
                    sums[key] = sum + parts[s].normals[i];
                }
            var mesh = new Mesh { indexFormat = total > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            mesh.SetVertexBufferParams(total, new VertexAttributeDescriptor(VertexAttribute.Position), new VertexAttributeDescriptor(VertexAttribute.Normal, VertexAttributeFormat.SNorm16, 4),
                new VertexAttributeDescriptor(VertexAttribute.Color, VertexAttributeFormat.UNorm8, 4), new VertexAttributeDescriptor(VertexAttribute.TexCoord3, VertexAttributeFormat.SNorm8, 4));
            var data = new Dot[total];
            int at = 0;
            var starts = new int[parts.Length];
            for (int s = 0; s < parts.Length; s++)
            {
                starts[s] = at;
                for (int i = 0; i < parts[s].points.Count; i++, at++)
                {
                    var p = parts[s];
                    data[at] = new Dot(p.points[i], p.normals[i], p.tones[i], sums[(s, Key(p.points[i]))].normalized);
                }
            }
            mesh.SetVertexBufferData(data, 0, 0, total);
            mesh.subMeshCount = parts.Length;
            for (int s = 0; s < parts.Length; s++) mesh.SetTriangles(parts[s].faces, s, true, starts[s]);
            mesh.RecalculateBounds();
            return mesh;
        }

        [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
        struct Dot
        {
            Vector3 at;
            short nx, ny, nz, nw;
            Color32 tone;
            sbyte sx, sy, sz, sw;

            public Dot(Vector3 p, Vector3 n, Color32 c, Vector3 s)
            {
                at = p;
                nx = (short)(n.x * 32767f); ny = (short)(n.y * 32767f); nz = (short)(n.z * 32767f); nw = 0;
                tone = c;
                sx = (sbyte)(s.x * 127f); sy = (sbyte)(s.y * 127f); sz = (sbyte)(s.z * 127f); sw = 0;
            }
        }

        /// <summary>모은 모양을 메시로 저장하고 t에 붙인다. solid면 모양 그대로 부딪힌다.</summary>
        public Transform Put(string name, Transform t, bool solid = false, bool shadow = true)
        {
            foreach (bool clear in new[] { false, true })
            {
                var keys = skins.Where(s => s.Value.faces.Count > 0 && SeeThrough(s.Key) == clear).Select(s => s.Key).ToArray();
                if (keys.Length == 0) continue;
                var mesh = Big.Mesh(clear ? name + "_Clear" : name, () => Bake(keys));
                var go = new GameObject(clear ? "Clear" : "Body");
                go.transform.SetParent(t, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var renderer = go.AddComponent<MeshRenderer>();
                renderer.sharedMaterials = keys.Select(Look).ToArray();
                if (clear || !shadow) renderer.shadowCastingMode = ShadowCastingMode.Off;
                if (solid && !clear) go.AddComponent<MeshCollider>().sharedMesh = mesh;
            }
            return t;
        }

        /// <summary>프리팹으로 저장한다.</summary>
        public static GameObject Model(string name, Action<Kit> build, bool solid = false, Action<Transform> more = null) => Big.Prefab(name, t =>
        {
            var kit = new Kit();
            build(kit);
            kit.Put(name, t, solid);
            more?.Invoke(t);
        });
    }
}
