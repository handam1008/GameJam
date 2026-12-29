using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace TinyWorld
{
    /// <summary>몇 분마다 먼바다에서 일어나 사막을 훑고 지나가는 모래폭풍. 셰이더 SandStorm에 어디까지 왔는지 알려 준다.</summary>
    public class SandStorm : MonoBehaviour
    {
        const string CharmKey = "모래 부적";
        const float Speed = 15f, Stay = 55f, Ahead = 330f, Rise = 6f, SeenFrom = 750f, Hurt = 0.35f;

        static readonly int MapId = Shader.PropertyToID("_TWStormMap"), RectId = Shader.PropertyToID("_TWStormRect"), BandId = Shader.PropertyToID("_TWStormBand"),
            WayId = Shader.PropertyToID("_TWStormWay"), CalmId = Shader.PropertyToID("_TWStormCalm");

        static readonly List<(Transform at, float radius)> shelters = new List<(Transform, float)>();
        static SandStorm storm;

        [Tooltip("r: 폭풍이 부는 곳, g: 바위 탁상 위, b: 협곡 바닥")] public Texture2D map;
        [Tooltip("그림의 왼쪽 아래 구석과 크기")] public Rect area;
        [Tooltip("바람이 가는 쪽")] public Vector2 way = new Vector2(-0.52f, -0.854f);
        [Tooltip("모래가 높이 쌓여 부는 신전 자리")] public Vector2 temple;
        [Tooltip("폭풍을 그리는 막")] public Renderer veil;
        public ParticleSystem grains, puffs;
        [Tooltip("1초에 날리는 모래알")] public float grainRate = 420f;
        [Tooltip("1초에 지나가는 모래 뭉치")] public float puffRate = 9f;
        [Tooltip("폭풍과 폭풍 사이(초)")] public float calm = 150f;
        [Range(0f, 1f)] public float volume = 0.42f;

        readonly Vector4[] spots = new Vector4[4];
        RegionMood.Look look;
        RegionMood mood;
        AudioSource sound;
        float wait, front, tail, age, end, dark, sight = 1f;
        bool blowing;

        static GameManager Game => GameManager.Instance;

        public static bool Blowing => storm != null && storm.blowing;

        /// <summary>다음 폭풍까지 남은 시간. 1이면 막 지나갔고 0이면 불고 있다</summary>
        public static float Left => storm == null ? 1f : storm.blowing ? 0f : Mathf.Clamp01(storm.wait / storm.calm);

        /// <summary>모래 신전의 부적을 지녔다. 폭풍 속에서도 멀리 보이고 다치지 않는다</summary>
        public static bool Charmed { get => Game.Places[CharmKey] > 0; set => Game.Places[CharmKey] = value ? 1 : 0; }

        public static bool Hurts(Vector3 at) => !Charmed && Share(at) > Hurt;

        /// <summary>폭풍을 지금 부른다</summary>
        public static void Call()
        {
            if (storm != null && !storm.blowing) storm.wait = 0f;
        }

        public static void Shelter(Transform at, float radius) => shelters.Add((at, radius));
        public static void Unshelter(Transform at) => shelters.RemoveAll(s => s.at == at);

        /// <summary>이 자리에 모래가 얼마나 날리는지. 바위 탁상 위, 협곡 바닥, 깨어난 사막달팽이 곁은 0이다</summary>
        public static float Share(Vector3 at) => storm == null || !storm.blowing ? 0f : storm.Sand(at);

        float Along(Vector3 at) => at.x * way.x + at.z * way.y;

        float Sand(Vector3 at)
        {
            float along = Along(at), sand = Mathf.SmoothStep(0f, 1f, (front - along) / 18f) * Mathf.SmoothStep(0f, 1f, (along - tail) / 30f);
            if (sand <= 0f) return 0f;
            var land = map.GetPixelBilinear((at.x - area.x) / area.width, (at.z - area.y) / area.height);
            float holy = Mathf.InverseLerp(120f, 55f, Vector2.Distance(new Vector2(at.x, at.z), temple));
            sand *= land.r * (1f - land.g) * (at.y < 16f ? 1f - land.b : 1f) * Mathf.Clamp01((23f + 14f * holy - at.y) / 4f);
            foreach (var (spot, radius) in shelters) sand *= Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(radius * 0.6f, radius, Vector3.Distance(spot.position, at)));
            return sand;
        }

        void Awake()
        {
            storm = this;
            way.Normalize();
            wait = calm * 0.4f;
            sound = gameObject.AddComponent<AudioSource>();
            sound.clip = Howl();
            sound.loop = true;
            sound.volume = 0f;
            sound.spatialBlend = 0f;
        }

        void Start()
        {
            mood = Game.atmosphere.moods.First(m => m.region == "desert");
            look = mood.look;
            veil.enabled = false;
            Shader.SetGlobalTexture(MapId, map);
            Shader.SetGlobalVector(RectId, new Vector4(area.x, area.y, 1f / area.width, 1f / area.height));
            Shader.SetGlobalVector(WayId, new Vector4(way.x, way.y, temple.x, temple.y));
        }

        void Update()
        {
            var at = Game.player.transform.position;
            bool here = WorldLayout.RegionAt(at.x, at.z).key == "desert";
            if (!blowing)
            {
                // 사막에 있는 동안에만 다음 폭풍이 다가온다
                if (!here && wait > 0f || Game.InTitle || HouseDoor.Inside != null) return;
                if ((wait -= Time.deltaTime) <= 0f) Begin(Along(at));
                return;
            }
            age += Time.deltaTime;
            front += Speed * Time.deltaTime;
            tail += Speed * Time.deltaTime;
            if (tail > end || !here && tail > Along(at) + 120f) Stop();
        }

        void Begin(float along)
        {
            blowing = true;
            age = 0f;
            front = along - Ahead;
            tail = front - Speed * Stay;
            end = along + 420f;
            GameUI.Instance.Toast("먼바다에서 모래폭풍이 다가옵니다. 바위 탁상 위나 협곡 그늘로 피하세요");
            Sfx.Play(Sound.Warning, 0.45f, 0f, 0.7f);
        }

        void Stop()
        {
            blowing = false;
            wait = calm;
        }

        void LateUpdate()
        {
            var eye = Camera.main;
            if (eye == null) return;
            var at = eye.transform.position;
            bool outside = HouseDoor.Inside == null && !Game.WatchingTank && !Game.InTitle && at.y > WorldLayout.WaterLevel;
            veil.enabled = blowing && outside && at.x > area.xMin - SeenFrom && at.x < area.xMax + SeenFrom && at.z > area.yMin - SeenFrom && at.z < area.yMax + SeenFrom;
            float share = outside ? Share(at) : 0f;
            Blow(at, share);
            Listen(at, share, outside);
            Dim(share, outside);
            if (!veil.enabled) return;
            sight = Mathf.MoveTowards(sight, Charmed ? 0.42f : 1f, Time.deltaTime);
            Shader.SetGlobalVector(BandId, new Vector4(front, tail, Mathf.SmoothStep(0f, 1f, age / Rise), sight));
            for (int i = 0; i < spots.Length; i++)
            {
                spots[i] = i < shelters.Count ? (Vector4)shelters[i].at.position : Vector4.zero;
                spots[i].w = i < shelters.Count ? shelters[i].radius : 0f;
            }
            Shader.SetGlobalVectorArray(CalmId, spots);
        }

        void Blow(Vector3 at, float share)
        {
            // 바람이 불어오는 쪽에서 날아와 눈앞을 지나간다
            var wind = new Vector3(way.x, 0f, way.y);
            grains.transform.position = at - wind * 9f;
            puffs.transform.position = at - wind * 16f;
            var fast = grains.emission;
            fast.rateOverTimeMultiplier = grainRate * share;
            var slow = puffs.emission;
            slow.rateOverTimeMultiplier = puffRate * share;
        }

        void Listen(Vector3 at, float share, bool outside)
        {
            // 벽이 가까워질수록 우르릉거리는 소리가 커진다
            float gap = Along(at) - front, near = blowing && gap > 0f ? Mathf.InverseLerp(200f, 0f, gap) * 0.55f : 0f;
            float loud = outside && blowing ? Mathf.Max(share, near) * volume * Settings.Effects : 0f;
            sound.volume = Mathf.MoveTowards(sound.volume, loud, Time.deltaTime * 0.4f);
            sound.pitch = Mathf.Lerp(0.72f, 1f, share);
            if (sound.volume > 0f && !sound.isPlaying) sound.Play();
            else if (sound.volume <= 0f && sound.isPlaying) sound.Stop();
        }

        // 모래가 해를 가려 어두워진다. 분위기가 넘어가는 중에는 건드리지 않는다
        void Dim(float share, bool outside)
        {
            if (!outside || mood.Share < 0.999f) { dark = 0f; return; }
            float before = dark;
            dark = Mathf.MoveTowards(dark, share, Time.deltaTime * 0.8f);
            if (dark <= 0f && before <= 0f) return;
            Color Sandy(Color c, float amount) => Color.Lerp(c, new Color(0.78f, 0.52f, 0.3f) * c.grayscale * 1.5f, dark * amount);
            Game.atmosphere.Relight(Sandy(look.sun, 0.7f), look.sunIntensity * Mathf.Lerp(1f, 0.5f, dark), Sandy(look.ambientSky, 0.8f), Sandy(look.ambientSide, 0.7f), Sandy(look.ambientGround, 0.5f));
        }

        void OnDisable()
        {
            shelters.Clear();
            if (storm == this) storm = null;
        }

        // 부드럽게 이어지는 바람 소리: 낮은 울림이 세졌다 약해진다
        static AudioClip Howl()
        {
            const int hertz = 22050, length = hertz * 6, blend = hertz;
            var random = new System.Random(11);
            var wave = new float[length + blend];
            float low = 0f, deep = 0f, a = 0f, b = 0f;
            for (int i = 0; i < wave.Length; i++)
            {
                float white = (float)random.NextDouble() * 2f - 1f, t = (float)i / hertz;
                low += (white - low) * 0.16f;
                deep += (white - deep) * 0.018f;
                // 휘파람처럼 우는 한 줄기
                float tone = 2f * Mathf.PI * (330f + 90f * Mathf.Sin(t * 1.05f) + 40f * Mathf.Sin(t * 2.6f)) / hertz;
                a += tone * b;
                b += tone * (white * 0.05f - a) - b * 0.012f;
                float gust = 0.68f + 0.32f * Mathf.Sin(t * 2.09f) * Mathf.Sin(t * 1.05f + 0.7f);
                wave[i] = (deep * 2.6f + low * 0.5f + Mathf.Clamp(b, -1f, 1f) * 0.28f) * gust;
            }
            for (int i = 0; i < blend; i++) { float k = (float)i / blend; wave[i] = wave[i] * k + wave[length + i] * (1f - k); }
            var clip = AudioClip.Create("Sand Storm", length, 1, hertz, false);
            clip.SetData(new System.ArraySegment<float>(wave, 0, length).ToArray(), 0);
            return clip;
        }
    }
}
