using UnityEngine;

namespace BasePlus
{
    /// 시작 연출에만 쓰는 폭발, 연기, 불똥, 파편, 흙먼지.
    public class OpeningFire : MonoBehaviour
    {
        /// 연속 그림에서 불이 꺼지고 연기만 남는 곳
        const float SmokeFrom = 0.36f;

        ParticleSystem blast, smoke, spark, chip, flash, dust;
        Light glow;
        float bright, fadeSeconds;

        public static OpeningFire Make()
        {
            var fire = new GameObject("Opening Fire").AddComponent<OpeningFire>();
            fire.Build();
            return fire;
        }

        void Build()
        {
            blast = Puffs("Blast", "Blast", 0f, 0.35f, 1f);
            smoke = Puffs("Smoke", "Blast", 0.24f, 0.3f, 1f);
            dust = Puffs("Dust", "Dust", SmokeFrom, 0.35f, 0.75f);
            Drag(blast, 1.9f);
            Drag(smoke, 1.2f);
            Drag(dust, 3.2f);

            spark = Make("Spark", "Spark", 600, 1.1f);
            var streak = spark.GetComponent<ParticleSystemRenderer>();
            streak.renderMode = ParticleSystemRenderMode.Stretch;
            streak.velocityScale = 0.035f;
            streak.lengthScale = 1f;
            Drag(spark, 0.7f);
            Fade(spark, 0.55f);

            flash = Make("Flash", "Flash", 20, 0f);
            Fade(flash, 0f);

            chip = Make("Chip", "Steel", 300, 1f);
            var solid = chip.GetComponent<ParticleSystemRenderer>();
            solid.renderMode = ParticleSystemRenderMode.Mesh;
            solid.alignment = ParticleSystemRenderSpace.World;
            solid.mesh = Scrap();
            var main = chip.main;
            main.startRotation3D = true;
            var spin = chip.rotationOverLifetime;
            spin.enabled = spin.separateAxes = true;
            spin.x = spin.z = new ParticleSystem.MinMaxCurve(-9f, 9f);
            spin.y = new ParticleSystem.MinMaxCurve(-5f, 5f);

            glow = new GameObject("Glow").AddComponent<Light>();
            glow.transform.SetParent(transform, false);
            glow.type = LightType.Point;
            glow.color = new Color(1f, 0.55f, 0.22f);
            glow.range = 26f;
            glow.enabled = false;
        }

        ParticleSystem Make(string name, string material, int most, float gravity)
        {
            var system = new GameObject(name).AddComponent<ParticleSystem>();
            system.transform.SetParent(transform, false);
            system.Stop();
            var main = system.main;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = most;
            main.gravityModifier = gravity;
            var emission = system.emission;
            emission.enabled = false;
            var shape = system.shape;
            shape.enabled = false;
            var view = system.GetComponent<ParticleSystemRenderer>();
            view.sharedMaterial = Resources.Load<Material>("Opening/" + material);
            view.sortMode = ParticleSystemSortMode.Distance;
            view.maxParticleSize = 4f;
            system.Play();
            return system;
        }

        /// 연속 그림을 from부터 끝까지 넘기며 부푸는 뭉치
        ParticleSystem Puffs(string name, string material, float from, float small, float rise)
        {
            var system = Make(name, material, 500, 0f);
            var frames = system.textureSheetAnimation;
            frames.enabled = true;
            (frames.numTilesX, frames.numTilesY) = (8, 8);
            frames.frameOverTime = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, from, 1f, 0.999f));
            var grow = system.sizeOverLifetime;
            grow.enabled = true;
            grow.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, small, 0f, 3.2f), new Keyframe(0.3f, 0.78f, 0.7f, 0.7f), new Keyframe(1f, 1.15f, 0.3f, 0f)));
            var lift = system.forceOverLifetime;
            lift.enabled = true;
            lift.space = ParticleSystemSimulationSpace.World;
            lift.y = rise;
            system.GetComponent<ParticleSystemRenderer>().SetActiveVertexStreams(new System.Collections.Generic.List<ParticleSystemVertexStream>
                { ParticleSystemVertexStream.Position, ParticleSystemVertexStream.Color, ParticleSystemVertexStream.UV, ParticleSystemVertexStream.UV2, ParticleSystemVertexStream.AnimBlend });
            return system;
        }

        static void Drag(ParticleSystem system, float drag)
        {
            var limit = system.limitVelocityOverLifetime;
            limit.enabled = true;
            limit.limit = 1000f;
            limit.drag = drag;
        }

        static void Fade(ParticleSystem system, float from)
        {
            var color = system.colorOverLifetime;
            color.enabled = true;
            var way = new Gradient();
            way.SetKeys(new[] { new GradientColorKey(Color.white, from), new GradientColorKey(new Color(1f, 0.35f, 0.12f), 1f) }, new[] { new GradientAlphaKey(1f, from), new GradientAlphaKey(0f, 1f) });
            color.color = way;
        }

        /// 찢긴 철판 조각
        static Mesh Scrap()
        {
            var mesh = new Mesh { name = "Scrap" };
            Vector3 a = new Vector3(-0.5f, 0f, -0.3f), b = new Vector3(0.1f, 0.14f, -0.5f), c = new Vector3(0.55f, 0.02f, 0.1f), d = new Vector3(-0.1f, -0.08f, 0.5f);
            mesh.vertices = new[] { a, b, c, a, c, d, c, b, a, d, c, a };
            mesh.triangles = new[] { 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11 };
            mesh.RecalculateNormals();
            return mesh;
        }

        static void Emit(ParticleSystem system, Vector3 at, Vector3 speed, float size, float life, Color32 color, float tilt = 30f) =>
            system.Emit(new ParticleSystem.EmitParams { position = at, velocity = speed, startSize = size, startLifetime = life, startColor = color, rotation = Random.Range(-tilt, tilt) }, 1);

        static readonly Color32 Plain = new Color32(255, 255, 255, 255);

        /// size 1이 날개 하나를 삼키는 크기. carry는 비행기가 날아가던 속도
        public void Explode(Vector3 at, float size, Vector3 carry)
        {
            int puffs = Mathf.RoundToInt(5f + size * 4f);
            for (int i = 0; i < puffs; i++)
            {
                var way = Random.onUnitSphere;
                Emit(blast, at + way * (Random.Range(0.1f, 0.75f) * size), way * (Random.Range(1.5f, 5.5f) * size) + carry * 0.55f, Random.Range(2.1f, 3.6f) * size, Random.Range(1.3f, 2.3f) * Mathf.Sqrt(size), Plain);
            }
            for (int i = 0; i < 34 * size; i++) Emit(spark, at, Random.onUnitSphere * (Random.Range(6f, 24f) * Mathf.Sqrt(size)) + carry, Random.Range(0.03f, 0.06f), Random.Range(0.5f, 1.5f), Plain);
            for (int i = 0; i < 12 * size; i++)
                chip.Emit(new ParticleSystem.EmitParams
                {
                    position = at + Random.insideUnitSphere * 0.5f, velocity = Random.onUnitSphere * (Random.Range(4f, 15f) * Mathf.Sqrt(size)) + carry,
                    startSize = Random.Range(0.08f, 0.34f), startLifetime = 3f, startColor = Plain, rotation3D = Random.insideUnitSphere * 180f,
                }, 1);
            Emit(flash, at, carry, 6.5f * size, 0.14f, Plain);
            glow.transform.position = at;
            glow.enabled = true;
            bright = 60f * size;
            fadeSeconds = 0.35f * Mathf.Sqrt(size);
        }

        /// 불붙은 자리에서 뒤로 끌리는 불길과 검은 연기
        public void Burn(Vector3 at, float size, Vector3 carry, bool flame)
        {
            if (flame) Emit(blast, at, carry * 0.75f + Random.insideUnitSphere * 0.7f, 1.35f * size, Random.Range(0.8f, 1.2f), Plain, 60f);
            Emit(smoke, at, carry * 0.35f + Random.insideUnitSphere * 0.8f, Random.Range(1.5f, 2.3f) * size, Random.Range(1.7f, 2.5f), new Color32(255, 255, 255, 215), 60f);
        }

        /// 몸이 땅에 부딪혀 옆으로 퍼지는 흙먼지
        public void Dust(Vector3 ground, Vector3 along, float strength)
        {
            for (int i = 0; i < 26 * strength; i++)
            {
                float turn = Random.value * Mathf.PI * 2f;
                var way = new Vector3(Mathf.Cos(turn), 0f, Mathf.Sin(turn));
                Emit(dust, ground + along * Random.Range(-0.8f, 0.8f) + way * 0.35f + Vector3.up * 0.12f, way * (Random.Range(1.5f, 4.6f) * strength) + Vector3.up * Random.Range(0.1f, 0.9f),
                    Random.Range(0.7f, 1.5f) * Mathf.Sqrt(strength), Random.Range(1.1f, 2.4f), new Color32(255, 255, 255, (byte)Random.Range(70, 150)));
            }
        }

        void Update()
        {
            if (!glow.enabled) return;
            bright = Mathf.MoveTowards(bright, 0f, bright / Mathf.Max(0.02f, fadeSeconds) * Time.deltaTime * 2f + Time.deltaTime);
            glow.intensity = bright;
            if (bright <= 0.5f) glow.enabled = false;
        }
    }
}
