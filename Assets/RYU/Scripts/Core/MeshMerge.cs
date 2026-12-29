using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

namespace TinyWorld
{
    public static class MeshMerge
    {
        static readonly int Sway = Shader.PropertyToID("_Sway");
        static readonly Dictionary<GameObject, GameObject> templates = new Dictionary<GameObject, GameObject>();

        public static GameObject Copy(GameObject prefab, Transform parent)
        {
            if (!templates.TryGetValue(prefab, out var template) || template == null)
            {
                template = Object.Instantiate(prefab);
                template.name = prefab.name;
                Merge(template.transform);
                template.SetActive(false);
                templates[prefab] = template;
            }
            var copy = Object.Instantiate(template, parent, false);
            copy.SetActive(true);
            return copy;
        }

        public static void Merge(Transform root)
        {
            var groups = root.GetComponentsInChildren<MeshRenderer>()
                .Where(CanMerge)
                .GroupBy(r => (Mover(r.transform, root), r.sharedMaterial, r.shadowCastingMode))
                .Where(g => g.Count() > 1)
                .ToList();
            foreach (var group in groups) MergeGroup(group.Key.Item1, group.Key.sharedMaterial, group.Key.shadowCastingMode, group.ToList());
        }

        static bool CanMerge(MeshRenderer renderer)
        {
            var filter = renderer.GetComponent<MeshFilter>();
            var material = renderer.sharedMaterial;
            return filter != null && filter.sharedMesh != null && filter.sharedMesh.isReadable && filter.sharedMesh.subMeshCount == 1
                && material != null && material.HasProperty(Sway) && material.GetFloat(Sway) == 0f;
        }

        static Transform Mover(Transform t, Transform root)
        {
            while (t != root && t.GetComponent<Wobble>() == null) t = t.parent;
            return t;
        }

        static void MergeGroup(Transform owner, Material material, ShadowCastingMode shadows, List<MeshRenderer> parts)
        {
            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var outlines = new List<Vector3>();
            var heights = new List<Vector2>();
            var colors = new List<Color>();
            var triangles = new List<int>();
            var smooth = new List<Vector3>();
            foreach (var part in parts)
            {
                var filter = part.GetComponent<MeshFilter>();
                var mesh = filter.sharedMesh;
                var matrix = owner.worldToLocalMatrix * part.transform.localToWorldMatrix;
                var turn = matrix.inverse.transpose;
                int start = vertices.Count;
                var normal = mesh.normals;
                mesh.GetUVs(3, smooth);
                vertices.AddRange(mesh.vertices.Select(v => matrix.MultiplyPoint3x4(v)));
                heights.AddRange(mesh.vertices.Select(v => new Vector2(v.y, 1f)));
                normals.AddRange(normal.Select(n => turn.MultiplyVector(n).normalized));
                outlines.AddRange((smooth.Count == normal.Length ? smooth : (IEnumerable<Vector3>)normal).Select(n => turn.MultiplyVector(n).normalized));
                var tones = mesh.colors;
                colors.AddRange(tones.Length > 0 ? tones : Enumerable.Repeat(Color.white, normal.Length));
                var indices = mesh.triangles;
                bool flip = matrix.determinant < 0f;
                for (int i = 0; i < indices.Length; i += 3)
                {
                    triangles.Add(start + indices[i]);
                    triangles.Add(start + indices[i + (flip ? 2 : 1)]);
                    triangles.Add(start + indices[i + (flip ? 1 : 2)]);
                }
                Object.DestroyImmediate(part);
                Object.DestroyImmediate(filter);
            }
            var merged = new Mesh { name = material.name, indexFormat = vertices.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            merged.SetVertices(vertices);
            merged.SetNormals(normals);
            merged.SetUVs(3, outlines);
            merged.SetUVs(4, heights);
            merged.SetColors(colors);
            merged.SetTriangles(triangles, 0);
            var go = new GameObject(material.name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(owner, false);
            go.GetComponent<MeshFilter>().sharedMesh = merged;
            var renderer = go.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = shadows;
        }
    }
}
