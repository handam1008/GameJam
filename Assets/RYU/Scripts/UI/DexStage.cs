using UnityEngine;
using UnityEngine.UI;

namespace TinyWorld
{
    [RequireComponent(typeof(RawImage))]
    public class DexStage : MonoBehaviour
    {
        const float HopEnd = 0.7f, CrawlStart = 3f, CrawlEnd = 8.5f, Loop = 11f;
        const float View = 24f;
        static readonly Vector3 Studio = new Vector3(4000f, -400f, 60f);

        public RectTransform shadow;

        RawImage image;
        Camera lens;
        Light lamp;
        Transform actor;
        GameObject shown;
        float since, reach;

        void OnEnable()
        {
            if (lens == null) Build();
            lens.gameObject.SetActive(true);
            since = Time.time;
        }

        void OnDisable()
        {
            if (lens != null) lens.gameObject.SetActive(false);
        }

        void OnDestroy()
        {
            if (lens == null) return;
            var texture = lens.targetTexture;
            Destroy(lens.gameObject);
            texture.Release();
            Destroy(texture);
        }

        void Build()
        {
            image = GetComponent<RawImage>();
            lens = new GameObject("DexStage").AddComponent<Camera>();
            lens.clearFlags = CameraClearFlags.SolidColor;
            lens.backgroundColor = Color.clear;
            lens.allowHDR = false;
            lens.fieldOfView = View;
            lens.nearClipPlane = 0.1f;
            lens.farClipPlane = 80f;
            lamp = new GameObject("Lamp").AddComponent<Light>();
            lamp.transform.SetParent(lens.transform, false);
            image.texture = lens.targetTexture = new RenderTexture(1024, 1024, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4, name = "DexStage" };
        }

        public void Show(GameObject model, Color tint)
        {
            image.color = tint;
            if (model == shown) return;
            shown = model;
            since = Time.time;
            if (actor != null) Destroy(actor.gameObject);
            actor = new GameObject("Actor").transform;
            actor.SetParent(lens.transform, false);
            actor.SetPositionAndRotation(Studio, Quaternion.identity);
            var bounds = new Bounds(Studio, Vector3.zero);
            foreach (var part in Instantiate(model, actor).GetComponentsInChildren<MeshRenderer>()) bounds.Encapsulate(part.bounds);

            float size = bounds.extents.magnitude;
            reach = size * 0.24f;
            float distance = size / Mathf.Sin(View * 0.5f * Mathf.Deg2Rad) * 1.3f;
            var aim = Studio + Vector3.up * Mathf.Max(size * 0.5f, bounds.size.y * 0.5f);
            var from = aim + Quaternion.Euler(-14f, 28f, 0f) * Vector3.forward * distance;
            Portraits.Shine(lamp, distance);
            actor.SetParent(null, true);
            lens.transform.SetPositionAndRotation(from, Quaternion.LookRotation(aim - from));
            actor.SetParent(lens.transform, true);
        }

        void Update()
        {
            if (actor == null) return;
            float time = (Time.time - since) % Loop;
            float breathe = Mathf.Sin(Time.time * 2.6f) * 0.025f;
            var size = new Vector3(1f - breathe, 1f + breathe, 1f - breathe);
            var at = Vector3.zero;
            float turn = 0f;

            if (time < HopEnd)
            {
                float jump = Mathf.Sin(time / HopEnd * Mathf.PI);
                float squash = Mathf.Cos(time / HopEnd * Mathf.PI * 2f) * 0.12f;
                at.y = jump * reach * 0.9f;
                size += new Vector3(squash, -squash, squash) * 0.8f;
            }
            else if (time > CrawlStart && time < CrawlEnd)
            {
                float t = (time - CrawlStart) / (CrawlEnd - CrawlStart);
                float pace = Mathf.Sin(t * Mathf.PI);
                float stretch = Mathf.Sin(time * 9f) * pace;
                turn = Mathf.SmoothStep(0f, 360f, t);
                at = Quaternion.Euler(0f, turn, 0f) * Vector3.left * reach + Vector3.right * reach;
                size = Vector3.Scale(size, new Vector3(1f - stretch * 0.05f, 1f - stretch * 0.05f, 1f + stretch * 0.12f));
            }
            else
            {
                float start = time < CrawlStart ? HopEnd : CrawlEnd;
                float end = time < CrawlStart ? CrawlStart : Loop;
                turn = Mathf.Sin((time - start) / (end - start) * Mathf.PI * 2f) * 24f;
            }

            actor.SetPositionAndRotation(Studio + at, Quaternion.Euler(0f, turn, 0f));
            actor.localScale = size;
            var foot = lens.WorldToViewportPoint(Studio + new Vector3(at.x, 0f, at.z));
            shadow.position = image.rectTransform.TransformPoint(Rect.NormalizedToPoint(image.rectTransform.rect, foot));
        }
    }
}
