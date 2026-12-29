using UnityEngine;
using UnityEngine.Rendering;

namespace TinyWorld
{
    /// <summary>카메라가 수면 아래에 있을 때만 물속 빛과 푸른 안개로 바꿔 그린다.</summary>
    [ExecuteAlways]
    public class UnderwaterView : MonoBehaviour
    {
        static readonly int FogColor = Shader.PropertyToID("_TWFogColor"), FogParams = Shader.PropertyToID("_TWFogParams"), Sky = Shader.PropertyToID("_TWAmbientSky"),
            Side = Shader.PropertyToID("_TWAmbientEquator"), Ground = Shader.PropertyToID("_TWAmbientGround");

        public Color shallowFog = new Color(0.16f, 0.56f, 0.66f), deepFog = new Color(0.03f, 0.2f, 0.34f);
        public Color light = new Color(0.4f, 0.72f, 0.78f), dark = new Color(0.14f, 0.32f, 0.42f);
        [Tooltip("공기 방울 안의 밝기")] public Color airLight = new Color(0.72f, 0.82f, 0.84f);
        [Tooltip("안개가 시작하는 거리, 끝나는 거리")] public Vector2 range = new Vector2(2f, 135f);

        [Tooltip("물속에서는 그리지 않는 먼 산")] public Renderer[] far = new Renderer[0];

        Vector4 fogColor, fogParams, sky, side, ground;
        bool diving;

        void OnEnable()
        {
            RenderPipelineManager.beginCameraRendering += Begin;
            RenderPipelineManager.endCameraRendering += End;
        }

        void OnDisable()
        {
            RenderPipelineManager.beginCameraRendering -= Begin;
            RenderPipelineManager.endCameraRendering -= End;
        }

        void Begin(ScriptableRenderContext context, Camera camera)
        {
            float depth = WorldLayout.WaterLevel - camera.transform.position.y;
            diving = depth > 0f && camera.cameraType != CameraType.Preview && camera.transform.position.x < 2000f && !AirDome.Dry(camera.transform.position);
            if (!diving) return;
            Hide(true);
            fogColor = Shader.GetGlobalVector(FogColor); fogParams = Shader.GetGlobalVector(FogParams); sky = Shader.GetGlobalVector(Sky);
            side = Shader.GetGlobalVector(Side); ground = Shader.GetGlobalVector(Ground);
            float t = Mathf.Clamp01(depth / 24f), air = AirDome.Inside(camera.transform.position);
            // 공기 방울 안에서는 물빛이 옅고 멀리까지 보인다
            t = Mathf.Lerp(t, 0.15f, air);
            Set(context, Color.Lerp(shallowFog, deepFog, t).linear, new Vector4(Mathf.Lerp(range.x, 26f, air), Mathf.Lerp(range.y, 210f, air), 1f), Color.Lerp(Color.Lerp(light, dark, t * 0.8f), airLight, air * 0.7f).linear, Color.Lerp(Color.Lerp(light, dark, 0.35f + t * 0.5f), airLight, air * 0.5f).linear, Color.Lerp(light, dark, 0.6f + t * 0.4f).linear);
        }

        void End(ScriptableRenderContext context, Camera camera)
        {
            if (!diving) return;
            diving = false;
            Hide(false);
            Set(context, fogColor, fogParams, sky, side, ground);
        }

        void Hide(bool hide) { foreach (var item in far) if (item) item.forceRenderingOff = hide; }

        static void Set(ScriptableRenderContext context, Vector4 fog, Vector4 distance, Vector4 up, Vector4 around, Vector4 down)
        {
            var orders = new CommandBuffer { name = "Underwater" };
            orders.SetGlobalVector(FogColor, fog);
            orders.SetGlobalVector(FogParams, distance);
            orders.SetGlobalVector(Sky, up);
            orders.SetGlobalVector(Side, around);
            orders.SetGlobalVector(Ground, down);
            context.ExecuteCommandBuffer(orders);
            context.Submit();
            orders.Release();
        }
    }
}
