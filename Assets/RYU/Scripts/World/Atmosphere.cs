using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace TinyWorld
{
    [ExecuteAlways]
    public class Atmosphere : MonoBehaviour
    {
        static readonly int FogColor = Shader.PropertyToID("_TWFogColor"), FogParams = Shader.PropertyToID("_TWFogParams"),
            Cloud = Shader.PropertyToID("_TWCloud"), Sky = Shader.PropertyToID("_TWAmbientSky"),
            Equator = Shader.PropertyToID("_TWAmbientEquator"), Ground = Shader.PropertyToID("_TWAmbientGround"),
            Shadow = Shader.PropertyToID("_TWShadowTint"), SunDirection = Shader.PropertyToID("_SunDirection");

        static readonly RegionMood.Look Room = new RegionMood.Look
        {
            sun = new Color(1f, 0.83f, 0.62f),
            sunIntensity = 1.15f,
            sunAngle = new Vector2(46f, 28f),
            fog = new Color(0.42f, 0.27f, 0.3f),
            fogRange = new Vector3(55f, 260f, 0.75f),
            ambientSky = new Color(0.34f, 0.3f, 0.42f),
            ambientSide = new Color(0.3f, 0.22f, 0.24f),
            ambientGround = new Color(0.2f, 0.12f, 0.1f)
        };

        public const float FarView = 2300f;
        const float RoomView = 250f;

        public Light sun;
        [Tooltip("비바리움을 볼 때만 켜지는 틸트시프트")] public Volume tiltShift;
        [Tooltip("첫 번째가 시작 지역")] public RegionMood[] moods;
        [Tooltip("지역이 바뀔 때 분위기가 넘어가는 시간(초)")] public float blendSeconds = 3f;

        RegionMood current;
        Material sky;
        bool indoor, settled;

        void OnEnable()
        {
            if (sun == null) return;
            if (Application.isPlaying) RenderSettings.skybox = sky = new Material(RenderSettings.skybox);
            current = moods[0];
            foreach (var mood in moods) mood.Share = 0f;
            current.Share = 1f;
            SetIndoor(false);
        }

        void OnDisable()
        {
            if (sky != null) Destroy(sky);
        }

        void Update()
        {
            if (sun != null && !indoor && !settled) Blend(Time.deltaTime / blendSeconds);
        }

        public void Enter(string region)
        {
            current = Array.Find(moods, m => m.region == region);
            settled = false;
        }

        public void SetIndoor(bool value)
        {
            indoor = value;
            if (Application.isPlaying) Camera.main.farClipPlane = indoor ? RoomView : FarView;
            tiltShift.weight = indoor ? 1f : 0f;
            if (!indoor) { Blend(0f); return; }
            foreach (var mood in moods) mood.volume.weight = 0f;
            Apply(Room, 0f);
        }

        public void Relight(Color light, float intensity, Color sky, Color side, Color ground)
        {
            sun.color = light;
            sun.intensity = intensity;
            Shader.SetGlobalColor(Sky, sky);
            Shader.SetGlobalColor(Equator, side);
            Shader.SetGlobalColor(Ground, ground);
        }

        void Blend(float step)
        {
            settled = true;
            float total = 0f;
            var look = current.look;
            foreach (var mood in moods)
            {
                float goal = mood == current ? 1f : 0f;
                mood.Share = Mathf.MoveTowards(mood.Share, goal, step);
                if (mood.Share != goal) settled = false;
                total += mood.Share;
                float weight = total > 0f ? mood.Share / total : 0f;
                mood.volume.weight = weight;
                if (weight == 0f) continue;
                look = RegionMood.Look.Lerp(look, mood.look, weight);
                if (sky != null) sky.Lerp(sky, mood.sky, weight);
            }
            Apply(look, 1f);
            if (sky != null) sky.SetVector(SunDirection, -sun.transform.forward);
        }

        void Apply(RegionMood.Look look, float shadowAmount)
        {
            sun.color = look.sun;
            sun.intensity = look.sunIntensity;
            sun.transform.rotation = Quaternion.Euler(look.sunAngle.x, look.sunAngle.y, 0f);
            Shader.SetGlobalColor(Shadow, look.shadow.Alpha(shadowAmount));
            Shader.SetGlobalColor(FogColor, look.fog);
            Shader.SetGlobalVector(FogParams, look.fogRange);
            Shader.SetGlobalFloat(Cloud, look.cloudShadow);
            Shader.SetGlobalColor(Sky, look.ambientSky);
            Shader.SetGlobalColor(Equator, look.ambientSide);
            Shader.SetGlobalColor(Ground, look.ambientGround);
        }
    }
}
