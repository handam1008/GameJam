using System;
using System.Collections.Generic;
using System.Linq;
using SnailPlus;
using TinyWorld;
using UnityEngine;

namespace BasePlus
{
    /// 담아 갈 수 있는 환경물(꽃, 나무, 바위, 통나무)을 심는다.
    /// 가까우면 풀에서 꺼내고 멀어지면 돌려준다. 담아 간 자리는 플레이어가 멀리 떠나 있어야 다시 자란다.
    public class Harvest
    {
        class Spot { public PropData prop; public ShrinkableProp live; public bool taken; public float readyAt; }

        class Patch
        {
            public Vector3 center;
            public float radius, regrow;
            public bool awake, wood;
            public readonly List<Spot> spots = new List<Spot>();
        }

        const float WakeDistance = 75f, SleepDistance = 95f, CheckSeconds = 0.25f;
        const float WoodGap = 30f, WoodRadius = 10f, WoodRegrow = 60f;
        const int SpawnsPerFrame = 6, ExtraLogWood = 2;

        readonly GameManager game;
        readonly PropData log, branch;
        readonly List<Patch> patches = new List<Patch>();
        float checkLeft;

        public Harvest(GameManager game)
        {
            this.game = game;
            log = game.database.PropNamed("Nature_Log");
            branch = game.database.PropNamed("Nature_Branch");
            foreach (var (center, radius, regrow, props) in Plus.Fields)
            {
                var patch = new Patch { center = center, radius = radius, regrow = regrow };
                foreach (var prop in props)
                    for (int i = 0; i < prop.population; i++) patch.spots.Add(new Spot { prop = prop });
                patches.Add(patch);
            }
            ScatterWood();
        }

        /// 맵 전체를 칸으로 나누어 칸마다 통나무와 나뭇가지를 조금씩 둔다.
        void ScatterWood()
        {
            var random = new System.Random(23);
            float Next() => (float)random.NextDouble();
            var origin = WorldLayout.Origin;
            var size = WorldLayout.Size;
            for (float x = origin.x; x < origin.x + size.x; x += WoodGap)
                for (float z = origin.y; z < origin.y + size.y; z += WoodGap)
                {
                    var at = new Vector2(x + Next() * WoodGap, z + Next() * WoodGap);
                    float chance = Next();
                    bool hasLog = Next() < 0.5f, twoBranches = Next() < 0.4f;
                    if (!Dry(at.x, at.y) || chance > Share(WorldLayout.RegionAt(at.x, at.y).key)) continue;
                    var patch = new Patch { center = WorldLayout.OnGround(at), radius = WoodRadius, regrow = WoodRegrow, wood = true };
                    if (hasLog && log != null) patch.spots.Add(new Spot { prop = log });
                    if (branch != null)
                        for (int i = 0; i < (twoBranches ? 2 : 1); i++) patch.spots.Add(new Spot { prop = branch });
                    patches.Add(patch);
                }
        }

        static float Share(string region)
        {
            switch (region)
            {
                case "earth": case "pen": return 0.95f;
                case "plain": case "swamp": return 0.85f;
                case "wind": case "lake": case "mount": return 0.6f;
                default: return 0.25f;
            }
        }

        public void Update()
        {
            if ((checkLeft -= Time.deltaTime) > 0f) return;
            var here = game.player.transform.position;
            int budget = SpawnsPerFrame;
            foreach (var patch in patches)
            {
                float distance = Vector3.Distance(here, patch.center) - patch.radius;
                if (patch.awake && distance > SleepDistance) Sleep(patch);
                else if (!patch.awake && distance < WakeDistance) Wake(patch);
                if (!patch.awake) continue;
                foreach (var spot in patch.spots)
                {
                    if (spot.taken || spot.live != null) continue;
                    if (budget-- <= 0) return; // 남은 것은 다음 프레임에 이어서 심는다.
                    Spawn(patch, spot);
                }
            }
            checkLeft = CheckSeconds;
        }

        static void Sleep(Patch patch)
        {
            patch.awake = false;
            foreach (var spot in patch.spots)
            {
                if (spot.live != null) spot.live.Release();
                spot.live = null;
            }
        }

        /// 다시 자라는 것은 안 보이는 동안 끝난 일이라, 돌아왔을 때만 확인한다.
        static void Wake(Patch patch)
        {
            patch.awake = true;
            foreach (var spot in patch.spots)
                if (spot.taken && Time.time >= spot.readyAt) spot.taken = false;
        }

        void Spawn(Patch patch, Spot spot)
        {
            spot.live = ShrinkableProp.Spawn(spot.prop, RandomPoint(patch), () =>
            {
                var at = spot.live.Center;
                spot.live = null;
                spot.taken = true;
                spot.readyAt = Time.time + patch.regrow;
                if (spot.prop != log) return;
                game.Vivarium.Give(Mat.Wood, ExtraLogWood);
                Fx.WorldText(at + Vector3.up * 1.4f, $"덤 +{ExtraLogWood} {Materials.Name(Mat.Wood)}", Materials.Color(Mat.Wood), 0.1f);
            });
        }

        Vector3 RandomPoint(Patch patch)
        {
            for (int i = 0; i < 40; i++)
            {
                var offset = UnityEngine.Random.insideUnitCircle * patch.radius;
                float x = patch.center.x + offset.x, z = patch.center.z + offset.y;
                if (!Dry(x, z)) continue;
                var at = WorldLayout.OnGround(new Vector2(x, z), 0.05f);
                if (patch.wood && Physics.CheckSphere(at + Vector3.up * 1.6f, 0.9f, WorldLayout.Solid, QueryTriggerInteraction.Ignore)) continue;
                return at;
            }
            return patch.center + Vector3.up * 0.05f;
        }

        static bool Dry(float x, float z)
        {
            var surface = WorldLayout.SurfaceAt(x, z);
            return surface != Surface.Road && surface != Surface.Lava && WorldLayout.CanStand(x, z);
        }

        /// 아직 화면에 없는 것까지 쳐서 가장 가까운 자리
        public Vector3? Nearest(Vector3 here, Func<PropData, bool> wanted)
        {
            var patch = patches.Where(p => p.spots.Any(s => !s.taken && wanted(s.prop))).OrderBy(p => (p.center - here).sqrMagnitude).FirstOrDefault();
            return patch?.center;
        }
    }
}
