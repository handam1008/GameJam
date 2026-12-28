using System.Collections.Generic;
using UnityEngine;

namespace TinyWorld
{
    /// 모델 프리팹을 찍어 UI용 초상화를 만든다. 모델을 바꾸면 초상화도 저절로 바뀐다.
    public static class Portraits
    {
        static readonly Dictionary<GameObject, RenderTexture> cache = new Dictionary<GameObject, RenderTexture>();
        static readonly Vector3 Studio = new Vector3(0f, -400f, 0f);

        public static Texture Of(GameObject model)
        {
            if (cache.TryGetValue(model, out var texture) && texture != null && texture.IsCreated()) return texture;

            var instance = Object.Instantiate(model, Studio, Quaternion.identity);
            var bounds = new Bounds(Studio + Vector3.up, Vector3.zero);
            bool first = true;
            foreach (var r in instance.GetComponentsInChildren<MeshRenderer>())
            {
                if (first) bounds = r.bounds; else bounds.Encapsulate(r.bounds);
                first = false;
            }

            var go = new GameObject("PortraitCamera");
            var camera = go.AddComponent<Camera>();
            camera.enabled = false;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.clear;
            camera.allowHDR = false;
            camera.fieldOfView = 22f;
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 80f;
            float distance = bounds.extents.magnitude / Mathf.Sin(11f * Mathf.Deg2Rad) * 0.86f;
            go.transform.position = bounds.center + Quaternion.Euler(-14f, 28f, 0f) * Vector3.forward * distance;
            go.transform.LookAt(bounds.center);

            texture = new RenderTexture(256, 256, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4, name = "Portrait " + model.name };
            camera.targetTexture = texture;
            camera.Render();
            camera.targetTexture = null;
            Object.DestroyImmediate(go);
            Object.DestroyImmediate(instance);
            cache[model] = texture;
            return texture;
        }
    }
}
