using System.Collections.Generic;
using UnityEngine;

namespace BasePlus
{
    /// 플레이어를 따라다니는 수면 높이 지도. 물 셰이더가 이 높이의 기울기로 굴절과 명암을 만든다.
    public class WaterRipple
    {
        const int Pixels = 384, MaxPushes = 24;
        const float Size = 24f, Texel = Size / Pixels, Step = 1f / 60f, RestSeconds = 6f;
        static readonly int Map = Shader.PropertyToID("_WaterTouchMap"), Rect = Shader.PropertyToID("_WaterTouchRect"),
            Shift = Shader.PropertyToID("_Shift"), Pushes = Shader.PropertyToID("_Pushes"), PushCount = Shader.PropertyToID("_PushCount");

        readonly Material material = new Material(Resources.Load<Shader>("WaterRipple"));
        readonly List<Vector4> waiting = new List<Vector4>();
        readonly Vector4[] pushes = new Vector4[MaxPushes];
        RenderTexture now, next;
        Vector2 origin;
        float left, rest;

        public WaterRipple()
        {
            now = Make();
            next = Make();
            Stop();
        }

        static RenderTexture Make() => new RenderTexture(Pixels, Pixels, 0, RenderTextureFormat.RGHalf, RenderTextureReadWrite.Linear)
            { name = "WaterRipple", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };

        /// 수면을 누르거나(음수) 들어 올린다(양수). 단위는 미터
        public void Push(Vector3 at, float radius, float height)
        {
            if (waiting.Count < MaxPushes) waiting.Add(new Vector4(at.x, at.z, radius, height));
            rest = RestSeconds;
        }

        public void Tick(Vector3 center, float dt)
        {
            if (rest <= 0f) return;
            rest -= dt;
            left = Mathf.Min(left + dt, Step * 4f);
            if (left < Step) return;

            // 창은 픽셀 단위로만 옮겨야 물결이 흐려지지 않는다.
            var wanted = new Vector2(Mathf.Floor((center.x - Size / 2f) / Texel), Mathf.Floor((center.z - Size / 2f) / Texel)) * Texel;
            material.SetVector(Shift, (wanted - origin) / Size);
            origin = wanted;
            for (int i = 0; i < waiting.Count; i++)
                pushes[i] = new Vector4((waiting[i].x - origin.x) / Size, (waiting[i].y - origin.y) / Size, waiting[i].z / Size, waiting[i].w);
            material.SetVectorArray(Pushes, pushes);
            material.SetInteger(PushCount, waiting.Count);
            waiting.Clear();
            var active = RenderTexture.active;
            while (left >= Step)
            {
                left -= Step;
                Graphics.Blit(now, next, material);
                (now, next) = (next, now);
                material.SetVector(Shift, Vector4.zero);
                material.SetInteger(PushCount, 0);
            }
            RenderTexture.active = active;
            if (rest <= 0f) { Stop(); return; }
            Shader.SetGlobalTexture(Map, now);
            Shader.SetGlobalVector(Rect, new Vector4(origin.x, origin.y, 1f / Size, 1f));
        }

        void Stop()
        {
            var active = RenderTexture.active;
            foreach (var map in new[] { now, next })
            {
                RenderTexture.active = map;
                GL.Clear(false, true, Color.clear);
            }
            RenderTexture.active = active;
            Shader.SetGlobalVector(Rect, Vector4.zero);
        }

        public void Dispose()
        {
            Shader.SetGlobalVector(Rect, Vector4.zero);
            foreach (var map in new[] { now, next })
            {
                map.Release();
                Object.Destroy(map);
            }
            Object.Destroy(material);
        }
    }
}
