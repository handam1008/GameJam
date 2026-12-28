using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using TinyWorld;
using UnityEngine;

namespace CJY.Nature.Editor
{
    /// <summary>Read-only comparison of the original generated terrain shape.</summary>
    public static class TerrainIntegrity
    {
        [Serializable]
        public sealed class Signature
        {
            public int terrainCount;
            public int colliderMeshes;
            public long colliderVertices;
            public long colliderTriangles;
            public int renderMeshes;
            public long renderVertices;
            public long renderTriangles;
            public string colliderGeometrySha256;
            public string renderGeometrySha256;
            public string worldMapSha256;
            public string combinedSha256;
        }

        public static Signature Capture(GameObject field)
        {
            if (field == null) throw new ArgumentNullException(nameof(field));
            var terrains = field.GetComponentsInChildren<WorldTerrain>(true)
                .OrderBy(t => HierarchyPath(t.transform, field.transform), StringComparer.Ordinal).ToArray();
            if (terrains.Length == 0) throw new InvalidOperationException("No WorldTerrain exists under Field.");
            var map = Resources.Load<TextAsset>("WorldMap");
            if (map == null) throw new InvalidOperationException("The original WorldMap resource is missing.");
            var result = new Signature { terrainCount = terrains.Length, worldMapSha256 = Hash(map.bytes) };

            using (var collision = new MemoryStream())
            using (var rendering = new MemoryStream())
            using (var cw = new BinaryWriter(collision, Encoding.UTF8, true))
            using (var rw = new BinaryWriter(rendering, Encoding.UTF8, true))
            {
                cw.Write("CJY terrain collision v1");
                rw.Write("CJY terrain rendering v1");
                cw.Write(terrains.Length);
                rw.Write(terrains.Length);
                foreach (var terrain in terrains)
                {
                    string terrainPath = HierarchyPath(terrain.transform, field.transform);
                    cw.Write(terrainPath);
                    rw.Write(terrainPath);
                    var colliders = terrain.GetComponentsInChildren<MeshCollider>(true)
                        .OrderBy(c => HierarchyPath(c.transform, field.transform), StringComparer.Ordinal).ToArray();
                    var filters = terrain.GetComponentsInChildren<MeshFilter>(true)
                        .OrderBy(f => HierarchyPath(f.transform, field.transform), StringComparer.Ordinal).ToArray();
                    cw.Write(colliders.Length);
                    rw.Write(filters.Length);
                    foreach (var collider in colliders)
                    {
                        cw.Write(HierarchyPath(collider.transform, field.transform));
                        cw.Write(collider.enabled);
                        cw.Write(collider.isTrigger);
                        cw.Write(collider.convex);
                        WriteMatrix(cw, collider.transform.localToWorldMatrix);
                        WriteMesh(cw, collider.sharedMesh, ref result.colliderVertices, ref result.colliderTriangles);
                        result.colliderMeshes++;
                    }
                    foreach (var filter in filters)
                    {
                        rw.Write(HierarchyPath(filter.transform, field.transform));
                        WriteMatrix(rw, filter.transform.localToWorldMatrix);
                        WriteMesh(rw, filter.sharedMesh, ref result.renderVertices, ref result.renderTriangles);
                        result.renderMeshes++;
                    }
                }
                cw.Flush();
                rw.Flush();
                result.colliderGeometrySha256 = Hash(collision.ToArray());
                result.renderGeometrySha256 = Hash(rendering.ToArray());
            }
            result.combinedSha256 = Hash(Encoding.UTF8.GetBytes(result.worldMapSha256 + "\n" +
                result.colliderGeometrySha256 + "\n" + result.renderGeometrySha256));
            return result;
        }

        public static void AssertUnchanged(Signature original, Signature current)
        {
            if (original == null || current == null ||
                !string.Equals(original.combinedSha256, current.combinedSha256, StringComparison.Ordinal))
                throw new InvalidOperationException("Original terrain geometry, transforms, collision mesh or WorldMap data changed.");
        }

        static void WriteMesh(BinaryWriter writer, Mesh mesh, ref long vertexCount, ref long triangleCount)
        {
            if (mesh == null) throw new InvalidOperationException("Terrain has a missing mesh.");
            var vertices = mesh.vertices;
            writer.Write(vertices.Length);
            foreach (var vertex in vertices)
            {
                writer.Write(vertex.x);
                writer.Write(vertex.y);
                writer.Write(vertex.z);
            }
            vertexCount += vertices.Length;
            writer.Write(mesh.subMeshCount);
            for (int submesh = 0; submesh < mesh.subMeshCount; submesh++)
            {
                var topology = mesh.GetTopology(submesh);
                var indices = mesh.GetIndices(submesh, true);
                writer.Write((int)topology);
                writer.Write(indices.Length);
                foreach (int index in indices) writer.Write(index);
                if (topology == MeshTopology.Triangles) triangleCount += indices.Length / 3;
            }
        }

        static void WriteMatrix(BinaryWriter writer, Matrix4x4 matrix)
        {
            for (int row = 0; row < 4; row++)
                for (int column = 0; column < 4; column++) writer.Write(matrix[row, column]);
        }

        static string HierarchyPath(Transform item, Transform root)
        {
            string path = "";
            for (var t = item; t != null; t = t.parent)
            {
                string part = t.name + "[" + t.GetSiblingIndex().ToString("D6", System.Globalization.CultureInfo.InvariantCulture) + "]";
                path = path.Length == 0 ? part : part + "/" + path;
                if (t == root) return path;
            }
            throw new InvalidOperationException("Terrain object is outside the supplied Field root.");
        }

        static string Hash(byte[] bytes)
        {
            using (var sha = SHA256.Create())
                return BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-", "").ToLowerInvariant();
        }
    }
}
