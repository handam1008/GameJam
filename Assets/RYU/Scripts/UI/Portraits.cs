using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace TinyWorld
{
    public static class Portraits
    {
        static readonly Dictionary<GameObject, RenderTexture> cache = new Dictionary<GameObject, RenderTexture>();
        static readonly Dictionary<string, RenderTexture> groups = new Dictionary<string, RenderTexture>();
        const float Lamp = 0.75f;
        const float LensAngle = 11f;
        static readonly Vector3 Studio = new Vector3(4000f, -400f, 0f);
        static readonly Quaternion Angle = Quaternion.Euler(-14f, 28f, 0f);
        static readonly Vector2[] Three = { new Vector2(-0.56f, -0.33f), new Vector2(0.52f, -0.29f), new Vector2(-0.02f, 0.36f) };
        static readonly Vector2[] Five = { new Vector2(0.02f, -0.42f), new Vector2(-0.6f, -0.24f), new Vector2(0.62f, -0.2f), new Vector2(-0.34f, 0.36f), new Vector2(0.32f, 0.36f) };

        public static void Shine(Light lamp, float distance)
        {
            lamp.transform.localPosition = new Vector3(-0.35f, 0.45f, 0f) * distance;
            lamp.range = distance * 3f;
            lamp.intensity = Lamp * distance * distance;
        }

        public static Texture Of(GameObject model)
        {
            if (cache.TryGetValue(model, out var texture) && texture != null && texture.IsCreated()) return texture;

            var instance = Object.Instantiate(model, Studio, Quaternion.identity);
            var bounds = Measure(instance);
            texture = Shoot(bounds.center, bounds.extents.magnitude / Mathf.Sin(LensAngle * Mathf.Deg2Rad) * 0.86f, "Portrait " + model.name);
            Object.DestroyImmediate(instance);
            cache[model] = texture;
            return texture;
        }

        public static Texture Group(GameObject[] models)
        {
            string key = string.Join("/", models.Select(m => m.name));
            if (groups.TryGetValue(key, out var texture) && texture != null && texture.IsCreated()) return texture;

            var places = models.Length > Three.Length ? Five : Three;
            float half = places == Five ? 2.45f : 2.05f;
            Vector3 toCamera = Angle * Vector3.forward;
            var facing = Quaternion.LookRotation(-toCamera);
            var instances = new List<GameObject>();
            for (int i = 0; i < models.Length; i++)
            {
                var instance = Object.Instantiate(models[i], Studio, Quaternion.identity);
                var bounds = Measure(instance);
                float fit = 1f / bounds.extents.magnitude;
                instance.transform.localScale *= fit;
                Vector2 at = places[i] * half;
                instance.transform.position = Studio + facing * new Vector3(at.x, at.y, at.y) - (bounds.center - Studio) * fit;
                instances.Add(instance);
            }
            texture = Shoot(Studio, half / Mathf.Tan(LensAngle * Mathf.Deg2Rad), "Portrait Group");
            foreach (var instance in instances) Object.DestroyImmediate(instance);
            groups[key] = texture;
            return texture;
        }

        static Bounds Measure(GameObject instance)
        {
            var bounds = new Bounds(Studio + Vector3.up, Vector3.zero);
            bool first = true;
            foreach (var r in instance.GetComponentsInChildren<MeshRenderer>())
            {
                if (first) bounds = r.bounds; else bounds.Encapsulate(r.bounds);
                first = false;
            }
            return bounds;
        }

        static RenderTexture Shoot(Vector3 center, float distance, string name)
        {
            var go = new GameObject("PortraitCamera");
            var camera = go.AddComponent<Camera>();
            camera.enabled = false;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.clear;
            camera.allowHDR = false;
            camera.fieldOfView = LensAngle * 2f;
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 80f;
            go.transform.position = center + Angle * Vector3.forward * distance;
            go.transform.LookAt(center);
            var lamp = new GameObject("Lamp").AddComponent<Light>();
            lamp.transform.SetParent(go.transform, false);
            Shine(lamp, distance);

            var texture = new RenderTexture(384, 384, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4, name = name };
            camera.targetTexture = texture;
            camera.Render();
            camera.targetTexture = null;
            Object.DestroyImmediate(go);
            return texture;
        }
    }
}
