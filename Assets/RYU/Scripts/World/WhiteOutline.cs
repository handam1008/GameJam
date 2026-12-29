using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

namespace TinyWorld
{
    public class WhiteOutline : ScriptableRenderPass
    {
        class PassData
        {
            public List<Renderer> parts;
            public Material material;
        }

        static readonly int MaskId = Shader.PropertyToID("_OutlineMask");
        static readonly ShaderTagId LightMode = new ShaderTagId("LightMode"), DepthOnly = new ShaderTagId("DepthOnly");

        readonly List<Renderer> parts = new List<Renderer>();
        readonly List<Renderer> found = new List<Renderer>();
        readonly Material material;

        public bool Empty => parts.Count == 0;

        public WhiteOutline()
        {
            material = CoreUtils.CreateEngineMaterial(Resources.Load<Shader>("Outline"));
            renderPassEvent = RenderPassEvent.BeforeRenderingPostProcessing;
            ConfigureInput(ScriptableRenderPassInput.Depth);
        }

        public void Clear() => parts.Clear();

        public void Add(Transform thing)
        {
            thing.GetComponentsInChildren(found);
            foreach (var part in found)
                if (part.enabled && !part.forceRenderingOff && (part is MeshRenderer || part is SkinnedMeshRenderer)) parts.Add(part);
        }

        public void Dispose() => CoreUtils.Destroy(material);

        static int DepthPass(Shader shader)
        {
            for (int i = 0; i < shader.passCount; i++)
                if (shader.FindPassTagValue(i, LightMode) == DepthOnly) return i;
            return -1;
        }

        public override void RecordRenderGraph(RenderGraph graph, ContextContainer frame)
        {
            var resources = frame.Get<UniversalResourceData>();
            var look = graph.GetTextureDesc(resources.activeColorTexture);
            look.name = "OutlineMask";
            look.format = GraphicsFormat.D32_SFloat;
            look.msaaSamples = MSAASamples.None;
            look.clearBuffer = true;
            var mask = graph.CreateTexture(look);

            using (var builder = graph.AddRasterRenderPass<PassData>("Outline Mask", out var data))
            {
                data.parts = parts;
                builder.SetRenderAttachmentDepth(mask);
                builder.SetGlobalTextureAfterPass(mask, MaskId);
                builder.SetRenderFunc(static (PassData d, RasterGraphContext context) =>
                {
                    foreach (var part in d.parts)
                    {
                        if (part == null) continue;
                        var materials = part.sharedMaterials;
                        for (int i = 0; i < materials.Length; i++)
                        {
                            int pass = materials[i] == null ? -1 : DepthPass(materials[i].shader);
                            if (pass >= 0) context.cmd.DrawRenderer(part, materials[i], i, pass);
                        }
                    }
                });
            }

            using (var builder = graph.AddRasterRenderPass<PassData>("Outline", out var data))
            {
                data.material = material;
                builder.UseTexture(mask);
                builder.UseTexture(resources.cameraDepthTexture);
                builder.SetRenderAttachment(resources.activeColorTexture, 0);
                builder.SetRenderFunc(static (PassData d, RasterGraphContext context) =>
                    context.cmd.DrawProcedural(Matrix4x4.identity, d.material, 0, MeshTopology.Triangles, 3));
            }
        }
    }
}
