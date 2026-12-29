using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using static TinyWorld.TinyWorldAssets;

namespace TinyWorld
{
    // 거목 숲에서 할 일: 뿌리 굴 이동, 거인 버섯 뛰어오르기, 그루터기 낙엽 회오리, 달팽이가 숨은 낙엽 더미
    static partial class BigMapBuilder
    {
        static readonly string[] LeafTones = { "E08A2C", "C9502A", "F0B43C", "9C5A2A" };

        static void ForestPlay(Transform forest)
        {
            RootCaves(forest); GiantCaps(forest); StumpLift(forest); LeafPiles(forest); ForestGames(forest);
        }

        // 팔랑이며 흩어지는 낙엽
        static ParticleSystem LeafSpray(Transform parent, string name, Vector3 at, float life, float size, int most)
        {
            var ps = Group(name, parent, at).gameObject.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.startLifetime = life;
            main.startSize = new ParticleSystem.MinMaxCurve(size * 0.7f, size * 1.2f);
            main.maxParticles = most;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startRotation3D = true;
            var turn = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startRotationX = turn; main.startRotationY = turn; main.startRotationZ = turn;
            var shades = new Gradient { mode = GradientMode.Fixed };
            shades.SetKeys(LeafTones.Select((tone, i) => new GradientColorKey(Kit.Hex(tone), (i + 1f) / LeafTones.Length)).ToArray(), new[] { new GradientAlphaKey(1f, 0f) });
            main.startColor = new ParticleSystem.MinMaxGradient(shades) { mode = ParticleSystemGradientMode.RandomColor };
            var spin = ps.rotationOverLifetime;
            spin.enabled = true; spin.separateAxes = true;
            spin.x = new ParticleSystem.MinMaxCurve(-5f, 5f); spin.y = new ParticleSystem.MinMaxCurve(-3f, 3f); spin.z = new ParticleSystem.MinMaxCurve(-4f, 4f);
            var grow = ps.sizeOverLifetime;
            grow.enabled = true;
            grow.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.4f), new Keyframe(0.08f, 1f), new Keyframe(0.8f, 1f), new Keyframe(1f, 0f)));
            var skin = ps.GetComponent<ParticleSystemRenderer>();
            skin.renderMode = ParticleSystemRenderMode.Mesh;
            skin.mesh = FallingLeaf();
            skin.sharedMaterial = Big.Toon("Paint", "FFFFFF", null, 0f, 0f, 9f, 0.45f, 0.55f);
            skin.enableGPUInstancing = false;
            skin.alignment = ParticleSystemRenderSpace.World;
            skin.shadowCastingMode = ShadowCastingMode.Off;
            return ps;
        }

        // ---------- 뿌리 굴 ----------

        // 굴 안쪽 벽의 뿌리 고리. 못 찾은 동안은 뿌리가 막고 있고, 찾으면 안에서 초록 빛이 돈다
        static GameObject RootGate() => Kit.Model("Root Gate", kit =>
        {
            for (int k = 0; k < 4; k++)
            {
                float phase = k * 1.7f;
                kit.Use("paint").Tube(Enumerable.Range(0, 49).Select(i => { float a = i / 48f * Mathf.PI * 2f, r = 1.62f + 0.13f * Mathf.Sin(a * 4f + phase); return V(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0.14f * Mathf.Cos(a * 4f + phase)); }).ToArray(), q => 0.15f, 8, (u, v) => Color.Lerp(Kit.Hex("6B452C"), Kit.Hex("B8875A"), 0.5f + 0.5f * Mathf.Sin(v * 60f + phase)));
            }
            for (int i = 0; i < 9; i++)
            {
                float a = i * 40f + 12f;
                kit.Within(Quaternion.Euler(0, 0, a) * V(0, 1.78f, 0.12f), V(0, 0, a + (i % 2 == 0 ? 24f : -28f)), Vector3.one, () => Both(kit.Use("paint"), 4, 6, (u, v) => V((u - 0.5f) * 0.42f * Mathf.Sin(Mathf.PI * Mathf.Lerp(0.12f, 1f, v)), v * 0.62f, 0.12f * v), (u, v) => Color.Lerp(Kit.Hex("6FA83E"), Kit.Hex("C8E06A"), v)));
            }
        }, false);

        static GameObject RootShut() => Kit.Model("Root Gate Shut", kit =>
        {
            // 소용돌이 모양으로 오므린 뿌리
            for (int k = 0; k < 9; k++)
            {
                float from = k * Mathf.PI * 2f / 9f;
                kit.Use("paint").Tube(Enumerable.Range(0, 13).Select(i => { float q = i / 12f, a = from + q * 1.5f, r = Mathf.Lerp(1.6f, 0.1f, q); return V(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0.05f + 0.16f * q); }).ToArray(), q => Mathf.Lerp(0.27f, 0.11f, q), 8, (u, v) => Color.Lerp(Kit.Hex("5E3D28"), Kit.Hex("9C6E48"), 0.5f + 0.5f * Mathf.Sin(u * 12.5f + k)));
            }
        }, false);

        static GameObject RootGlow() => Kit.Model("Root Gate Glow", kit =>
        {
            for (int arm = 0; arm < 3; arm++)
                kit.Use(arm == 1 ? "glow#F4FFB8" : "glow#8FE07A").Tube(Enumerable.Range(0, 25).Select(i => { float q = i / 24f, a = arm * Mathf.PI * 2f / 3f + q * 4.2f; return V(Mathf.Cos(a) * (0.12f + q * 1.32f), Mathf.Sin(a) * (0.12f + q * 1.32f), -0.05f - 0.25f * (1f - q)); }).ToArray(), q => 0.05f + 0.13f * Mathf.Sin(q * Mathf.PI), 7);
            kit.Use("glow#F4FFB8").Ball(V(0, 0, -0.3f), 0.2f, 14, 9);
        }, false);

        static void RootCaves(Transform forest)
        {
            var root = Group("뿌리 굴", forest);
            GameObject gate = RootGate(), shut = RootShut(), glow = RootGlow();
            void Cave(string title, Vector3 at, float yaw, float z, float y, float size, Vector3 exit, string help, string hint)
            {
                var t = Group(title, root, at, V(0, yaw, 0));
                var frame = Group("Gate", t, V(0, y, z));
                frame.localScale = Vector3.one * size;
                var ring = Set(gate, frame, Vector3.zero);
                var cave = Spot<RootCave>(t, title, V(0, 0.4f, z + 1.6f), 3.6f);
                cave.before = ring.gameObject; // 안 쓴 장소를 알리는 빛은 테두리에만 두르고 안쪽 소용돌이는 그대로 보인다
                cave.help = help;
                cave.hint = hint;
                cave.shut = Set(shut, frame, Vector3.zero).gameObject;
                var light = Group("Glow", frame);
                Wobble(Set(glow, Group("Swirl", light), Vector3.zero), 1f, default, default, default, V(0, 0, -70f));
                Lamp(light, V(0, 0, 1.2f), Big.Hex("A8F07A"), 8f * size, 6f);
                Sparks(light, V(0, 0, 1f), V(2.4f, 2.4f, 1.4f), Kit.Hex("D8FF9A"), 5f, 0.13f, 0.4f, 2.4f);
                cave.glow = light.gameObject;
                Vector3 step = t.TransformPoint(exit);
                cave.exit = Group("Exit", t);
                cave.exit.position = V(step.x, Mathf.Max(exit.y + at.y, WorldLayout.Height(step.x, step.z) + 0.2f), step.z);
            }
            var words = new Dictionary<string, (string help, string hint)>
            {
                ["서쪽"] = ("숲 서쪽 끝. 이슬 초원에서 가까워요", "숲 서쪽 끝, 초원이 내려다보이는 언덕"),
                ["골짜기"] = ("숲 가운데 강 동쪽이에요", "숲 가운데 강을 건너 동쪽"),
                ["남쪽"] = ("숲 남쪽 갈림길 끝이에요", "그루터기에서 남쪽으로 난 갈림길 끝")
            };
            foreach (var place in WorldLayout.Places.Where(q => q.kind == "root" && !q.name.StartsWith("바닷가")))
            {
                // 굴 모양을 놓은 자리와 방향은 ForestPlaces와 같다
                var (help, hint) = words.First(w => place.name.StartsWith(w.Key)).Value;
                Cave(place.name, V(place.position.x, WorldLayout.Lowest(place.position, 1.5f), place.position.y), place.name.StartsWith("남쪽") ? Yaw(938, 1024, 949, 1011) : Downhill(place.position), -2.5f, 1.5f, 0.92f, V(0, 0.4f, 6.6f), help, hint);
            }
            var shore = P(1115.4f, 713);
            Cave("바닷가 굴", V(shore.x, -0.6f, shore.y), 90f, -3.4f, 2.4f, 1.35f, V(0, 0.8f, 1.6f), "거인 버섯 숲 아래 바닷가예요", "거인 버섯 숲 아래, 바다 쪽 절벽 밑");
            // 바닷가 굴은 물 위라서 뿌리로 엮은 발판을 둔다
            var raft = Set(Kit.Model("Root Raft", kit =>
            {
                for (int i = 0; i < 9; i++) { float x = -2.2f + i * 0.55f; kit.Use("paint").Tube(new[] { V(x, 0.02f, -2.9f), V(x + 0.12f * Mathf.Sin(i * 2f), 0.12f, -1f), V(x - 0.1f * Mathf.Sin(i * 1.3f), 0.1f, 1f), V(x * 0.94f, -0.1f, 2.9f), V(x * 0.9f, -0.9f, 3.5f) }, q => 0.31f, 9, (u, v) => Color.Lerp(Kit.Hex("6B452C"), Kit.Hex("B8875A"), 0.5f + 0.5f * Mathf.Sin(u * 12.5f + v * 9f + i))); }
                foreach (float z in new[] { -2f, 0.2f, 2.2f }) kit.Use("paint").Tint("5E3D28").Tube(new[] { V(-2.7f, -0.1f, z), V(-1f, 0.34f, z + 0.15f), V(1f, 0.34f, z - 0.1f), V(2.7f, -0.1f, z) }, q => 0.13f, 7);
                foreach (var (x, z, r) in new[] { (-2.5f, 2.2f, 0.42f), (2.4f, 1.4f, 0.34f) }) { kit.Use("paint").Tint("EBDCB0").Rod(V(x, 0, z), V(x, 0.7f, z), 0.1f, 0.08f, 8); kit.Use("lit#FFC33E").Cap(V(x, 0.64f, z), r, r * 0.75f, "FFC33E", "FFE9A8", "FF8A36", 4, 0.16f, 3, 0.1f); }
            }, false), root, V(shore.x + 0.6f, -0.45f, shore.y), 1f, 90f);
            Box(raft, V(0, -0.1f, 0), V(5.2f, 0.9f, 6f));
        }

        // ---------- 거인 버섯 ----------

        static GameObject SpringMushroom() => Kit.Model("Spring Mushroom", kit =>
        {
            // 용수철처럼 감긴 줄기
            kit.Use("paint").Tint("FFF1D6").Rod(V(0, -0.4f, 0), V(0, 0.6f, 0), 0.42f, 0.36f, 14);
            kit.Tint("F2C27A").Tube(Enumerable.Range(0, 61).Select(i => { float q = i / 60f, a = q * Mathf.PI * 7f; return V(Mathf.Cos(a) * (0.62f - 0.08f * q), 0.02f + q * 0.56f, Mathf.Sin(a) * (0.62f - 0.08f * q)); }).ToArray(), q => 0.085f, 7);
            kit.Use("lit#F2577A").Cap(V(0, 0.55f, 0), 1.75f, 0.72f, "F2577A", "FFE9D0", "FFF6E2", 11, 0.15f, 7, 0.12f);
            kit.Use("glow#FFE9A8").Ring(V(0, 0.5f, 0), 1.5f, 0.05f, default, 36, 6);
        }, true, p => Lamp(p, V(0, 1.8f, 0), Big.Hex("FF9DB6"), 5f, 2.5f));

        static void GiantCaps(Transform forest)
        {
            var grove = Group("거인 버섯", forest);
            // 큰 버섯은 ForestPlaces가 놓은 그대로다: (자리, 갓 반지름, 줄기, 갓 높이, 크기)
            float[] wide = { 8.4f, 6.6f, 5f }, stem = { 12.5f, 9f, 6.4f }, high = { 6.4f, 5f, 3.8f };
            Vector3 crown = default;
            int n = 0;
            foreach (var (x, y, k, s) in new[] { (1074f, 648f, 0, 1.1f), (1049f, 644f, 1, 1f), (1094f, 656f, 1, 1.12f), (1060f, 670f, 2, 1.1f), (1079f, 679f, 0, 0.74f), (1068f, 632f, 2, 1.25f), (1088f, 636f, 2, 0.9f), (1046f, 664f, 2, 0.8f) })
            {
                var p = P(x, y);
                var t = Group("갓 " + ++n, grove, V(p.x, WorldLayout.Lowest(p, 2f) - 0.2f + stem[k] * s, p.y));
                var cap = t.gameObject.AddComponent<BounceCap>();
                cap.radius = wide[k] * s + 0.4f;
                cap.height = high[k] * s;
                cap.rim = 0.12f * cap.height;
                if (n > 1) continue;
                // 가장 큰 갓 꼭대기에는 둥지가 있어서 여기서만 튀지 않는다
                cap.calm = 3.7f;
                crown = t.position + V(0, cap.height + 0.14f, 0);
            }
            var spring = SpringMushroom();
            foreach (var (x, z) in new[] { (438.5f, 224.5f), (389.5f, 188f), (421.5f, 174.5f), (411.5f, 200.5f) })
            {
                var t = Group("용수철 버섯", grove, V(x, WorldLayout.Lowest(new Vector2(x, z), 1f), z), V(0, x * 7f, 0));
                Set(spring, t, Vector3.zero, 1.2f);
                var cap = t.gameObject.AddComponent<BounceCap>();
                cap.radius = 2.3f;
                cap.height = 1.6f;
                cap.rim = 0.35f;
                cap.leap = 24f;
            }

            var nest = Group("갓 위 둥지", grove, crown);
            Set(Kit.Model("Cap Nest", kit =>
            {
                var random = new System.Random(21);
                float R(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());
                kit.Use("paint").Lathe(V(0, -1.6f, 0), 32, new[] { Kit.P(3.7f, 0f), Kit.P(3.8f, 1f), Kit.P(3.4f, 1.62f), Kit.P(0, 1.66f) }, (u, v) => Color.Lerp(Kit.Hex("8A5F3D"), Kit.Hex("D9B36A"), 0.5f + 0.5f * Mathf.Sin(u * 90f + v * 14f)));
                for (int i = 0; i < 64; i++)
                {
                    float a = R(0f, 360f), r = R(3.25f, 3.75f), y = R(0f, 0.72f);
                    var at = Quaternion.Euler(0, a, 0) * V(0, y, r); var way = Quaternion.Euler(R(-14f, 14f), a + 90f + R(-16f, 16f), 0) * Vector3.forward * R(0.8f, 1.5f);
                    kit.Use("paint").Tint(i % 3 == 0 ? "A5764B" : i % 3 == 1 ? "7A5238" : "C49A62").Rod(at - way, at + way, 0.1f, 0.05f, 6);
                }
                for (int i = 0; i < 26; i++) kit.Within(Quaternion.Euler(0, i * 137f, 0) * V(0, 0.09f + i % 3 * 0.02f, 0.5f + 2.6f * Mathf.Sqrt(i / 26f)), V(0, i * 71f, 0), Vector3.one, () => LeafShape(kit, LeafTones[i % 4], 0.9f));
            }, true), nest, Vector3.zero);
            for (int i = 0; i < 12; i++) { var o = Quaternion.Euler(0, i * 30f, 0) * V(0, 0.45f, 3.5f); Box(nest, o, V(2f, 1f, 0.5f), i * 30f); }
            Chest(nest, "거인 버섯 꼭대기 보물", V(0, 0.05f, -1.9f), 0f, Costs((Mat.Glow, 6), (Mat.Honey, 6)), 3);
            var rare = Group("드문 달팽이", nest, V(0, 0.4f, 1f)).gameObject.AddComponent<PerchedSnail>();
            rare.species = Species("Mushroom");
            rare.title = "갓지기 버섯달팽이";
        }

        static void LeafShape(Kit kit, string tone, float size)
        {
            Color c = Kit.Hex(tone);
            Both(kit.Use("paint"), 4, 5, (u, v) => V((u - 0.5f) * 0.62f * Mathf.Sin(Mathf.PI * Mathf.Lerp(0.1f, 1f, v)), 0.1f * Mathf.Abs(u - 0.5f) + 0.05f * Mathf.Sin(v * 5f), v - 0.5f) * size, (u, v) => c * (Mathf.Abs(u - 0.5f) < 0.14f ? 1.12f : 0.94f));
        }

        static void Chest(Transform parent, string title, Vector3 at, float yaw, TownPlace.Cost[] gifts, int nets)
        {
            var chest = Group(title, parent, at, V(0, yaw, 0));
            var gift = chest.gameObject.AddComponent<Treasure>();
            gift.kind = LandmarkKind.Chest;
            gift.title = gift.key = title;
            gift.point = Group("Step", chest, V(0, 0, 1.6f));
            gift.reach = 2.6f;
            gift.gifts = gifts;
            gift.strongNets = nets;
            gift.before = Set(ChestModel("ChestClosed"), chest, Vector3.zero).gameObject;
            gift.after = Set(ChestModel("ChestOpen"), chest, Vector3.zero).gameObject;
            gift.after.SetActive(false);
            Box(chest, V(0, 0.6f, 0), V(1.8f, 1.5f, 1.4f));
        }

        // ---------- 속 빈 그루터기 ----------

        static void StumpLift(Transform forest)
        {
            var p = P(972, 900);
            var stump = Group("낙엽 회오리", forest, V(p.x, WorldLayout.Lowest(p, 6f), p.y));
            var lift = Group("Lift", stump, V(0, 0.2f, 0)).gameObject.AddComponent<LeafLift>();
            // 돌며 솟는 낙엽
            var swirl = LeafSpray(lift.transform, "낙엽", Vector3.zero, 3f, 0.46f, 260);
            var main = swirl.main;
            main.startSpeed = 0f;
            main.prewarm = true;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            var emission = swirl.emission;
            emission.rateOverTime = 80f;
            var shape = swirl.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = lift.radius;
            shape.radiusThickness = 0.35f;
            shape.rotation = V(-90f, 0, 0);
            var way = swirl.velocityOverLifetime;
            way.enabled = true;
            way.space = ParticleSystemSimulationSpace.Local;
            way.x = way.z = 0f;
            way.y = 6.6f;
            way.orbitalX = way.orbitalZ = 0f;
            way.orbitalY = 2.6f;
            Lamp(lift.transform, V(0, 3f, 0), Big.Hex("FFC860"), 9f, 5f);

            // 그루터기 위 전망 발판. 안쪽 회오리에서 보이게 등을 단다
            const float turn = 236f;
            float a = turn * Mathf.Deg2Rad, top = 13.5f + 1.1f * Mathf.Sin(a * 3f + 0.6f) + 0.7f * Mathf.Sin(a * 7f) + 0.35f * Mathf.Sin(a * 19f);
            var deck = Group("그루터기 전망대", stump, Quaternion.Euler(0, turn, 0) * V(0, top + 0.55f, 11.2f), V(0, turn + 180f, 0));
            Set(Kit.Model("Stump Deck", kit =>
            {
                for (int i = 0; i < 9; i++) kit.Use("wood").Tint(i % 2 == 0 ? "B98A5E" : "A5764B").Box(V(-2.4f + i * 0.6f, 0, 0), V(0.56f, 0.16f, 4.4f), default, 0.03f);
                foreach (float z in new[] { -1.6f, 1.6f }) kit.Tint("7A5238").Box(V(0, -0.16f, z), V(5.4f, 0.18f, 0.24f), default, 0.03f);
                foreach (float x in new[] { -2.3f, 2.3f }) foreach (float z in new[] { -1.7f, 1.7f }) kit.Tint("6E472D").Rod(V(x, 0f, z), V(x, -2.4f, z), 0.14f, 0.18f, 9);
                // 바깥쪽 난간
                foreach (float x in new[] { -2.5f, 0f, 2.5f }) kit.Tint("6E472D").Rod(V(x, 0, -2.1f), V(x, 1.15f, -2.1f), 0.1f, 0.08f, 8);
                foreach (float x in new[] { -2.5f, 2.5f }) { kit.Tint("6E472D").Rod(V(x, 0, 1.9f), V(x, 3.4f, 1.9f), 0.11f, 0.08f, 8); kit.Rope(V(x, 1f, -2.1f), V(x, 1f, 1.9f), 0.2f, 0.05f); }
                kit.Rope(V(-2.5f, 1.05f, -2.1f), V(0, 1.05f, -2.1f), 0.16f, 0.05f); kit.Rope(V(0, 1.05f, -2.1f), V(2.5f, 1.05f, -2.1f), 0.16f, 0.05f);
                kit.Use("wood").Tint("7A5238").Beam(V(-2.8f, 3.3f, 1.9f), V(2.8f, 3.3f, 1.9f), 0.16f, 0.16f);
                // 단풍잎 지붕
                for (int i = 0; i < 17; i++) kit.Within(V(-2.7f + i * 0.34f, 3.45f, 1.9f), V(i % 2 == 0 ? 64f : 108f, i * 19f % 30f - 15f, 0), Vector3.one, () => LeafShape(kit, LeafTones[i % 4], 1.25f));
                foreach (float x in new[] { -1.4f, 1.4f }) { kit.Use("paint").Tint("3E2A1E").Rod(V(x, 3.3f, 1.9f), V(x, 2.95f, 1.9f), 0.03f, 0.03f, 5); LampHead(kit, V(x, 2.62f, 1.9f), "FFC03A", "5E3C26", 0.24f); }
            }, false, q => Lamp(q, V(0, 2.6f, 2.2f), Big.Hex("FFC060"), 9f, 5f)), deck, Vector3.zero);
            Box(deck, V(0, -0.2f, 0), V(5.4f, 0.56f, 4.4f));
            Box(deck, V(0, 0.6f, -2.2f), V(5.2f, 1.2f, 0.2f));
            foreach (int s in new[] { -1, 1 }) Box(deck, V(2.6f * s, 0.6f, 0), V(0.2f, 1.2f, 4.2f));
            Chest(deck, "그루터기 전망대 보물", V(0, 0.08f, -1.1f), 0f, Costs((Mat.Honey, 5), (Mat.Wood, 8)), 2);
        }

        // ---------- 낙엽 더미 ----------

        static GameObject LeafMound(int kind) => Kit.Model("Leaf Pile " + kind, kit =>
        {
            var random = new System.Random(40 + kind);
            float R(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());
            float High(float r) => 1.15f * Mathf.Pow(Mathf.Max(0f, 1f - r * r), 0.8f);
            kit.Use("paint").Lathe(V(0, -0.1f, 0), 22, new[] { Kit.P(1.6f, 0f), Kit.P(1.3f, 0.42f), Kit.P(0.9f, 0.76f), Kit.P(0.45f, 0.98f), Kit.P(0, 1.04f) }, (u, v) => Color.Lerp(Kit.Hex("8A4A24"), Kit.Hex("C9702C"), 0.5f + 0.5f * Mathf.Sin(u * 80f + v * 23f)));
            for (int i = 0; i < 150; i++)
            {
                float r = Mathf.Sqrt(R(0f, 1.25f)), a = i * 137.5f;
                var at = Quaternion.Euler(0, a, 0) * V(0, (r < 1f ? High(r) : 0f) + R(0f, 0.07f), r * 1.65f);
                float tilt = r < 1f ? r * 52f : R(-6f, 8f);
                kit.Within(at, V(0, a, 0), Vector3.one, () => kit.Within(Vector3.zero, V(tilt + R(-22f, 22f), R(-60f, 60f), R(-20f, 20f)), Vector3.one, () => LeafShape(kit, LeafTones[(i + kind) % (kind == 0 ? 4 : 3)], R(0.5f, 0.78f))));
            }
            kit.Use("paint").Tint("7A5238").Rod(V(0.5f, 0.5f, 0.3f), V(1.2f, 1.25f, 0.5f), 0.05f, 0.03f, 6).Rod(V(0.95f, 0.98f, 0.42f), V(0.9f, 1.35f, 0.3f), 0.03f, 0.02f, 5);
        }, false);

        static void LeafPiles(Transform forest)
        {
            var root = Group("낙엽 더미", forest);
            var mounds = new[] { LeafMound(0), LeafMound(1) };
            var kinds = new[] { "Mushroom", "GreatTree", "Ground", "Flower", "Apple", "Lians" }.Select(Species).ToArray();
            var random = new System.Random(77);
            var chosen = new List<Vector2>();
            bool Near(Vector2 p, float r, System.Func<Surface, bool> what) { for (int i = 0; i < 16; i++) { var o = new Vector2(Mathf.Sin(i * Mathf.PI / 8f), Mathf.Cos(i * Mathf.PI / 8f)) * r; if (what(WorldLayout.SurfaceAt(p.x + o.x, p.y + o.y))) return true; } return false; }
            // 길에서 보이지만 길을 막지 않는 자리에 드문드문
            for (int i = 0; i < 6000 && chosen.Count < 18; i++)
            {
                var p = new Vector2(Mathf.Lerp(215f, 545f, (float)random.NextDouble()), Mathf.Lerp(-245f, 245f, (float)random.NextDouble()));
                if (WorldLayout.RegionAt(p.x, p.y).key != "earth" || WorldLayout.SurfaceAt(p.x, p.y) != Surface.Ground || !WorldLayout.CanStand(p.x, p.y)) continue;
                if (Near(p, 3.5f, q => q != Surface.Ground) || !Near(p, 9f, q => q == Surface.Road)) continue;
                if (Mathf.Abs(WorldLayout.Height(p.x + 1.6f, p.y) - WorldLayout.Height(p.x - 1.6f, p.y)) + Mathf.Abs(WorldLayout.Height(p.x, p.y + 1.6f) - WorldLayout.Height(p.x, p.y - 1.6f)) > 0.9f) continue;
                if (chosen.Any(q => (q - p).magnitude < 34f) || WorldLayout.Places.Any(q => (q.position - p).magnitude < 11f) || WorldLayout.Plants.Any(q => (q.position - p).magnitude < 3.4f)) continue;
                chosen.Add(p);
                var t = Group("낙엽 더미 " + chosen.Count, root, WorldLayout.OnGround(p), V(0, i * 41f % 360f, 0));
                var pile = t.gameObject.AddComponent<LeafPile>();
                pile.pile = Group("Pile", t);
                Set(mounds[chosen.Count % 2], pile.pile, Vector3.zero, 1f + 0.12f * (chosen.Count % 3));
                pile.species = kinds;
                pile.leaves = LeafSpray(t, "Leaves", V(0, 0.5f, 0), 2.2f, 0.42f, 60);
                var main = pile.leaves.main;
                main.playOnAwake = false;
                main.loop = false;
                main.startSpeed = new ParticleSystem.MinMaxCurve(3f, 8f);
                main.gravityModifier = 0.55f;
                var emission = pile.leaves.emission;
                emission.enabled = false;
                var shape = pile.leaves.shape;
                shape.shapeType = ParticleSystemShapeType.Hemisphere;
                shape.radius = 1f;
                shape.rotation = V(-90f, 0, 0);
                var drag = pile.leaves.limitVelocityOverLifetime;
                drag.enabled = true;
                drag.limit = 1.6f;
                drag.dampen = 0.09f;
            }
            if (chosen.Count < 14) Debug.LogError($"낙엽 더미 자리가 모자랍니다: {chosen.Count}");
            Debug.Log("낙엽 더미 " + string.Join(" ", chosen.Select(q => $"({q.x:0},{q.y:0})")));
        }
    }
}
