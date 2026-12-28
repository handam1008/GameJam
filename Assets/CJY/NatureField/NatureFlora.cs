using System.Collections.Generic;
using System.IO;
using System.Linq;
using TinyWorld;
using UnityEngine;
using UnityEngine.Rendering;

namespace NatureField
{
    /// CJY 씬의 나무, 바위, 꽃. 심는 자리는 WorldMap이 아니라 plants 파일에서 읽으므로 맵이 바뀌어도 그대로다.
    [ExecuteAlways]
    public class NatureFlora : MonoBehaviour
    {
        [System.Serializable]
        public class Kind
        {
            public string name;
            public Mesh mesh;
            [Tooltip("멀리서 쓰는 모양. 비우면 멀리서 안 보인다")] public Mesh farMesh;
            public Material[] materials;
            [Tooltip("땅에 닿는 반지름 (크기 1일 때)")] public float foot;
            [Tooltip("부딪히는 기둥 반지름. 0이면 지나간다")] public float trunk;
            [Tooltip("모양 그대로 부딪힌다")] public bool rock;
            [Tooltip("이 거리까지 자세한 모양과 그림자가 나온다")] public float range;
        }

        struct Plant { public Vector2 position; public int kind; public float size, turn; }

        class Drawing { public readonly List<Matrix4x4> near = new List<Matrix4x4>(), far = new List<Matrix4x4>(); }

        class Group { public int kind; public float reach; public readonly List<Matrix4x4> places = new List<Matrix4x4>(); }

        class Patch { public Bounds bounds; public readonly List<Group> groups = new List<Group>(); }

        [Tooltip("심는 자리")] public TextAsset plants;
        [Tooltip("키의 이 배수보다 멀면 안 그린다. 작을수록 빠르다")] public float sightPerHeight = 200f;
        public Kind[] kinds;

        const float PatchSize = 30f;
        const float ShadowReach = 40f;
        const int Batch = 450;
        const string InkPass = "SRPDefaultUnlit";

        readonly List<Patch> patches = new List<Patch>();
        readonly Plane[] planes = new Plane[6];
        Drawing[] drawings;
        Material[][] farMaterials;

        void OnEnable()
        {
            if (plants == null) return;
            drawings = kinds.Select(k => new Drawing()).ToArray();
            var plain = kinds.SelectMany(k => k.materials).Distinct().ToDictionary(m => m, WithoutInk);
            farMaterials = kinds.Select(k => k.materials.Select(m => plain[m]).ToArray()).ToArray();
            foreach (var block in Read().GroupBy(p => (Mathf.FloorToInt(p.position.x / PatchSize), Mathf.FloorToInt(p.position.y / PatchSize))))
            {
                var patch = new Patch();
                var solids = new GameObject("Flora") { hideFlags = HideFlags.DontSave };
                solids.transform.SetParent(transform, false);
                foreach (var plant in block)
                {
                    var kind = kinds[plant.kind];
                    var matrix = Stand(plant, kind);
                    var group = patch.groups.Find(g => g.kind == plant.kind);
                    if (group == null) patch.groups.Add(group = new Group { kind = plant.kind });
                    group.places.Add(matrix);
                    var shape = kind.mesh.bounds;
                    group.reach = Mathf.Max(group.reach, kind.range, shape.size.magnitude * plant.size * sightPerHeight);
                    var bounds = new Bounds(matrix.MultiplyPoint3x4(shape.center), Vector3.one * shape.size.magnitude * plant.size);
                    if (patch.bounds.size == Vector3.zero) patch.bounds = bounds; else patch.bounds.Encapsulate(bounds);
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
            if (farMaterials != null)
                foreach (var material in farMaterials.SelectMany(m => m).Distinct()) DestroyImmediate(material);
            farMaterials = null;
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                var child = transform.GetChild(i).gameObject;
                if (child.hideFlags != HideFlags.DontSave) continue;
                if (Application.isPlaying) Destroy(child); else DestroyImmediate(child);
            }
        }

        /// 외곽선은 가까이에서만 보이므로 먼 것에는 그 단계를 뺀다.
        static Material WithoutInk(Material source)
        {
            var copy = new Material(source) { hideFlags = HideFlags.HideAndDontSave };
            copy.SetShaderPassEnabled(InkPass, false);
            return copy;
        }

        List<Plant> Read()
        {
            var found = new List<Plant>();
            using (var reader = new BinaryReader(new MemoryStream(plants.bytes)))
            {
                var order = new int[reader.ReadInt32()];
                for (int i = 0; i < order.Length; i++)
                {
                    string name = reader.ReadString();
                    order[i] = System.Array.FindIndex(kinds, k => k.name == name);
                    if (order[i] < 0) Debug.LogWarning($"식물 목록에 {name}이(가) 없어 건너뜁니다", this);
                }
                for (int left = reader.ReadInt32(); left > 0; left--)
                {
                    var plant = new Plant { position = new Vector2(reader.ReadSingle(), reader.ReadSingle()), kind = order[reader.ReadByte()], size = reader.ReadSingle(), turn = reader.ReadSingle() };
                    if (plant.kind >= 0) found.Add(plant);
                }
            }
            return found;
        }

        static Matrix4x4 Stand(Plant plant, Kind kind)
        {
            float reach = kind.foot * plant.size;
            var at = WorldLayout.OnGround(plant.position);
            var turn = Quaternion.Euler(0f, plant.turn, 0f);
            if (kind.rock || kind.trunk == 0f)
            {
                float x = WorldLayout.Height(at.x + reach, at.z) - WorldLayout.Height(at.x - reach, at.z);
                float z = WorldLayout.Height(at.x, at.z + reach) - WorldLayout.Height(at.x, at.z - reach);
                turn = Quaternion.FromToRotation(Vector3.up, new Vector3(-x, 2f * reach, -z)) * turn;
            }
            else at.y = WorldLayout.Lowest(plant.position, reach);
            return Matrix4x4.TRS(at, turn, Vector3.one * plant.size);
        }

        static void AddSolid(GameObject owner, Kind kind, Matrix4x4 matrix, float size)
        {
            if (kind.rock)
            {
                if (size < 0.4f) return;
                var rock = new GameObject("Rock") { hideFlags = HideFlags.DontSave };
                rock.transform.SetParent(owner.transform, false);
                rock.transform.SetPositionAndRotation(matrix.GetPosition(), matrix.rotation);
                rock.transform.localScale = Vector3.one * size;
                var shape = rock.AddComponent<MeshCollider>();
                shape.convex = true;
                shape.sharedMesh = kind.mesh;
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
                foreach (var group in patch.groups)
                {
                    if (distance < kinds[group.kind].range) drawings[group.kind].near.AddRange(group.places);
                    else if (distance < group.reach && kinds[group.kind].farMesh != null) drawings[group.kind].far.AddRange(group.places);
                }
            }
            for (int i = 0; i < kinds.Length; i++)
            {
                Render(camera, kinds[i].mesh, kinds[i].materials, drawings[i].near, ShadowCastingMode.On);
                Render(camera, kinds[i].farMesh, farMaterials[i], drawings[i].far, ShadowCastingMode.Off);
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
