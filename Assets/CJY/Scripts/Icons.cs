using System.Collections.Generic;
using UnityEngine;

namespace TinyPalworld
{
    /// <summary>3D 모델을 그 자리에서 찍어 인벤토리 아이콘으로 씁니다. 에셋을 교체하면 아이콘도 따라 바뀝니다.</summary>
    public static class Icons
    {
        static Dictionary<string, Texture2D> cache = new Dictionary<string, Texture2D>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() => cache = new Dictionary<string, Texture2D>();

        public static Texture2D Prop(string id) => Get("p_" + id, t => Shapes.Prop(id, t));
        public static Texture2D Creature(string id) => Get("c_" + id, t => Shapes.Creature(id, t));

        static Texture2D Get(string key, System.Func<Transform, Transform> build)
        {
            if (cache.TryGetValue(key, out var tex) && tex) return tex;
            var stage = new GameObject("IconStage");
            stage.transform.position = new Vector3(0, -600, 0);
            var model = build(stage.transform);
            model.localRotation = Quaternion.Euler(0, 150, 0);
            var b = new Bounds(stage.transform.position, Vector3.zero); bool first = true;
            foreach (var r in model.GetComponentsInChildren<Renderer>()) { if (first) { b = r.bounds; first = false; } else b.Encapsulate(r.bounds); }

            var cam = new GameObject("IconCam").AddComponent<Camera>();
            cam.transform.SetParent(stage.transform);
            cam.transform.rotation = Quaternion.Euler(18, 0, 0);
            cam.transform.position = b.center - cam.transform.forward * 8;
            cam.orthographic = true;
            cam.orthographicSize = Mathf.Max(b.extents.y * 1.05f, Mathf.Max(b.extents.x, b.extents.z)) * 1.12f;
            cam.nearClipPlane = 0.1f; cam.farClipPlane = 20;
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Shapes.Hex("#F8F1DD");
            var rt = RenderTexture.GetTemporary(128, 128, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB, 4);
            cam.targetTexture = rt;
            cam.Render();
            var old = RenderTexture.active;
            RenderTexture.active = rt;
            tex = new Texture2D(128, 128, TextureFormat.RGB24, true);
            tex.ReadPixels(new Rect(0, 0, 128, 128), 0, 0);
            tex.Apply();
            RenderTexture.active = old;
            cam.targetTexture = null;
            RenderTexture.ReleaseTemporary(rt);
            Object.DestroyImmediate(stage);
            return cache[key] = tex;
        }
    }
}
