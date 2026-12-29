using UnityEngine;

namespace TinyWorld
{
    /// <summary>한 지역에만 내리는 비. 카메라를 따라다니며 빗줄기와 바닥에 튀는 물방울, 빗소리를 낸다.</summary>
    public class RegionRain : MonoBehaviour
    {
        const float Near = 17f;

        [Tooltip("비가 오는 지역 열쇠말")] public string region = "swamp";
        public ParticleSystem drops, rings;
        [Tooltip("1초에 떨어지는 빗줄기")] public float rate = 1900f;
        [Tooltip("1초에 바닥에서 튀는 물방울")] public float splashes = 130f;
        [Tooltip("지역이 바뀔 때 비가 서서히 바뀌는 시간(초)")] public float fade = 4f;
        [Range(0f, 1f)] public float volume = 0.3f;

        AudioSource sound;
        float share, due;

        void Start()
        {
            sound = gameObject.AddComponent<AudioSource>();
            sound.clip = Noise();
            sound.loop = true;
            sound.volume = 0f;
            sound.spatialBlend = 0f;
        }

        void LateUpdate()
        {
            var eye = Camera.main;
            if (eye == null) return;
            var at = eye.transform.position;
            bool indoors = HouseDoor.Inside != null, away = at.x > 2000f;
            bool wet = !indoors && !away && WorldLayout.RegionAt(at.x, at.z).key == region;
            share = away ? 0f : Mathf.MoveTowards(share, wet || indoors && share > 0f ? 1f : 0f, Time.deltaTime / fade);

            // 집 안에서는 보이지 않고 소리만 작게 들린다
            bool seen = !indoors && at.y > WorldLayout.WaterLevel;
            transform.position = at + Vector3.ProjectOnPlane(eye.transform.forward, Vector3.up).normalized * 8f;
            var emission = drops.emission;
            emission.rateOverTimeMultiplier = seen ? rate * share : 0f;

            float loud = volume * share * (seen ? 1f : 0.35f) * Settings.Effects;
            sound.volume = Mathf.MoveTowards(sound.volume, loud, Time.deltaTime * 0.6f);
            if (sound.volume > 0f && !sound.isPlaying) sound.Play();
            else if (sound.volume <= 0f && sound.isPlaying) sound.Stop();

            if (!seen) return;
            for (due += splashes * share * Time.deltaTime; due >= 1f; due--) Splash();
        }

        void Splash()
        {
            var spot = Random.insideUnitCircle * Near;
            var top = transform.position + new Vector3(spot.x, 14f, spot.y);
            float y = Physics.Raycast(top, Vector3.down, out var hit, 40f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ? hit.point.y : WorldLayout.Height(top.x, top.z);
            if (y < WorldLayout.WaterLevel && !AirDome.Dry(top)) y = WorldLayout.WaterLevel;
            rings.Emit(new ParticleSystem.EmitParams { position = new Vector3(top.x, y + 0.05f, top.z) }, 1);
        }

        // 부드럽게 이어지는 빗소리: 낮게 깔리는 소리에 똑똑 떨어지는 소리를 섞는다
        static AudioClip Noise()
        {
            const int hertz = 22050, length = hertz * 4, blend = hertz / 2;
            var random = new System.Random(7);
            var wave = new float[length + blend];
            float low = 0f, soft = 0f, drip = 0f, tone = 0f, turn = 0f;
            for (int i = 0; i < wave.Length; i++)
            {
                float white = (float)random.NextDouble() * 2f - 1f;
                low += (white - low) * 0.32f;
                soft += (low - soft) * 0.05f;
                if (random.NextDouble() < 0.0016) { drip = 0.16f + 0.2f * (float)random.NextDouble(); tone = 0.2f + 0.35f * (float)random.NextDouble(); }
                drip *= 0.996f;
                turn += tone;
                wave[i] = (low - soft) * 0.55f + Mathf.Sin(turn) * drip * 0.3f;
            }
            for (int i = 0; i < blend; i++) { float k = (float)i / blend; wave[i] = wave[i] * k + wave[length + i] * (1f - k); }
            var clip = AudioClip.Create("Rain", length, 1, hertz, false);
            clip.SetData(new System.ArraySegment<float>(wave, 0, length).ToArray(), 0);
            return clip;
        }
    }
}
