using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

namespace TinyWorld
{
    [ExecuteAlways]
    public class WorldFlora : MonoBehaviour
    {
        [System.Serializable]
        public class Kind
        {
            public string name;
            public Mesh mesh;
            [Tooltip("멀리서 쓰는 가벼운 모양")] public Mesh farMesh;
            public Material[] materials;
            [Tooltip("땅에 닿는 반지름 (크기 1일 때)")] public float foot;
            [Tooltip("부딪히는 기둥 반지름. 0이면 지나간다")] public float trunk;
            [Tooltip("모양 그대로 부딪힌다")] public bool rock;
            [Tooltip("물 위에 뜬다")] public bool floats;
            [Tooltip("이 거리까지 자세한 모양으로 보인다")] public float range;
            [Tooltip("이 거리부터 안 보인다")] public float reach;
        }

        class Drawing
        {
            public readonly List<Matrix4x4> near = new List<Matrix4x4>(), middle = new List<Matrix4x4>(), far = new List<Matrix4x4>();
        }

        class Patch
        {
            public Bounds bounds;
            public readonly List<(int kind, List<Matrix4x4> places)> plants = new List<(int, List<Matrix4x4>)>();
        }

        public Kind[] kinds;

        const float PatchSize = 30f;
        const float ShadowReach = 40f;
        const float ShadowEnd = 100f;
        const int Batch = 450;

        readonly List<Patch> patches = new List<Patch>();
        readonly Plane[] planes = new Plane[6];
        Drawing[] drawings;

        void OnEnable()
        {
            var order = WorldLayout.PlantKinds.Select(name => System.Array.FindIndex(kinds, k => k.name == name)).ToArray();
            drawings = kinds.Select(k => new Drawing()).ToArray();
            foreach (var group in WorldLayout.Plants.GroupBy(p => (Mathf.FloorToInt(p.position.x / PatchSize), Mathf.FloorToInt(p.position.y / PatchSize))))
            {
                var patch = new Patch();
                var places = new List<Matrix4x4>[kinds.Length];
                var solids = new GameObject("Flora") { hideFlags = HideFlags.DontSave };
                solids.transform.SetParent(transform, false);
                bool first = true;
                foreach (var plant in group)
                {
                    int index = order[plant.kind];
                    var kind = kinds[index];
                    var matrix = Stand(plant, kind);
                    if (places[index] == null) patch.plants.Add((index, places[index] = new List<Matrix4x4>()));
                    places[index].Add(matrix);
                    var bounds = new Bounds(matrix.MultiplyPoint3x4(kind.mesh.bounds.center), Vector3.one * kind.mesh.bounds.size.magnitude * plant.size);
                    if (first) patch.bounds = bounds; else patch.bounds.Encapsulate(bounds);
                    first = false;
                    AddSolid(solids, kind, matrix, plant.size);
                }
                patches.Add(patch);
            }
            RenderPipelineManager.beginCameraRendering += Draw;
        }

        void OnDisable()
        {
            RenderPipelineManager.beginCameraRendering -= Draw;
            patches.Clear();
            for (int i = transform.childCount - 1; i >= 0; i--)
                if (Application.isPlaying) Destroy(transform.GetChild(i).gameObject);
                else DestroyImmediate(transform.GetChild(i).gameObject);
        }

        static Matrix4x4 Stand(WorldLayout.Plant plant, Kind kind)
        {
            float reach = kind.foot * plant.size;
            var at = WorldLayout.OnGround(plant.position);
            float x = WorldLayout.Height(at.x + reach, at.z) - WorldLayout.Height(at.x - reach, at.z);
            float z = WorldLayout.Height(at.x, at.z + reach) - WorldLayout.Height(at.x, at.z - reach);
            var turn = Quaternion.Euler(0f, plant.turn, 0f);
            if (kind.floats) return Matrix4x4.TRS(new Vector3(at.x, WorldLayout.WaterLevel + 0.02f, at.z), turn, Vector3.one * plant.size);
            if (kind.rock || kind.trunk == 0f)
            {
                turn = Quaternion.FromToRotation(Vector3.up, new Vector3(-x, 2f * reach, -z)) * turn;
                at.y -= reach * 0.18f;
            }
            else at.y = WorldLayout.Lowest(plant.position, reach);
            return Matrix4x4.TRS(at, turn, Vector3.one * plant.size);
        }

        static void AddSolid(GameObject owner, Kind kind, Matrix4x4 matrix, float size)
        {
            if (kind.rock)
            {
                if (kind.mesh.bounds.size.y * size < 0.5f) return;
                var rock = new GameObject("Rock") { hideFlags = HideFlags.DontSave };
                rock.transform.SetParent(owner.transform, false);
                rock.transform.SetPositionAndRotation(matrix.GetPosition(), matrix.rotation);
                rock.transform.localScale = Vector3.one * size;
                var shape = rock.AddComponent<MeshCollider>();
                shape.convex = true;
                shape.sharedMesh = kind.farMesh;
                return;
            }
            if (kind.trunk == 0f) return;
            var trunk = owner.AddComponent<CapsuleCollider>();
            trunk.center = matrix.GetPosition() + Vector3.up * 1.5f;
            trunk.radius = kind.trunk * size;
            trunk.height = 4f;
        }

        void Draw(ScriptableRenderContext context, Camera camera)
        {
            if (camera.cameraType == CameraType.Preview) return;
            GeometryUtility.CalculateFrustumPlanes(camera, planes);
            var eye = camera.transform.position;
            foreach (var patch in patches)
            {
                float distance = Mathf.Sqrt(patch.bounds.SqrDistance(eye));
                if (distance > camera.farClipPlane || distance > ShadowReach && !GeometryUtility.TestPlanesAABB(planes, patch.bounds)) continue;
                foreach (var (kind, places) in patch.plants)
                {
                    if (distance < kinds[kind].range) drawings[kind].near.AddRange(places);
                    else if (distance < kinds[kind].reach) (distance < ShadowEnd ? drawings[kind].middle : drawings[kind].far).AddRange(places);
                }
            }
            for (int i = 0; i < kinds.Length; i++)
            {
                Render(camera, kinds[i].mesh, kinds[i].materials, drawings[i].near, ShadowCastingMode.On);
                Render(camera, kinds[i].farMesh, kinds[i].materials, drawings[i].middle, ShadowCastingMode.On);
                Render(camera, kinds[i].farMesh, kinds[i].materials, drawings[i].far, ShadowCastingMode.Off);
            }
        }

        static void Render(Camera camera, Mesh mesh, Material[] materials, List<Matrix4x4> places, ShadowCastingMode shadows)
        {
            for (int start = 0; start < places.Count; start += Batch)
                for (int part = 0; part < materials.Length; part++)
                {
                    var how = new RenderParams(materials[part])
                    {
                        camera = camera,
                        shadowCastingMode = shadows,
                        receiveShadows = true,
                        worldBounds = new Bounds(camera.transform.position, Vector3.one * 4000f)
                    };
                    Graphics.RenderMeshInstanced(how, mesh, part, places, Mathf.Min(Batch, places.Count - start), start);
                }
            places.Clear();
        }
    }
}
