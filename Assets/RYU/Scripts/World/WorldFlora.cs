using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

namespace TinyWorld
{
    [ExecuteAlways]
    public class WorldFlora : MonoBehaviour
    {
        public Material material;

        const float ChunkSize = 60f;

        readonly List<Vector3> vertices = new List<Vector3>();
        readonly List<Vector3> normals = new List<Vector3>();
        readonly List<Color> colors = new List<Color>();
        readonly List<int> triangles = new List<int>();
        readonly List<Vector3> ball = new List<Vector3>();
        readonly List<int> ballTriangles = new List<int>();
        System.Random random;

        float Next(float min, float max) => min + (float)random.NextDouble() * (max - min);

        void OnEnable()
        {
            random = new System.Random(3);
            BuildBall();
            foreach (var chunk in WorldLayout.Plants.GroupBy(p => (Mathf.FloorToInt(p.position.x / ChunkSize), Mathf.FloorToInt(p.position.y / ChunkSize))))
            {
                var go = new GameObject("Flora") { hideFlags = HideFlags.DontSave };
                go.transform.SetParent(transform, false);
                foreach (var plant in chunk) Add(plant, go);
                Commit(go);
            }
        }

        void OnDisable()
        {
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                var child = transform.GetChild(i).gameObject;
                var mesh = child.GetComponent<MeshFilter>().sharedMesh;
                if (Application.isPlaying) { Destroy(mesh); Destroy(child); }
                else { DestroyImmediate(mesh); DestroyImmediate(child); }
            }
        }

        void Add(WorldLayout.Plant plant, GameObject owner)
        {
            var at = WorldLayout.OnGround(plant.position, -0.1f);
            plant.root = plant.root.linear;
            plant.tip = plant.tip.linear;
            Color wood = Palette.Wood.linear, dark = Palette.WoodDark.linear;
            float s = plant.size;
            switch (plant.kind)
            {
                case 0:
                    Cone(at, s * 0.16f, s * 0.1f, s * 1.3f, 6, wood, dark);
                    var crown = at + Vector3.up * s * 1.75f;
                    Blob(crown, new Vector3(s * 0.85f, s * 0.8f, s * 0.85f), plant.root, plant.tip);
                    float turn = Next(0f, 360f);
                    for (int i = 0; i < 3; i++)
                        Blob(crown + Quaternion.Euler(0f, turn + i * 120f, 0f) * new Vector3(0f, (i - 1.6f) * s * 0.14f, s * 0.55f), Vector3.one * s * 0.55f, plant.root, plant.tip);
                    Trunk(owner, at, s * 0.17f);
                    break;
                case 1:
                    Cone(at, s * 0.13f, s * 0.1f, s * 0.7f, 6, dark, dark);
                    for (int i = 0; i < 3; i++) Cone(at + Vector3.up * s * (0.5f + i * 0.6f), s * (0.85f - i * 0.2f), 0.02f, s * 1.1f, 8, plant.root, plant.tip);
                    Trunk(owner, at, s * 0.17f);
                    break;
                case 2:
                    Blob(at + Vector3.up * s * 0.25f, new Vector3(s * Next(0.7f, 1f), s * Next(0.6f, 0.9f), s * Next(0.7f, 1f)), plant.root, plant.tip);
                    Trunk(owner, at, s * 0.7f);
                    break;
                default:
                    Blob(at + Vector3.up * s * 0.7f, new Vector3(s * 0.42f, s * 0.9f, s * 0.42f), plant.root, plant.tip);
                    Blob(at + new Vector3(s * 0.5f, s * 0.75f, 0f), new Vector3(s * 0.25f, s * 0.45f, s * 0.25f), plant.root, plant.tip);
                    Trunk(owner, at, s * 0.35f);
                    break;
            }
        }

        static void Trunk(GameObject owner, Vector3 at, float radius)
        {
            var trunk = owner.AddComponent<CapsuleCollider>();
            trunk.center = at + Vector3.up * 1.5f;
            trunk.radius = radius;
            trunk.height = 3f;
        }

        void BuildBall()
        {
            ball.Clear(); ballTriangles.Clear();
            float g = (1f + Mathf.Sqrt(5f)) * 0.5f;
            foreach (var p in new[] { new Vector3(-1, g, 0), new Vector3(1, g, 0), new Vector3(-1, -g, 0), new Vector3(1, -g, 0), new Vector3(0, -1, g), new Vector3(0, 1, g), new Vector3(0, -1, -g), new Vector3(0, 1, -g), new Vector3(g, 0, -1), new Vector3(g, 0, 1), new Vector3(-g, 0, -1), new Vector3(-g, 0, 1) })
                ball.Add(p.normalized);
            var faces = new[] { 0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11, 1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8, 3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9, 4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1 };
            var middle = new Dictionary<(int, int), int>();
            int Middle(int a, int b)
            {
                var key = (Mathf.Min(a, b), Mathf.Max(a, b));
                if (middle.TryGetValue(key, out int index)) return index;
                ball.Add((ball[a] + ball[b]).normalized);
                return middle[key] = ball.Count - 1;
            }
            for (int i = 0; i < faces.Length; i += 3)
            {
                int a = faces[i], b = faces[i + 1], c = faces[i + 2], ab = Middle(a, b), bc = Middle(b, c), ca = Middle(c, a);
                ballTriangles.AddRange(new[] { a, ab, ca, b, bc, ab, c, ca, bc, ab, bc, ca });
            }
        }

        void Blob(Vector3 center, Vector3 radius, Color root, Color tip)
        {
            int start = vertices.Count;
            foreach (var n in ball)
            {
                vertices.Add(center + Vector3.Scale(n, radius));
                normals.Add(new Vector3(n.x / radius.x, n.y / radius.y, n.z / radius.z).normalized);
                colors.Add(Color.Lerp(root, tip, Mathf.SmoothStep(0f, 1f, n.y * 0.8f + 0.3f)));
            }
            foreach (int i in ballTriangles) triangles.Add(start + i);
        }

        void Cone(Vector3 foot, float bottom, float top, float height, int sides, Color root, Color tip)
        {
            int start = vertices.Count;
            float slope = (bottom - top) / height;
            for (int i = 0; i <= sides; i++)
            {
                float a = i * Mathf.PI * 2f / sides;
                var side = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                var normal = new Vector3(side.x, slope, side.z).normalized;
                vertices.Add(foot + side * bottom); normals.Add(normal); colors.Add(root);
                vertices.Add(foot + side * top + Vector3.up * height); normals.Add(normal); colors.Add(tip);
                if (i == sides) continue;
                int v = start + i * 2;
                triangles.AddRange(new[] { v, v + 1, v + 2, v + 2, v + 1, v + 3 });
            }
        }

        void Commit(GameObject go)
        {
            var mesh = new Mesh { indexFormat = IndexFormat.UInt32, name = "Flora", hideFlags = HideFlags.DontSave };
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetColors(colors);
            mesh.SetUVs(3, normals);
            mesh.SetTriangles(triangles, 0);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = material;
            vertices.Clear(); normals.Clear(); colors.Clear(); triangles.Clear();
        }
    }
}
