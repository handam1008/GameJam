using UnityEngine;
using UnityEngine.Rendering;

namespace TinyWorld
{
    [ExecuteAlways]
    public class Atmosphere : MonoBehaviour
    {
        static readonly int FogColor = Shader.PropertyToID("_TWFogColor"), FogParams = Shader.PropertyToID("_TWFogParams"),
            Cloud = Shader.PropertyToID("_TWCloud"), Sky = Shader.PropertyToID("_TWAmbientSky"),
            Equator = Shader.PropertyToID("_TWAmbientEquator"), Ground = Shader.PropertyToID("_TWAmbientGround");

        public Light sun;
        [Tooltip("비바리움을 볼 때만 켜지는 틸트시프트")] public Volume tiltShift;

        void OnEnable() => SetIndoor(false);

        public void SetIndoor(bool indoor)
        {
            if (sun == null) return;
            if (tiltShift != null) tiltShift.weight = indoor ? 1f : 0f;
            if (indoor)
            {
                sun.color = new Color(1f, 0.83f, 0.62f);
                sun.intensity = 1.15f;
                sun.transform.rotation = Quaternion.Euler(46f, 28f, 0f);
                Apply(new Color(0.42f, 0.27f, 0.3f), new Vector4(55f, 260f, 0.75f), 0f,
                    new Color(0.34f, 0.3f, 0.42f), new Color(0.3f, 0.22f, 0.24f), new Color(0.2f, 0.12f, 0.1f));
            }
            else
            {
                sun.color = Palette.Sun;
                sun.intensity = 1.2f;
                sun.transform.rotation = Quaternion.Euler(43f, -38f, 0f);
                Apply(Color.Lerp(Palette.Horizon, Palette.SkyMid, 0.35f), new Vector4(70f, 420f, 0.82f), 0.45f,
                    new Color(0.2f, 0.27f, 0.36f), new Color(0.19f, 0.18f, 0.24f), new Color(0.2f, 0.14f, 0.12f));
            }
        }

        static void Apply(Color fog, Vector4 fogParams, float cloud, Color sky, Color equator, Color ground)
        {
            Shader.SetGlobalColor(FogColor, fog);
            Shader.SetGlobalVector(FogParams, fogParams);
            Shader.SetGlobalFloat(Cloud, cloud);
            Shader.SetGlobalColor(Sky, sky);
            Shader.SetGlobalColor(Equator, equator);
            Shader.SetGlobalColor(Ground, ground);
        }
    }
}
