using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using TinyWorld;
using UnityEngine;
using UnityEngine.Rendering;

namespace BasePlus
{
    /// 나무, 풀, 바위를 한 그루씩 골라 그린다. 원래 게임은 30m 묶음을 통째로 그려서, 화면 밖의 것까지 그림자 네 겹에 모두 들어갔다.
    /// 보이는 것과, 그림자가 화면에 드는 것만 남기므로 겉모습은 같다.
    public class FloraCull
    {
        const float ShadowReach = 40f, ShadowEnd = 100f, Sway = 0.4f, LongestShadow = 60f;
        const int Batch = 450;

        static readonly BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;

        class Row
        {
            public int kind;
            public List<Matrix4x4> places;
            /// 가운데와 반지름
            public Vector4[] balls;
        }

        class Patch
        {
            public Bounds bounds;
            public Row[] rows;
        }

        class Heap
        {
            public readonly List<Matrix4x4> places = new List<Matrix4x4>();
            Vector3 low, high;

            public void Add(in Matrix4x4 place, Vector4 ball)
            {
                Vector3 at = ball, size = Vector3.one * ball.w;
                low = places.Count == 0 ? at - size : Vector3.Min(low, at - size);
                high = places.Count == 0 ? at + size : Vector3.Max(high, at + size);
                places.Add(place);
            }

            public Bounds Bounds => new Bounds((low + high) * 0.5f, high - low);
        }

        class Drawing
        {
            // 앞은 자세한 모양, 뒤는 가벼운 모양
            public readonly Heap seen = new Heap(), seenFar = new Heap(), shade = new Heap(), shadeFar = new Heap();
            public readonly List<Matrix4x4> far = new List<Matrix4x4>();
        }

        readonly WorldFlora flora;
        readonly WorldFlora.Kind[] kinds;
        readonly Action<ScriptableRenderContext, Camera> old;
        readonly List<Patch> patches = new List<Patch>();
        readonly Drawing[] drawings;
        readonly Plane[] planes = new Plane[6];

        public FloraCull(WorldFlora flora)
        {
            this.flora = flora;
            kinds = flora.kinds;
            drawings = new Drawing[kinds.Length];
            for (int i = 0; i < drawings.Length; i++) drawings[i] = new Drawing();
            foreach (var patch in (IEnumerable)typeof(WorldFlora).GetField("patches", Hidden).GetValue(flora))
            {
                var type = patch.GetType();
                var rows = new List<Row>();
                foreach (var (kind, places) in (List<(int, List<Matrix4x4>)>)type.GetField("plants", Hidden).GetValue(patch))
                {
                    var shape = kinds[kind].mesh.bounds;
                    var balls = new Vector4[places.Count];
                    for (int i = 0; i < balls.Length; i++)
                    {
                        Vector4 ball = places[i].MultiplyPoint3x4(shape.center);
                        ball.w = shape.extents.magnitude * places[i].lossyScale.x + Sway;
                        balls[i] = ball;
                    }
                    rows.Add(new Row { kind = kind, places = places, balls = balls });
                }
                if (rows.Count > 0) patches.Add(new Patch { bounds = (Bounds)type.GetField("bounds", Hidden).GetValue(patch), rows = rows.ToArray() });
            }
            old = (Action<ScriptableRenderContext, Camera>)Delegate.CreateDelegate(typeof(Action<ScriptableRenderContext, Camera>), flora, typeof(WorldFlora).GetMethod("Draw", Hidden));
            RenderPipelineManager.beginCameraRendering -= old;
            RenderPipelineManager.beginCameraRendering += Draw;
        }

        public void Dispose() => RenderPipelineManager.beginCameraRendering -= Draw;

        void Draw(ScriptableRenderContext context, Camera camera)
        {
            if (flora == null || !flora.isActiveAndEnabled || camera.cameraType == CameraType.Preview) return;
            GeometryUtility.CalculateFrustumPlanes(camera, planes);
            var eye = camera.transform.position;
            var sun = RenderSettings.sun != null ? RenderSettings.sun.transform.forward : Vector3.down;
            foreach (var patch in patches)
            {
                float distance = Mathf.Sqrt(patch.bounds.SqrDistance(eye));
                if (distance > camera.farClipPlane || distance > ShadowReach && !GeometryUtility.TestPlanesAABB(planes, patch.bounds)) continue;
                foreach (var row in patch.rows)
                {
                    var kind = kinds[row.kind];
                    bool near = distance < kind.range;
                    if (!near && distance >= kind.reach) continue;
                    if (near || distance < ShadowEnd) Sort(row, near, sun);
                    else drawings[row.kind].far.AddRange(row.places);
                }
            }
            for (int i = 0; i < kinds.Length; i++)
            {
                var kind = kinds[i];
                var drawing = drawings[i];
                Render(camera, kind.mesh, kind.materials, drawing.seen, ShadowCastingMode.On);
                Render(camera, kind.farMesh, kind.materials, drawing.seenFar, ShadowCastingMode.On);
                Render(camera, kind.mesh, kind.materials, drawing.shade, ShadowCastingMode.ShadowsOnly);
                Render(camera, kind.farMesh, kind.materials, drawing.shadeFar, ShadowCastingMode.ShadowsOnly);
                Render(camera, kind.farMesh, kind.materials, drawing.far, ShadowCastingMode.Off, new Bounds(eye, Vector3.one * 4000f));
            }
        }

        void Sort(Row row, bool near, Vector3 sun)
        {
            var drawing = drawings[row.kind];
            for (int i = 0; i < row.balls.Length; i++)
            {
                var ball = row.balls[i];
                bool seen = Within(ball, Vector3.zero);
                if (!seen && !Within(ball, sun * Mathf.Min(LongestShadow, ball.w * 3f / Mathf.Max(0.05f, -sun.y)))) continue;
                (seen ? near ? drawing.seen : drawing.seenFar : near ? drawing.shade : drawing.shadeFar).Add(row.places[i], ball);
            }
        }

        /// 공이 way만큼 쓸고 지나간 자리가 화면에 걸치는지
        bool Within(Vector4 ball, Vector3 way)
        {
            for (int i = 0; i < 6; i++)
            {
                var normal = planes[i].normal;
                if (planes[i].GetDistanceToPoint(ball) + Mathf.Max(0f, Vector3.Dot(normal, way)) < -ball.w) return false;
            }
            return true;
        }

        static void Render(Camera camera, Mesh mesh, Material[] materials, Heap heap, ShadowCastingMode shadows)
        {
            if (heap.places.Count > 0) Render(camera, mesh, materials, heap.places, shadows, heap.Bounds);
        }

        static void Render(Camera camera, Mesh mesh, Material[] materials, List<Matrix4x4> places, ShadowCastingMode shadows, Bounds bounds)
        {
            for (int start = 0; mesh != null && start < places.Count; start += Batch)
                for (int part = 0; part < materials.Length; part++)
                {
                    var how = new RenderParams(materials[part]) { camera = camera, shadowCastingMode = shadows, receiveShadows = true, worldBounds = bounds };
                    Graphics.RenderMeshInstanced(how, mesh, part, places, Mathf.Min(Batch, places.Count - start), start);
                }
            places.Clear();
        }
    }
}
