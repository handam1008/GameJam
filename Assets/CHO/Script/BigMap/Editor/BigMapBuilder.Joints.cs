using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using static TinyWorld.TinyWorldAssets;

namespace TinyWorld
{
    static partial class BigMapBuilder
    {
        const float RampSteps = 9f, LandingLift = 0.03f;

        sealed class Span
        {
            public string name;
            public MeshCollider deck;
            public MeshRenderer body;
            public Vector3[] left, right, mid, points;
            public Kit.Raw[] dots;
            public int[][] faces;
            public float width;
            public bool rails, changed;
            public readonly Kit extra = new Kit();
            public readonly List<Vector3> floor = new List<Vector3>();
            public readonly List<int> floorFaces = new List<int>();
            public Vector3 Local(Vector3 world) => world - body.transform.position;
        }

        sealed class Arm { public Span span; public int at, way; public Vector3 left, right; }

        [MenuItem("TinyWorld/나무길 이음새 잇기")]
        static void Joints()
        {
            Physics.SyncTransforms();
            var spans = UnityEngine.Object.FindObjectsByType<MeshCollider>()
                .Where(c => c.name == "Deck" && c.sharedMesh != null && c.sharedMesh.name.EndsWith("_Deck") && c.sharedMesh.subMeshCount == 1 && c.transform.parent.Find("Body") != null && c.transform.parent.Cast<Transform>().Count(q => q.name == "Deck") == 1)
                .GroupBy(c => c.sharedMesh).Select(g => ReadSpan(g.First())).OrderBy(s => s.name, StringComparer.Ordinal).ToList();

            var spots = new List<(Vector3 at, HashSet<Span> spans)>();
            foreach (var a in spans)
                foreach (int e in new[] { 0, a.mid.Length - 1 })
                    foreach (var b in spans)
                    {
                        if (a == b) continue;
                        int j = Nearest(b.mid, a.mid[e]);
                        if (Flat(b.mid[j] - a.mid[e]).magnitude > b.width / 2f + 1.4f || Mathf.Abs(b.mid[j].y - a.mid[e].y) > 1.3f) continue;
                        bool corner = j < 3 || j > b.mid.Length - 4;
                        var at = corner ? (a.mid[e] + b.mid[j]) / 2f : b.mid[j];
                        int near = spots.FindIndex(s => Flat(s.at - at).magnitude < 3f && Mathf.Abs(s.at.y - at.y) < 1.5f);
                        if (near < 0) spots.Add((at, new HashSet<Span> { a, b }));
                        else { spots[near].spans.Add(a); spots[near].spans.Add(b); }
                    }

            int made = 0;
            bool Wood(Span s) => s.name.StartsWith("Way Lantern") || s.name.Contains(" swamp ") || s.name.Contains(" coral ") || s.name.Contains("산호");
            foreach (var (at, own) in spots) if (own.Any(Wood) && Landing(at, own.ToList())) made++;
            int steps = 0;
            foreach (var s in spans.Where(Wood))
                foreach (int e in new[] { 0, s.mid.Length - 1 })
                    if (!spots.Any(q => q.spans.Contains(s) && Flat(q.at - s.mid[e]).magnitude < 4f) && Doorstep(s, e)) steps++;
            foreach (var span in spans.Where(s => s.changed)) WriteSpan(span);
            AssetDatabase.SaveAssets();
            Debug.Log($"나무길 이음새 {made}곳, 땅과 만나는 끝 {steps}곳을 이었습니다");
        }

        static bool Doorstep(Span s, int e)
        {
            int inner = e == 0 ? 3 : e - 3;
            Vector3 way = Flat(s.mid[e] - s.mid[inner]).normalized, side = V(way.z, 0f, -way.x);
            var lift = new float[s.mid.Length];
            for (int i = 0; i < lift.Length; i++)
                if (Mathf.Abs(i - e) < 8) lift[i] = Mathf.Max(0f, Mathf.Max(Ground(s.mid[i]), Mathf.Max(Ground(Vector3.Lerp(s.mid[i], s.left[i], 0.8f)), Ground(Vector3.Lerp(s.mid[i], s.right[i], 0.8f)))) + 0.06f - s.mid[i].y);
            for (int i = 0; i < s.points.Length; i++) s.points[i].y += lift[Nearest(s.mid, s.points[i])];
            for (int i = 0; i < lift.Length; i++) { s.left[i].y += lift[i]; s.right[i].y += lift[i]; s.mid[i].y += lift[i]; }
            s.changed = true;
            var from = s.mid[e];
            int far = 0;
            while (far < 14 && Ground(from + way * (0.46f * far)) < from.y - 0.3f) far++;
            if (far == 14) return false;
            int count = far + 4;
            var look = TimbersOf(new[] { "swamp", "coral" }.FirstOrDefault(r => s.name.Contains(" " + r + " ")) ?? "swamp");
            var random = new System.Random(Seed(s.name) + e);
            float R(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());
            Vector3 At(int i)
            {
                var p = from + way * (0.46f * i);
                float ground = Mathf.Max(Ground(p), Mathf.Max(Ground(p + side * s.width * 0.4f), Ground(p - side * s.width * 0.4f)));
                return V(p.x, i <= far ? Mathf.Max(from.y, ground + 0.05f) : Mathf.Lerp(Mathf.Max(from.y, ground + 0.05f), ground + 0.015f, (i - far) / 4f), p.z);
            }
            float yaw = Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg;
            for (int i = 1; i <= count; i++)
            {
                Vector3 p = At(i), a = At(i - 1), b = At(i + 1);
                float thin = i > far ? 1f - 0.07f * (i - far) : 1f, tilt = -Mathf.Atan((b.y - a.y) / 0.92f) * Mathf.Rad2Deg;
                s.extra.Use(look.material).Tint(random.NextDouble() < 0.5 ? look.plankA : look.plankB, R(0.9f, 1.05f));
                s.extra.Box(s.Local(p) + V(0f, -0.075f, 0f) + side * R(-0.08f, 0.08f), V(s.width * thin + R(-0.14f, 0.14f), 0.15f, 0.42f), V(tilt, yaw + R(-2.5f, 2.5f), 0f), 0.03f);
            }
            foreach (int k in new[] { -1, 1 })
            {
                var edge = side * (s.width * 0.42f * k);
                s.extra.Use(look.material).Tint(look.rail).Beam(s.Local(from - way * 0.8f + edge) + V(0f, -0.26f, 0f), s.Local(At(count - 1) + edge * 0.94f) + V(0f, -0.2f, 0f), 0.24f, 0.24f, 0.03f);
            }
            for (int i = 1; i <= count; i++)
            {
                Vector3 a = At(i - 1), b = At(i), half = side * (s.width / 2f);
                int n = s.floor.Count;
                s.floor.AddRange(new[] { a - half, a + half, b - half, b + half });
                s.floorFaces.AddRange(new[] { n, n + 2, n + 1, n + 1, n + 2, n + 3 });
            }
            return true;
        }

        static int Nearest(Vector3[] line, Vector3 to)
        {
            int best = 0;
            for (int i = 1; i < line.Length; i++) if (Flat(line[i] - to).sqrMagnitude < Flat(line[best] - to).sqrMagnitude) best = i;
            return best;
        }

        static Span ReadSpan(MeshCollider deck)
        {
            var edge = deck.sharedMesh.vertices.Select(deck.transform.TransformPoint).ToArray();
            var body = deck.transform.parent.Find("Body").GetComponent<MeshRenderer>();
            var mesh = body.GetComponent<MeshFilter>().sharedMesh;
            var s = new Span { name = deck.transform.parent.name, deck = deck, body = body, dots = Kit.Read(mesh), faces = Enumerable.Range(0, mesh.subMeshCount).Select(mesh.GetTriangles).ToArray() };
            s.left = Enumerable.Range(0, edge.Length / 4).Select(k => edge[k * 4]).ToArray();
            s.right = Enumerable.Range(0, edge.Length / 4).Select(k => edge[k * 4 + 2]).ToArray();
            s.mid = s.left.Zip(s.right, (a, b) => (a + b) / 2f).ToArray();
            s.width = Flat(s.left[0] - s.right[0]).magnitude;
            s.points = s.dots.Select(d => body.transform.TransformPoint(d.at)).ToArray();
            s.rails = s.points.Any(p => { int k = Nearest(s.mid, p); return p.y - s.mid[k].y > 0.8f; });
            return s;
        }

        static void WriteSpan(Span s)
        {
            var mesh = s.body.GetComponent<MeshFilter>().sharedMesh;
            for (int i = 0; i < s.dots.Length; i++) s.dots[i].at = s.body.transform.InverseTransformPoint(s.points[i]);
            s.extra.Join(mesh, s.body.sharedMaterials, s.dots, s.faces);
            var floor = s.deck.sharedMesh;
            var strip = floor.triangles;
            var old = floor.vertices;
            var corners = Enumerable.Range(0, old.Length).Select(i => { var top = i % 4 < 2 ? s.left[i / 4] : s.right[i / 4]; var from = s.deck.transform.TransformPoint(old[i / 2 * 2]); return s.deck.transform.InverseTransformPoint(s.deck.transform.TransformPoint(old[i]) + Vector3.up * (top.y - from.y)); }).ToList();
            int first = corners.Count;
            corners.AddRange(s.floor.Select(s.deck.transform.InverseTransformPoint));
            floor.Clear();
            floor.SetVertices(corners);
            floor.subMeshCount = s.floor.Count > 0 ? 2 : 1;
            floor.SetTriangles(strip, 0);
            if (s.floor.Count > 0) floor.SetTriangles(s.floorFaces.Select(i => i + first).ToArray(), 1);
            floor.RecalculateNormals();
            floor.RecalculateBounds();
            EditorUtility.SetDirty(mesh);
            EditorUtility.SetDirty(floor);
        }

        static List<Vector3> Hull(IEnumerable<Vector3> from)
        {
            var p = from.OrderBy(v => v.x).ThenBy(v => v.z).ToList();
            float Turn(Vector3 o, Vector3 a, Vector3 b) => (a.x - o.x) * (b.z - o.z) - (a.z - o.z) * (b.x - o.x);
            List<Vector3> Half(IEnumerable<Vector3> line)
            {
                var h = new List<Vector3>();
                foreach (var v in line) { while (h.Count > 1 && Turn(h[h.Count - 2], h[h.Count - 1], v) <= 0.01f) h.RemoveAt(h.Count - 1); h.Add(v); }
                h.RemoveAt(h.Count - 1);
                return h;
            }
            var low = Half(p);
            p.Reverse();
            low.AddRange(Half(p));
            return low;
        }

        static bool Within(List<Vector3> hull, Vector3 at, float margin)
        {
            for (int i = 0; i < hull.Count; i++)
            {
                Vector3 a = hull[i], along = Flat(hull[(i + 1) % hull.Count] - a).normalized;
                if (Vector3.Dot(V(along.z, 0f, -along.x), Flat(at - a)) > margin) return false;
            }
            return true;
        }

        static List<Vector3> Cut(List<Vector3> shape, Vector3 on, Vector3 keep)
        {
            var left = new List<Vector3>();
            for (int i = 0; i < shape.Count; i++)
            {
                Vector3 a = shape[i], b = shape[(i + 1) % shape.Count];
                float p = Vector3.Dot(a - on, keep), q = Vector3.Dot(b - on, keep);
                if (p >= 0f) left.Add(a);
                if (p * q < 0f) left.Add(Vector3.Lerp(a, b, p / (p - q)));
            }
            return left;
        }

        static bool Landing(Vector3 center, List<Span> own)
        {
            float reach = own.Max(s => s.width) / 2f + 0.9f;
            var arms = new List<Arm>();
            foreach (var s in own)
            {
                int n = s.mid.Length, close = Nearest(s.mid, center);
                bool In(int i) => Flat(s.mid[i] - center).magnitude < reach;
                Arm Make(int i, int way) => new Arm { span = s, at = i, way = way, left = s.left[i], right = s.right[i] };
                if (!In(close)) { arms.Add(Make(close, close < n / 2 ? 1 : -1)); continue; }
                int up = close, down = close;
                while (up < n - 1 && In(up)) up++;
                while (down > 0 && In(down)) down--;
                if (!In(up)) arms.Add(Make(up, 1));
                if (!In(down)) arms.Add(Make(down, -1));
            }
            if (arms.Count < 2) return false;
            var hull = Hull(arms.SelectMany(a => new[] { a.left, a.right }));
            if (hull.Count < 3) return false;

            float high = arms.Average(a => a.span.mid[a.at].y);
            foreach (var h in hull) high = Mathf.Max(high, Ground(Vector3.Lerp(h, center, 0.1f)) + 0.1f);
            high = Mathf.Max(high, Ground(center) + 0.1f) + LandingLift;

            foreach (var s in own)
            {
                var lift = new float[s.mid.Length];
                for (int i = 0; i < lift.Length; i++)
                {
                    float full = high - LandingLift - s.mid[i].y;
                    if (Within(hull, s.mid[i], 0.3f)) { lift[i] = full; continue; }
                    foreach (var a in arms.Where(a => a.span == s && (i - a.at) * a.way >= 0))
                    {
                        float far = Mathf.Abs(i - a.at) / RampSteps;
                        if (far < 1f) lift[i] = (high - LandingLift - s.mid[a.at].y) * Mathf.SmoothStep(1f, 0f, far);
                    }
                }
                for (int i = 0; i < s.points.Length; i++) s.points[i].y += lift[Nearest(s.mid, s.points[i])];
                for (int i = 0; i < lift.Length; i++) { s.left[i].y += lift[i]; s.right[i].y += lift[i]; s.mid[i].y += lift[i]; }
                s.changed = true;
            }
            for (int i = 0; i < hull.Count; i++) hull[i] = V(hull[i].x, high, hull[i].z);

            var posts = new List<Vector3>();
            foreach (var s in own)
            {
                var pieces = Enumerable.Range(0, s.faces.Length).SelectMany(m => Pieces(s.faces[m], s.points).Select(q => (part: m, q.faces, q.bounds))).ToList();
                bool Upright(Bounds b) => Mathf.Max(b.size.x, b.size.z) < 0.6f && b.size.y > 1.2f;
                var fallen = pieces.Where(q => Upright(q.bounds) && q.bounds.max.y > high - 0.2f && Within(hull, q.bounds.center, 0.35f)).Select(q => q.bounds.center).ToList();
                bool Gone(int[] faces, Bounds b)
                {
                    if (b.max.y < high - 0.7f) return false;
                    if (Within(hull, b.center, Upright(b) ? 0.35f : -0.05f)) return true;
                    if (fallen.Any(f => Flat(b.center - f).magnitude < 0.75f && b.min.y > high - 0.3f)) return true;
                    return Mathf.Max(b.size.x, b.size.z) > 1f && b.center.y > high + 0.2f && faces.Any(k => Within(hull, s.points[k], 0.3f));
                }
                foreach (var part in pieces.GroupBy(q => q.part))
                    s.faces[part.Key] = part.Where(q => !Gone(q.faces, q.bounds)).SelectMany(q => q.faces).ToArray();
                posts.AddRange(pieces.Where(q => Upright(q.bounds) && q.bounds.max.y > high + 0.5f && !Gone(q.faces, q.bounds)).Select(q => V(q.bounds.center.x, q.bounds.max.y, q.bounds.center.z)));
            }

            var owner = own.OrderByDescending(s => s.width).First();
            var look = TimbersOf(new[] { "swamp", "fire", "mount", "pen", "coral", "desert" }.FirstOrDefault(r => owner.name.Contains(" " + r + " ")) ?? (owner.name.StartsWith("Way Lantern") ? "swamp" : ""));
            var kit = owner.extra;
            var random = new System.Random(Seed(owner.name + arms.Count));
            var main = arms.OrderByDescending(a => a.span.width).First();
            Vector3 across = Flat(main.right - main.left).normalized, along = V(-across.z, 0f, across.x);
            float start = hull.Min(h => Vector3.Dot(h, along)), end = hull.Max(h => Vector3.Dot(h, along));
            int rows = Mathf.Max(1, Mathf.RoundToInt((end - start) / 0.46f));
            for (int i = 0; i < rows; i++)
            {
                float from = Mathf.Lerp(start, end, i / (float)rows) + 0.02f, to = Mathf.Lerp(start, end, (i + 1f) / rows) - 0.02f;
                var plank = Cut(Cut(hull, along * from, along), along * to, -along);
                if (plank.Count < 3) continue;
                var outline = plank.Select(owner.Local).Select(q => new Vector2(q.x, -q.z)).ToArray();
                if (outline.Select((q, k) => { var r = outline[(k + 1) % outline.Length]; return q.x * r.y - q.y * r.x; }).Sum() < 0f) Array.Reverse(outline);
                kit.Use(look.material).Tint(random.NextDouble() < 0.5 ? look.plankA : look.plankB, Mathf.Lerp(0.92f, 1.06f, (float)random.NextDouble()));
                kit.Extrude(V(0f, high - 0.15f - owner.body.transform.position.y, 0f), outline, 0.15f, V(-90f, 0f, 0f), 0.02f);
            }

            bool rails = own.Any(s => s.rails);
            bool Door(int i) => arms.Any(a => { Vector3 p = hull[i], q = hull[(i + 1) % hull.Count]; bool Is(Vector3 u, Vector3 v) => Flat(u - v).magnitude < 0.05f; return Is(p, a.left) && Is(q, a.right) || Is(p, a.right) && Is(q, a.left); });
            bool Open(int i)
            {
                Vector3 p = hull[i], q = hull[(i + 1) % hull.Count], way = Flat(q - p).normalized, beyond = (p + q) / 2f + V(way.z, 0f, -way.x) * 0.7f;
                if (Door(i) || Flat(q - p).magnitude < 0.7f || Ground(beyond) > high - 0.45f) return true;
                return Physics.RaycastAll(beyond + Vector3.up * 0.6f, Vector3.down, 1.3f).Any(h => !(h.collider is TerrainCollider) && h.collider.enabled && !h.collider.isTrigger && h.point.y > high - 0.5f);
            }
            var middle = hull.Aggregate(Vector3.zero, (sum, v) => sum + v) / hull.Count;
            Vector3 Inset(int i) => hull[i] + Flat(middle - hull[i]).normalized * 0.12f;
            for (int i = 0; i < hull.Count; i++)
            {
                int j = (i + 1) % hull.Count, before = (i + hull.Count - 1) % hull.Count;
                kit.Use(look.material).Tint(look.rail).Beam(owner.Local(Inset(i)) + V(0f, -0.1f, 0f), owner.Local(Inset(j)) + V(0f, -0.1f, 0f), 0.2f, 0.24f, 0.03f);
                bool tall = rails && (!Open(i) || !Open(before));
                var foot = Inset(i);
                float top = tall ? 1.02f : 0.06f;
                kit.Tint(look.post).Rod(owner.Local(V(foot.x, Floor(foot) - 0.7f, foot.z)), owner.Local(foot + Vector3.up * top), 0.16f, 0.12f, 10);
                if (!tall) continue;
                var tip = foot + Vector3.up * (top - 0.14f);
                kit.Use("paint").Tint(look.rope);
                void Line(Vector3 to) { kit.Rope(owner.Local(tip), owner.Local(to), 0.1f, 0.045f, 5); kit.Rope(owner.Local(tip - Vector3.up * 0.42f), owner.Local(to - Vector3.up * 0.42f), 0.08f, 0.038f, 4); }
                if (!Open(i)) Line(Inset(j) + Vector3.up * (top - 0.14f));
                foreach (var a in arms.Where(a => Flat(a.left - hull[i]).magnitude < 0.05f || Flat(a.right - hull[i]).magnitude < 0.05f))
                {
                    var line = a.span.mid;
                    var way = Flat(line[Mathf.Clamp(a.at + a.way * 4, 0, line.Length - 1)] - line[Mathf.Clamp(a.at - a.way, 0, line.Length - 1)]).normalized;
                    var next = posts.Where(q => Flat(q - foot).magnitude < 3.4f && Flat(q - foot).magnitude > 0.3f && Vector3.Angle(way, Flat(q - foot)) < 28f).OrderBy(q => Flat(q - foot).sqrMagnitude).Take(1).ToArray();
                    if (next.Length > 0) Line(next[0] - Vector3.up * 0.14f);
                }
            }

            int first = owner.floor.Count, count = hull.Count;
            owner.floor.AddRange(hull);
            owner.floor.AddRange(hull.Select(h => h + Vector3.down * 0.35f));
            for (int i = 0; i < count; i++)
            {
                int j = (i + 1) % count;
                if (i > 0 && j > 0) { owner.floorFaces.AddRange(new[] { first, first + j, first + i }); owner.floorFaces.AddRange(new[] { first + count, first + count + i, first + count + j }); }
                owner.floorFaces.AddRange(new[] { first + i, first + j, first + count + i, first + j, first + count + j, first + count + i });
            }
            Debug.Log($"[이음새] {middle.x:0.0} {high:0.00} {middle.z:0.0} 갈래 {arms.Count} | {string.Join(", ", own.Select(s => s.name))}");
            return true;
        }
    }

    sealed partial class Kit
    {
        [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
        public struct Raw { public Vector3 at; public uint normalA, normalB, tone, smooth; }

        public static Raw[] Read(UnityEngine.Mesh mesh)
        {
            using (var data = UnityEngine.Mesh.AcquireReadOnlyMeshData(mesh)) return data[0].GetVertexData<Raw>().ToArray();
        }

        public void Join(UnityEngine.Mesh mesh, UnityEngine.Material[] looks, Raw[] dots, int[][] faces)
        {
            var keys = skins.Where(s => s.Value.faces.Count > 0).Select(s => s.Key).ToArray();
            var all = dots.ToList();
            var parts = faces.Select(f => f.ToList()).ToArray();
            if (keys.Length > 0)
            {
                var own = Bake(keys);
                for (int k = 0; k < keys.Length; k++)
                    parts[Mathf.Max(0, Array.IndexOf(looks, Look(keys[k])))].AddRange(own.GetTriangles(k).Select(i => i + dots.Length));
                all.AddRange(Read(own));
                UnityEngine.Object.DestroyImmediate(own);
            }
            var used = parts.SelectMany(p => p).Distinct().OrderBy(i => i).ToArray();
            var place = new Dictionary<int, int>();
            for (int i = 0; i < used.Length; i++) place[used[i]] = i;
            var layout = mesh.GetVertexAttributes();
            mesh.Clear();
            mesh.indexFormat = used.Length > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16;
            mesh.SetVertexBufferParams(used.Length, layout);
            mesh.SetVertexBufferData(used.Select(i => all[i]).ToArray(), 0, 0, used.Length);
            mesh.subMeshCount = parts.Length;
            for (int s = 0; s < parts.Length; s++) mesh.SetTriangles(parts[s].Select(i => place[i]).ToArray(), s);
            mesh.RecalculateBounds();
        }
    }
}
