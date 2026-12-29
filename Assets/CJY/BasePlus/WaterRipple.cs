using System.Collections.Generic;
using UnityEngine;

namespace BasePlus
{
    /// 플레이어를 따라다니는 수면 높이 지도. 물 셰이더가 이 높이의 기울기로 굴절과 명암을 만든다.
    public class WaterRipple
    {
        const int Pixels = 384, MaxPushes = 24;
        const float Size = 24f, Texel = Size / Pixels, Step = 1f / 60f, RestSeconds = 6f, StepLength = 1.6f, RestBeat = 1.25f;
        static readonly int Map = Shader.PropertyToID("_WaterTouchMap"), Rect = Shader.PropertyToID("_WaterTouchRect"),
            Shift = Shader.PropertyToID("_Shift"), Pushes = Shader.PropertyToID("_Pushes"), PushCount = Shader.PropertyToID("_PushCount");

        readonly Material material = new Material(Resources.Load<Shader>("WaterRipple"));
        readonly List<Vector4> waiting = new List<Vector4>();
        readonly Vector4[] pushes = new Vector4[MaxPushes];
        RenderTexture now, next;
        Vector2 origin;
        float left, rest, stir, phase, beat, walked, foot = 1f;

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

        /// 물에 뛰어들었을 때 물결을 새로 일으킨다.
        public void Start(float strength)
        {
            stir = strength;
            phase = walked = 0f;
        }

        /// 물에 잠긴 몸이 둘레에 넓고 부드러운 물결을 만든다. 한 걸음이나 한 번 저을 때마다 true
        public bool Body(Vector3 at, Vector3 ahead, float speed, bool swims, float scale, float dt)
        {
            bool moving = ahead != Vector3.zero;
            var side = new Vector3(ahead.z, 0f, -ahead.x);
            // 가만히 있으면 숨 쉬듯 한 번씩 크게 번지고, 움직이면 물결이 이어져 뒤쪽 꼬리물결이 된다.
            stir = Mathf.MoveTowards(stir, moving ? Mathf.Clamp(speed * 0.13f, 0.35f, 0.9f) : 0f, dt * (moving ? 3f : 0.9f));
            phase += dt * Mathf.PI * 2f * 1.6f;
            if (stir > 0f) Push(at + side * (foot * 0.2f * scale) + ahead * (swims ? 0.5f : 0f), 0.42f * scale, Mathf.Sin(phase) * stir * (swims ? 1.6f : 2.6f) * dt);
            beat -= dt;
            if (moving) beat = 0.35f;
            else if (beat <= 0f)
            {
                beat = RestBeat * Random.Range(0.85f, 1.2f);
                var sway = Random.insideUnitCircle * 0.15f;
                Push(at + new Vector3(sway.x, 0f, sway.y), 0.46f * scale, -0.34f);
            }
            if (!moving) return false;
            walked += speed * dt;
            if (walked < StepLength * scale) return false;
            walked = 0f;
            foot = -foot;
            Push(at + side * (foot * (swims ? 0.55f : 0.25f) * scale) + ahead * (swims ? 0.4f : 0.1f), 0.36f * scale, swims ? -0.1f : -0.16f);
            return true;
        }

        public float Foot => foot;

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
