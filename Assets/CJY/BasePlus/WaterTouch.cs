using System.Collections.Generic;
using TinyWorld;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace BasePlus
{
    /// 플레이어가 물에 닿을 때의 물결, 튀는 물방울, 물결을 그리는 물. 씬은 건드리지 않고 스스로 붙는다.
    [DefaultExecutionOrder(250)]
    public class WaterTouch : MonoBehaviour
    {
        const float Level = WorldLayout.WaterLevel;
        const float DripSeconds = 1.4f, Gravity = 14f;

        static readonly Color ClearDrop = new Color(0.84f, 0.95f, 0.88f), SwampDrop = new Color(0.72f, 0.84f, 0.64f);

        static readonly int Body = Shader.PropertyToID("_WaterTouchBody");
        readonly List<Material> seas = new List<Material>();
        readonly ParticleSystem.Particle[] falling = new ParticleSystem.Particle[MaxDrops];
        const int MaxDrops = 500;

        ParticleSystem drops, sprays, glowRings;
        WaterRipple ripple;
        BodyMask mask;
        Material dropMaterial, sprayMaterial;
        PlayerController player;
        Creature mount;
        WaterBefore sense;
        Vector3 last;
        float rise, dripLeft, dripNext;
        bool wet, swamp;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Hook()
        {
            SceneManager.sceneLoaded -= Attach;
            SceneManager.sceneLoaded += Attach;
        }

        static void Attach(Scene scene, LoadSceneMode mode)
        {
            if (FindAnyObjectByType<PlayerController>() == null || FindAnyObjectByType<WaterTouch>() != null) return;
            new GameObject("WaterTouch").AddComponent<WaterTouch>();
        }

        void Awake()
        {
            var piece = Resources.Load<Shader>("WaterPiece");
            dropMaterial = Piece(piece, 0);
            sprayMaterial = Piece(piece, 1);
            Swap("TinyWorld/BigSea", "WaterBigSea");
            Swap("TinyWorld/BigSwamp", "WaterSwamp");
            // 물(투명 -50)보다 먼저 적는다.
            mask = new BodyMask(BodyMask.Water, 2949);

            drops = Make("Drops", dropMaterial, MaxDrops, new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(0.6f, 0.9f), new Keyframe(1f, 0.3f)), ParticleSystemRenderMode.Stretch, 1f);
            // 빠르게 날아가는 물방울은 길게 늘어나 보인다.
            var stretch = drops.GetComponent<ParticleSystemRenderer>();
            stretch.velocityScale = 0.035f;
            stretch.lengthScale = 1f;
            ripple = new WaterRipple();
            sprays = Make("Sprays", sprayMaterial, 80, new AnimationCurve(new Keyframe(0f, 0.6f, 0f, 2f), new Keyframe(1f, 1f, 0.1f, 0f)), ParticleSystemRenderMode.Billboard, 0.75f);
        }

        static Material Piece(Shader shader, int kind)
        {
            var material = new Material(shader);
            material.SetFloat("_Kind", kind);
            return material;
        }

        void OnDestroy()
        {
            Destroy(dropMaterial);
            ripple.Dispose();
            mask.Dispose();
            Shader.SetGlobalVector(Body, Vector4.zero);
            foreach (var sea in seas) Destroy(sea);
            Destroy(sprayMaterial);
        }

        void LateUpdate()
        {
            if (player == null)
            {
                var game = GameManager.Instance;
                if (game == null || game.player == null) return;
                player = game.player;
                last = player.transform.position;
                var fx = FindAnyObjectByType<Fx>();
                var glow = fx != null ? fx.transform.Find("Rings") : null;
                if (glow != null) glowRings = glow.GetComponent<ParticleSystem>();
            }
            mount = player.Mount;

            float dt = Time.deltaTime;
            var at = player.transform.position;
            if (dt > 0f) Track(at, dt);
            bool within = wet || player.Submerged;
            Shader.SetGlobalVector(Body, within ? new Vector4(at.x, at.y + 0.6f, at.z, 1f) : Vector4.zero);
            if (!within) return;
            mask.Clear();
            mask.Add(player);
            if (mount != null) mask.Add(mount);
        }

        void Track(Vector3 at, float dt)
        {
            var moved = at - last;
            last = at;
            // 순간이동은 물에 뛰어든 것이 아니다.
            bool jumped = moved.sqrMagnitude > 9f;
            float before = rise;
            rise = jumped ? 0f : moved.y / dt;

            if (player.Submerged)
            {
                ripple.Tick(at, dt);
                return;
            }
            bool now = at.y < Level - (wet ? -0.05f : 0.05f) && OverWater(at.x, at.z) && !AirDome.Holds(at);
            float scale = mount != null ? 1.5f : 1f;
            if (now) swamp = InSwamp(at);
            if (now != wet)
            {
                wet = now;
                if (jumped) dripLeft = 0f;
                else if (now) Enter(at, Mathf.Max(-before, -rise), scale);
                else Leave(at, scale);
            }
            if (wet) Wade(at, moved, dt, scale);
            else Drip(at, dt);
            Fall();
            ripple.Tick(at, dt);
            HideGlow(at);
        }

        /// 헤엄칠 때 기존 게임이 띄우는 빛나는 고리는 진짜 물결과 겹치므로 지운다.
        void HideGlow(Vector3 at)
        {
            if (glowRings == null) return;
            int count = glowRings.GetParticles(falling);
            bool changed = false;
            for (int i = 0; i < count; i++)
            {
                var p = falling[i].position;
                Color color = falling[i].startColor;
                if (Mathf.Abs(p.y - Level - 0.12f) > 0.02f || (p - at).sqrMagnitude > 16f || Mathf.Abs(color.b - Palette.Cream.b) > 0.02f || color.r < 0.98f) continue;
                falling[i].remainingLifetime = 0f;
                changed = true;
            }
            if (changed) glowRings.SetParticles(falling, count);
        }

        /// 늪 지역이어도 바다로 이어진 물이면 맑은 색을 쓴다. 물 지도가 준비되기 전에는 지역 이름만 본다.
        bool InSwamp(Vector3 at)
        {
            string region = WorldLayout.RegionAt(at.x, at.z).key;
            if (sense == null) sense = FindAnyObjectByType<WaterBefore>();
            return (sense != null ? WaterMap.HazardRegion(at, region) ?? region : region) == "swamp";
        }

        static bool OverWater(float x, float z) => WorldLayout.Height(x, z) < Level && WorldLayout.SurfaceAt(x, z) != Surface.Lava;

        void Enter(Vector3 at, float speed, float scale)
        {
            float power = Mathf.InverseLerp(1.5f, 13f, speed);
            ripple.Start(Mathf.Lerp(0.5f, 1.6f, power));
            ripple.Push(at, Mathf.Lerp(0.45f, 0.85f, power) * scale, Mathf.Lerp(-0.1f, -0.28f, power));
            Crown(at, Mathf.RoundToInt(Mathf.Lerp(6f, 22f, power) * scale), Mathf.Lerp(1.8f, 5f, power), Mathf.Lerp(0.3f, 0.5f, power) * scale);
            Burst(at, Mathf.RoundToInt(Mathf.Lerp(3f, 8f, power)), Mathf.Lerp(1.6f, 4.2f, power), Mathf.Lerp(0.45f, 1.15f, power) * scale, 0.3f * scale);
            // 높은 곳에서 뛰어들면 가운데 물기둥이 한 번 솟는다.
            if (power > 0.35f)
            {
                for (int i = 0; i < 8; i++)
                {
                    var side = Random.insideUnitCircle * 0.8f;
                    Drop(at, new Vector3(side.x, Random.Range(3.5f, 8f) * power, side.y), Random.Range(0.07f, 0.16f));
                }
                for (int i = 0; i < 2; i++) Spray(at, Vector3.up * (Random.Range(2.2f, 4.6f) * power), Random.Range(0.7f, 1.2f) * scale, 0.7f);
            }
            Sfx.Play(Sound.Water, Mathf.Lerp(0.2f, 0.7f, power));
        }

        void Leave(Vector3 at, float scale)
        {
            dripLeft = DripSeconds;
            dripNext = 0f;
            ripple.Push(at, 0.5f * scale, 0.1f);
            if (rise < 3f) return;
            Crown(at, Mathf.RoundToInt(10 * scale), 2.8f, 0.35f * scale);
            Burst(at, 4, 2.4f, 0.65f * scale, 0.25f * scale);
            Sfx.Play(Sound.Water, 0.3f, 0.1f, 1.2f);
        }

        void Wade(Vector3 at, Vector3 moved, float dt, float scale)
        {
            moved.y = 0f;
            float distance = moved.magnitude;
            float speed = distance / dt;
            bool moving = speed > 0.6f, swims = player.Swimming;
            var ahead = moving ? moved / distance : Vector3.zero;
            var side = new Vector3(ahead.z, 0f, -ahead.x);
            if (!ripple.Body(at, ahead, speed, swims, scale, dt)) return;
            // 걸을 때는 앞 양옆으로, 헤엄칠 때는 발 뒤로 튄다.
            int count = Mathf.RoundToInt((swims ? 5 : 4) * scale);
            for (int i = 0; i < count; i++)
            {
                float hand = i % 2 == 0 ? 1f : -1f;
                var from = at + side * (hand * 0.25f * scale) + ahead * (swims ? -1f : 0.2f);
                var way = side * (hand * Random.Range(0.6f, 1.7f)) + ahead * (swims ? Random.Range(-1.4f, -0.4f) : Random.Range(0.8f, 2.2f));
                Drop(from, way + Vector3.up * Random.Range(0.8f, swims ? 3f : 2.5f), Random.Range(0.045f, 0.1f));
                if (i < 2 && !swims) Spray(from, way * 0.6f + Vector3.up * 1.7f, Random.Range(0.28f, 0.5f) * scale, 0.5f);
            }
            if (!swims) Sfx.Play(Sound.Water, 0.16f, 0.2f, 1.25f);
        }

        /// 물에서 나온 뒤 잠깐 몸에서 물이 떨어진다.
        void Drip(Vector3 at, float dt)
        {
            if (dripLeft <= 0f) return;
            dripLeft -= dt;
            dripNext -= dt;
            if (dripNext > 0f) return;
            dripNext = Mathf.Lerp(0.3f, 0.07f, dripLeft / DripSeconds);
            var side = Random.insideUnitCircle * 0.35f;
            Emit(at + new Vector3(side.x, Random.Range(0.4f, 1f), side.y), Vector3.zero, Random.Range(0.035f, 0.065f));
        }

        void Crown(Vector3 at, int count, float speed, float radius)
        {
            for (int i = 0; i < count; i++)
            {
                float angle = (i + Random.value * 0.6f) / count * Mathf.PI * 2f;
                var way = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                Drop(at + way * radius, way * (speed * Random.Range(0.35f, 0.65f)) + Vector3.up * (speed * Random.Range(0.7f, 1.15f)), Random.Range(0.06f, 0.15f));
            }
        }

        /// 둘레를 따라 물덩어리가 비스듬히 솟는다.
        void Burst(Vector3 at, int count, float speed, float size, float radius)
        {
            for (int i = 0; i < count; i++)
            {
                float angle = (i + Random.value * 0.7f) / count * Mathf.PI * 2f;
                var way = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                Spray(at + way * radius, way * (speed * 0.45f) + Vector3.up * (speed * Random.Range(0.6f, 1f)), size * Random.Range(0.7f, 1.2f), Random.Range(0.4f, 0.65f));
            }
        }

        void Spray(Vector3 at, Vector3 velocity, float size, float life) => sprays.Emit(new ParticleSystem.EmitParams
        {
            position = new Vector3(at.x, Level + size * 0.2f, at.z), velocity = velocity, startSize = size, startLifetime = life, rotation = Random.value * 360f,
            startColor = Water(0.55f)
        }, 1);

        /// 물색에 흰빛을 섞은 색
        Color Water(float white) => Color.Lerp(swamp ? SwampDrop : ClearDrop, Color.white, white);

        void Drop(Vector3 at, Vector3 velocity, float size) => Emit(new Vector3(at.x, Level + 0.05f, at.z), velocity, size);

        void Emit(Vector3 at, Vector3 velocity, float size) => drops.Emit(new ParticleSystem.EmitParams
        {
            position = at, velocity = velocity, startSize = size, startLifetime = 1.6f,
            startColor = Water(Random.Range(0.35f, 0.7f))
        }, 1);

        /// 떨어진 물방울은 수면이나 땅에서 사라지고, 큰 방울은 수면에 작은 물결을 남긴다.
        void Fall()
        {
            int count = drops.GetParticles(falling);
            if (count == 0) return;
            bool changed = false;
            for (int i = 0; i < count; i++)
            {
                if (falling[i].velocity.y > 0f) continue;
                var p = falling[i].position;
                bool water = OverWater(p.x, p.z);
                if (p.y > (water ? Level : WorldLayout.Height(p.x, p.z))) continue;
                falling[i].remainingLifetime = 0f;
                changed = true;
                if (water && falling[i].startSize > 0.07f) ripple.Push(p, 0.16f, -0.3f * falling[i].startSize);
            }
            if (changed) drops.SetParticles(falling, count);
        }

        /// 맵의 물(BigSea)은 물결을 모르므로, 색과 그림은 그대로 두고 물결을 아는 같은 셰이더로 바꿔 끼운다.
        void Swap(string from, string to)
        {
            var shader = Resources.Load<Shader>(to);
            if (shader == null || !shader.isSupported) return;
            foreach (var view in FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include))
            {
                var old = view.sharedMaterial;
                if (old == null || old.shader.name != from) continue;
                var sea = new Material(old) { shader = shader, renderQueue = old.renderQueue };
                seas.Add(sea);
                view.sharedMaterial = sea;
            }
        }

        ParticleSystem Make(string name, Material material, int max, AnimationCurve size, ParticleSystemRenderMode mode, float weight)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = max;
            main.gravityModifier = weight * Gravity / -Physics.gravity.y;
            var emission = ps.emission;
            emission.enabled = false;
            var shape = ps.shape;
            shape.enabled = false;
            var over = ps.sizeOverLifetime;
            over.enabled = true;
            over.size = new ParticleSystem.MinMaxCurve(1f, size);
            // 남은 수명을 투명도로 넘겨 셰이더가 물보라를 흩어지게 한다.
            var fade = ps.colorOverLifetime;
            fade.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f) }, new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
            fade.color = gradient;
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            renderer.renderMode = mode;
            renderer.SetActiveVertexStreams(new List<ParticleSystemVertexStream> { ParticleSystemVertexStream.Position, ParticleSystemVertexStream.Color, ParticleSystemVertexStream.UV, ParticleSystemVertexStream.StableRandomX });
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.maxParticleSize = 5f;
            return ps;
        }
    }
}
