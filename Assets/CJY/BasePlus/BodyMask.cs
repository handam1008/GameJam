using System.Collections.Generic;
using UnityEngine;

namespace BasePlus
{
    /// 캐릭터가 보이는 자리를 스텐실에 적는다. 마법진과 물이 그 자리를 건너뛰어 몸 위에 겹쳐 그려지지 않는다.
    public class BodyMask
    {
        public const int Circle = 1, Water = 2;
        const int LastOpaque = 2500;

        readonly Material material, plain;
        readonly List<Renderer> parts = new List<Renderer>();
        readonly Dictionary<SkinnedMeshRenderer, Mesh> baked = new Dictionary<SkinnedMeshRenderer, Mesh>();

        public int Drawn { get; private set; }

        public BodyMask(int bit, int queue)
        {
            material = new Material(Resources.Load<Shader>("BodyMask")) { renderQueue = queue };
            material.SetInteger("_Bit", bit);
            // 뼈대로 움직이는 몸에는 외곽선이 없어 부풀리지 않는다.
            plain = new Material(material);
            plain.SetShaderPassEnabled("SRPDefaultUnlit", false);
        }

        public void Clear() => Drawn = 0;

        public void Add(Component body)
        {
            body.GetComponentsInChildren(parts);
            foreach (var part in parts)
            {
                var look = part.sharedMaterial;
                if (!part.enabled || part.forceRenderingOff || look == null || look.renderQueue > LastOpaque) continue;
                Mesh mesh = null;
                if (part is SkinnedMeshRenderer skin) mesh = Bake(skin);
                else if (part is MeshRenderer && part.TryGetComponent<MeshFilter>(out var filter)) mesh = filter.sharedMesh;
                if (mesh == null) continue;
                var settings = new RenderParams(part is SkinnedMeshRenderer ? plain : material) { layer = part.gameObject.layer };
                for (int i = 0; i < mesh.subMeshCount; i++) Graphics.RenderMesh(settings, mesh, i, part.localToWorldMatrix);
                Drawn++;
            }
        }

        Mesh Bake(SkinnedMeshRenderer skin)
        {
            if (skin.sharedMesh == null) return null;
            if (!baked.TryGetValue(skin, out var mesh)) baked[skin] = mesh = new Mesh { name = "Body Mask" };
            skin.BakeMesh(mesh, true);
            return mesh;
        }

        public void Dispose()
        {
            foreach (var mesh in baked.Values) Object.Destroy(mesh);
            baked.Clear();
            Object.Destroy(material);
            Object.Destroy(plain);
        }
    }
}
