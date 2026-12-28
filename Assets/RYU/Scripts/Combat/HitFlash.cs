using System.Collections.Generic;
using UnityEngine;

namespace TinyWorld
{
    /// 맞은 순간 모델 전체를 하얗게 번쩍인다.
    public class HitFlash : MonoBehaviour
    {
        static readonly int FlashId = Shader.PropertyToID("_Flash");
        readonly List<Renderer> renderers = new List<Renderer>();
        MaterialPropertyBlock block;
        float amount;

        public void Bind(Transform model)
        {
            block = new MaterialPropertyBlock();
            foreach (var r in model.GetComponentsInChildren<MeshRenderer>())
                if (r.sharedMaterial != null && r.sharedMaterial.HasProperty(FlashId)) renderers.Add(r);
        }

        public void Play() => amount = 1f;

        void LateUpdate()
        {
            if (amount <= 0f) return;
            amount = Mathf.Max(0f, amount - Time.unscaledDeltaTime * 7f);
            foreach (var r in renderers)
            {
                if (r == null) continue;
                if (amount <= 0f) { r.SetPropertyBlock(null); continue; }
                block.SetFloat(FlashId, amount * 0.5f);
                r.SetPropertyBlock(block);
            }
        }
    }
}
