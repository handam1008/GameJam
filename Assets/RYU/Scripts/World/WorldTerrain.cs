using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace TinyWorld
{
    [ExecuteAlways]
    public class WorldTerrain : MonoBehaviour
    {
        public Material material;

        const int ChunkCells = 64;
        const float WallHeight = 14f;

        void OnEnable()
        {
            for (int z = 0; z < WorldLayout.Rows - 1; z += ChunkCells)
                for (int x = 0; x < WorldLayout.Columns - 1; x += ChunkCells)
                    BuildChunk(x, z);
            BuildShore();
        }

        void OnDisable()
        {
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                var child = transform.GetChild(i).gameObject;
                var mesh = child.GetComponent<MeshCollider>().sharedMesh;
                var face = child.TryGetComponent<MeshFilter>(out var filter) && filter.sharedMesh != mesh ? filter.sharedMesh : null;
                if (Application.isPlaying) { Destroy(mesh); Destroy(face); Destroy(child); }
                else { DestroyImmediate(mesh); DestroyImmediate(face); DestroyImmediate(child); }
            }
        }

        GameObject Child(string name, Mesh mesh)
        {
            mesh.name = name;
            mesh.hideFlags = HideFlags.DontSave;
            var go = new GameObject(name) { hideFlags = HideFlags.DontSave };
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshCollider>().sharedMesh = mesh;
            return go;
        }

        void BuildChunk(int x0, int z0)
        {
            int nx = Mathf.Min(ChunkCells, WorldLayout.Columns - 1 - x0), nz = Mathf.Min(ChunkCells, WorldLayout.Rows - 1 - z0);
            var vertices = new Vector3[(nx + 1) * (nz + 1)];
            var normals = new Vector3[vertices.Length];
            var triangles = new int[nx * nz * 6];
            float cell = WorldLayout.Cell;
            for (int z = 0, v = 0, t = 0; z <= nz; z++)
                for (int x = 0; x <= nx; x++, v++)
                {
                    int c = x0 + x, r = z0 + z;
                    vertices[v] = new Vector3(WorldLayout.Origin.x + c * cell, WorldLayout.HeightAt(c, r), WorldLayout.Origin.y + r * cell);
                    normals[v] = new Vector3(WorldLayout.HeightAt(c - 1, r) - WorldLayout.HeightAt(c + 1, r), 2f * cell, WorldLayout.HeightAt(c, r - 1) - WorldLayout.HeightAt(c, r + 1)).normalized;
                    if (x == nx || z == nz) continue;
                    int up = v + nx + 1;
                    triangles[t++] = v; triangles[t++] = up; triangles[t++] = v + 1;
                    triangles[t++] = v + 1; triangles[t++] = up; triangles[t++] = up + 1;
                }
            var mesh = new Mesh { vertices = vertices, normals = normals, triangles = triangles };
            var go = Child("Ground", mesh);
            go.AddComponent<MeshFilter>().sharedMesh = CliffFace.Build(x0, z0, nx, nz, normals) ?? mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = material;
        }

        void BuildShore()
        {
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            var crossings = new List<Vector3>();
            for (int r = 0; r < WorldLayout.Rows - 1; r++)
                for (int c = 0; c < WorldLayout.Columns - 1; c++)
                {
                    // Follow the same diagonal as BuildChunk at coastlines and bridge approaches.
                    crossings.Clear();
                    Cross(crossings, c, r, c + 1, r);
                    Cross(crossings, c + 1, r, c, r + 1);
                    Cross(crossings, c, r + 1, c, r);
                    if (crossings.Count == 2) AddWall(vertices, triangles, crossings[0], crossings[1]);

                    crossings.Clear();
                    Cross(crossings, c + 1, r, c + 1, r + 1);
                    Cross(crossings, c + 1, r + 1, c, r + 1);
                    Cross(crossings, c, r + 1, c + 1, r);
                    if (crossings.Count == 2) AddWall(vertices, triangles, crossings[0], crossings[1]);
                }
            var mesh = new Mesh { indexFormat = IndexFormat.UInt32 };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            Child("Shore", mesh).layer = WorldLayout.ShoreLayer;
        }

        static void Cross(List<Vector3> crossings, int c0, int r0, int c1, int r1)
        {
            float a = WorldLayout.HeightAt(c0, r0) - WorldLayout.ShoreLimit, b = WorldLayout.HeightAt(c1, r1) - WorldLayout.ShoreLimit;
            if (a > 0f == b > 0f) return;
            float k = a / (a - b);
            crossings.Add(new Vector3(WorldLayout.Origin.x + Mathf.Lerp(c0, c1, k) * WorldLayout.Cell, WorldLayout.ShoreLimit - 2f, WorldLayout.Origin.y + Mathf.Lerp(r0, r1, k) * WorldLayout.Cell));
        }

        static void AddWall(List<Vector3> vertices, List<int> triangles, Vector3 a, Vector3 b)
        {
            int i = vertices.Count;
            vertices.Add(a); vertices.Add(b);
            vertices.Add(a + Vector3.up * WallHeight); vertices.Add(b + Vector3.up * WallHeight);
            triangles.AddRange(new[] { i, i + 1, i + 2, i + 1, i + 3, i + 2, i, i + 2, i + 1, i + 1, i + 2, i + 3 });
        }
    }
}
