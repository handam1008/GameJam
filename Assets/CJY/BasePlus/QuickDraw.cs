using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using TinyWorld;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

namespace BasePlus
{
    /// 먼저 그려 둔 깊이로 가려진 곳을 걸러서, 겹쳐 있는 나뭇잎과 땅의 빛 계산을 한 번만 하게 한다.
    /// 잔디나 우물물처럼 깊이를 미리 그리지 않는 것은 이 방법에서는 사라지므로, 나머지를 다 그린 바로 뒤에 따로 그린다.
    public class QuickDraw
    {
        static readonly BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
        static readonly FieldInfo Priming = typeof(UniversalRenderer).GetField("m_DepthPrimingMode", Hidden);

        class Layer
        {
            public object source;
            public Mesh mesh;
            public GraphicsBuffer tiles;
            public MaterialPropertyBlock look;
            public List<Vector2> places;
        }

        /// 깊이를 미리 그리지 않는 불투명한 것 하나
        struct Late
        {
            public Renderer body;
            public Material material;
            public int part, pass;
        }

        class GrassPass : ScriptableRenderPass
        {
            class Data { public QuickDraw owner; }

            public QuickDraw owner;

            public override void RecordRenderGraph(RenderGraph graph, ContextContainer frame)
            {
                var screen = frame.Get<UniversalResourceData>();
                using (var builder = graph.AddRasterRenderPass<Data>("Grass", out var data))
                {
                    data.owner = owner;
                    builder.SetRenderAttachment(screen.activeColorTexture, 0);
                    builder.SetRenderAttachmentDepth(screen.activeDepthTexture, AccessFlags.ReadWrite);
                    builder.UseAllGlobalTextures(true);
                    builder.AllowPassCulling(false);
                    builder.SetRenderFunc((Data d, RasterGraphContext context) =>
                    {
                        foreach (var layer in d.owner.layers)
                            if (layer.places.Count > 0)
                                context.cmd.DrawMeshInstancedProcedural(layer.mesh, 0, d.owner.field.material, 0, layer.places.Count * Clumps, layer.look);
                        foreach (var late in d.owner.seen)
                            context.cmd.DrawRenderer(late.body, late.material, late.part, late.pass);
                    });
                }
            }
        }

        // GrassField의 한 칸에 놓이는 포기 수(8 x 8)
        const int Clumps = 64;

        readonly GameManager game;
        readonly Camera view;
        readonly GrassField field;
        readonly List<Layer> layers = new List<Layer>();
        readonly Plane[] planes;
        readonly MethodInfo gather;
        readonly Action<ScriptableRenderContext, Camera> old;
        readonly GrassPass pass;
        readonly List<Late> fixedLates = new List<Late>(), carried = new List<Late>(), seen = new List<Late>();
        float lookLeft;
        UniversalRenderer used;
        readonly object[] asked = new object[2];

        public QuickDraw(GameManager game)
        {
            this.game = game;
            view = game.view.GetComponent<Camera>();
            field = UnityEngine.Object.FindAnyObjectByType<GrassField>();
            if (Priming == null || field == null) return;
            var type = typeof(GrassField);
            if (!(type.GetField("layers", Hidden)?.GetValue(field) is IEnumerable sources)) return;
            foreach (var source in sources)
            {
                object Value(string name) => source.GetType().GetField(name, Hidden).GetValue(source);
                layers.Add(new Layer { source = source, mesh = (Mesh)Value("mesh"), tiles = (GraphicsBuffer)Value("tiles"), look = (MaterialPropertyBlock)Value("look"), places = (List<Vector2>)Value("places") });
            }
            planes = (Plane[])type.GetField("planes", Hidden).GetValue(field);
            gather = type.GetMethod("Gather", Hidden);
            old = (Action<ScriptableRenderContext, Camera>)Delegate.CreateDelegate(typeof(Action<ScriptableRenderContext, Camera>), field, type.GetMethod("Draw", Hidden));
            Collect(UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include), fixedLates, true);
            pass = new GrassPass { owner = this, renderPassEvent = RenderPassEvent.AfterRenderingOpaques };
            RenderPipelineManager.beginCameraRendering -= old;
            RenderPipelineManager.beginCameraRendering += Draw;
        }

        public void Dispose()
        {
            if (pass == null) return;
            RenderPipelineManager.beginCameraRendering -= Draw;
            // 그리는 방법은 플레이가 끝나도 남으므로 되돌려 놓는다.
            if (used != null) SetPriming(used, false);
        }

        void Draw(ScriptableRenderContext context, Camera camera)
        {
            if (field == null || view == null) return;
            // 비바리움 배경처럼 깊이를 미리 그리지 않는 것이 나오는 화면(비바리움, 엔딩)은 원래대로 그린다.
            bool quick = camera == view && !game.WatchingTank && field.isActiveAndEnabled && game.view.RevealComplete;
            // 씬 창처럼 따로 정해 둔 것이 없는 카메라는 기본 렌더러를 함께 쓴다.
            var renderer = (camera.TryGetComponent<UniversalAdditionalCameraData>(out var extra) ? extra.scriptableRenderer : UniversalRenderPipeline.asset.scriptableRenderer) as UniversalRenderer;
            if (renderer != null) SetPriming(renderer, quick);
            if (!quick || renderer == null)
            {
                if (field.isActiveAndEnabled) old(context, camera);
                return;
            }
            GeometryUtility.CalculateFrustumPlanes(camera, planes);
            var eye = camera.transform.position;
            asked[1] = new Vector2(eye.x, eye.z);
            foreach (var layer in layers)
            {
                asked[0] = layer.source;
                gather.Invoke(field, asked);
                if (layer.places.Count > 0) layer.tiles.SetData(layer.places);
            }
            // 등에 멘 비바리움은 꾸밀 때마다 새로 만들어진다.
            if (Time.unscaledTime > lookLeft)
            {
                lookLeft = Time.unscaledTime + 0.5f;
                Collect(game.player.GetComponentsInChildren<Renderer>(true), carried, false);
            }
            seen.Clear();
            Pick(fixedLates, camera);
            Pick(carried, camera);
            used = renderer;
            renderer.EnqueuePass(pass);
        }

        void Pick(List<Late> from, Camera camera)
        {
            foreach (var late in from)
                if (late.body != null && late.material != null && late.body.enabled && late.body.gameObject.activeInHierarchy && !late.body.forceRenderingOff
                    && (camera.cullingMask & 1 << late.body.gameObject.layer) != 0 && GeometryUtility.TestPlanesAABB(planes, late.body.bounds)) seen.Add(late);
        }

        void Collect(Renderer[] bodies, List<Late> into, bool skipPlayer)
        {
            into.Clear();
            foreach (var body in bodies)
            {
                if (skipPlayer && body.transform.IsChildOf(game.player.transform)) continue;
                body.GetSharedMaterials(materials);
                for (int i = 0; i < materials.Count; i++)
                {
                    if (materials[i] == null || materials[i].renderQueue > 2500) continue;
                    int forward = ForwardOnly(materials[i].shader);
                    if (forward >= 0) into.Add(new Late { body = body, material = materials[i], part = i, pass = forward });
                }
            }
        }

        static readonly List<Material> materials = new List<Material>();
        static readonly Dictionary<Shader, int> forwards = new Dictionary<Shader, int>();

        /// 깊이를 미리 그리는 셰이더면 -1, 아니면 색을 그리는 패스의 번호
        static int ForwardOnly(Shader shader)
        {
            if (forwards.TryGetValue(shader, out int found)) return found;
            found = -1;
            for (int i = 0; i < shader.passCount; i++)
            {
                string mode = shader.FindPassTagValue(i, new ShaderTagId("LightMode")).name;
                if (mode == "DepthNormals" || mode == "DepthNormalsOnly") return forwards[shader] = -1;
                if (mode == "UniversalForward") found = i;
            }
            return forwards[shader] = found;
        }

        static void SetPriming(UniversalRenderer renderer, bool on)
        {
            var wanted = on ? DepthPrimingMode.Forced : DepthPrimingMode.Disabled;
            if (renderer.depthPrimingMode != wanted) Priming.SetValue(renderer, wanted);
        }
    }
}
