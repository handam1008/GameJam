using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace TinyWorld
{
    [ExecuteAlways]
    public class GrassField : MonoBehaviour
    {
        class Layer
        {
            public Mesh mesh;
            public float width, reach;
            public GraphicsBuffer tiles;
            public MaterialPropertyBlock look;
            public readonly List<Vector2> places = new List<Vector2>();
        }

        public Material material;
        [Tooltip("가까운 곳에 더하는 1제곱미터당 풀잎 수")] public int nearBlades = 110;
        [Tooltip("어디에나 있는 1제곱미터당 풀잎 수")] public int farBlades = 32;
        [Tooltip("빽빽한 풀이 보이는 거리")] public float nearReach = 26f;
        [Tooltip("풀이 보이는 거리")] public float farReach = 85f;

        const int Side = 8;
        const float TileSize = 8f;
        const int MaxTiles = 1024;

        readonly Plane[] planes = new Plane[6];
        Texture2D heights;
        Layer[] layers;

        void OnEnable()
        {
            if (material == null) return;
            heights = new Texture2D(WorldLayout.Columns, WorldLayout.Rows, TextureFormat.RFloat, false, true) { hideFlags = HideFlags.DontSave, filterMode = FilterMode.Point };
            var data = new float[WorldLayout.Columns * WorldLayout.Rows];
            for (int r = 0, i = 0; r < WorldLayout.Rows; r++)
                for (int c = 0; c < WorldLayout.Columns; c++, i++) data[i] = WorldLayout.HeightAt(c, r);
            heights.SetPixelData(data, 0);
            heights.Apply(false, true);
            layers = new[]
            {
                new Layer { mesh = Clump(nearBlades, 3, 5), width = 0.021f, reach = nearReach },
                new Layer { mesh = Clump(farBlades, 2, 9), width = 0.036f, reach = farReach }
            };
            foreach (var layer in layers)
            {
                layer.tiles = new GraphicsBuffer(GraphicsBuffer.Target.Structured, MaxTiles, 8);
                layer.look = new MaterialPropertyBlock();
                layer.look.SetTexture("_HeightMap", heights);
                layer.look.SetBuffer("_Tiles", layer.tiles);
                layer.look.SetVector("_Grid", new Vector4(WorldLayout.Cell, WorldLayout.Columns, WorldLayout.Rows));
                layer.look.SetVector("_Clump", new Vector4(Side, TileSize / Side, layer.width, layer.reach));
            }
            RenderPipelineManager.beginCameraRendering += Draw;
        }

        void OnDisable()
        {
            RenderPipelineManager.beginCameraRendering -= Draw;
            if (layers == null) return;
            foreach (var layer in layers)
            {
                layer.tiles.Dispose();
                DestroyImmediate(layer.mesh);
            }
            DestroyImmediate(heights);
            layers = null;
        }

        static Mesh Clump(int blades, int steps, int seed)
        {
            var random = new System.Random(seed);
            var points = new List<Vector3>();
            var roots = new List<Vector4>();
            var triangles = new List<int>();
            for (int blade = 0; blade < blades; blade++)
            {
                var root = new Vector4((float)random.NextDouble(), (float)random.NextDouble(), (float)random.NextDouble(), (float)random.NextDouble());
                int start = points.Count;
                for (int step = 0; step < steps; step++)
                {
                    float t = step / (float)steps, wide = 1f - t * t * 0.75f;
                    points.Add(new Vector3(-wide, t)); points.Add(new Vector3(wide, t));
                    int i = start + step * 2;
                    if (step == steps - 1) triangles.AddRange(new[] { i, i + 2, i + 1 });
                    else triangles.AddRange(new[] { i, i + 2, i + 1, i + 1, i + 2, i + 3 });
                }
                points.Add(new Vector3(0f, 1f));
                while (roots.Count < points.Count) roots.Add(root);
            }
            var mesh = new Mesh { name = "Clump", hideFlags = HideFlags.DontSave };
            mesh.SetVertices(points);
            mesh.SetUVs(0, roots);
            mesh.SetTriangles(triangles, 0);
            return mesh;
        }

        void Draw(ScriptableRenderContext context, Camera camera)
        {
            if (camera.cameraType == CameraType.Preview) return;
            GeometryUtility.CalculateFrustumPlanes(camera, planes);
            var eye = camera.transform.position;
            foreach (var layer in layers)
            {
                Gather(layer, new Vector2(eye.x, eye.z));
                if (layer.places.Count == 0) continue;
                layer.tiles.SetData(layer.places);
                var how = new RenderParams(material) { camera = camera, matProps = layer.look, receiveShadows = true, worldBounds = new Bounds(eye, Vector3.one * layer.reach * 4f) };
                Graphics.RenderMeshPrimitives(how, layer.mesh, 0, layer.places.Count * Side * Side);
            }
        }

        void Gather(Layer layer, Vector2 eye)
        {
            layer.places.Clear();
            int range = Mathf.CeilToInt(layer.reach / TileSize), x0 = Mathf.FloorToInt(eye.x / TileSize), z0 = Mathf.FloorToInt(eye.y / TileSize);
            for (int z = z0 - range; z <= z0 + range; z++)
                for (int x = x0 - range; x <= x0 + range; x++)
                {
                    var corner = new Vector2(x, z) * TileSize;
                    var middle = corner + Vector2.one * TileSize / 2f;
                    if (Vector2.Distance(middle, eye) > layer.reach + TileSize * 0.75f || layer.places.Count == MaxTiles) continue;
                    float low = float.MaxValue, high = float.MinValue;
                    for (int k = 0; k < 9; k++)
                    {
                        float height = WorldLayout.Height(corner.x + k % 3 * TileSize / 2f, corner.y + k / 3 * TileSize / 2f);
                        low = Mathf.Min(low, height);
                        high = Mathf.Max(high, height);
                    }
                    if (high < WorldLayout.WaterLevel) continue;
                    var bounds = new Bounds(new Vector3(middle.x, (low + high) / 2f, middle.y), new Vector3(TileSize + 1f, high - low + 3f, TileSize + 1f));
                    if (GeometryUtility.TestPlanesAABB(planes, bounds)) layer.places.Add(corner);
                }
        }
    }
}
