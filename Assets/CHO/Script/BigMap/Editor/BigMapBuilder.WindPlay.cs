using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static TinyWorld.TinyWorldAssets;

namespace TinyWorld
{
    // 바람개비 언덕에서 할 일: 돌풍, 활공 고리, 절벽 끝 바람 신전
    static partial class BigMapBuilder
    {
        static void WindPlay(Transform wind)
        {
            Gust(wind);
            GlideCourse(wind);
            CapeShrine(wind);
            BurntPinwheels(wind);
        }

        static T Gift<T>(Transform chest, string title, TownPlace.Cost[] gifts, int nets) where T : Treasure
        {
            var gift = Spot<T>(chest, title, V(0, 0, 1.6f), 2.8f);
            gift.kind = LandmarkKind.Chest;
            gift.key = title;
            gift.gifts = gifts;
            gift.strongNets = nets;
            gift.before = Set(ChestModel("ChestClosed"), chest, Vector3.zero).gameObject;
            gift.after = Set(ChestModel("ChestOpen"), chest, Vector3.zero).gameObject;
            gift.after.SetActive(false);
            Box(chest, V(0, 0.6f, 0), V(1.8f, 1.5f, 1.4f));
            return gift;
        }

        static void Gust(Transform wind)
        {
            var gusts = Group("돌풍", wind).gameObject.AddComponent<Gusts>();
            gusts.cape = V(-565f, 18f, 95f);
            var ps = Group("바람 줄기", gusts.transform).gameObject.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.startLifetime = 1.1f;
            main.startSpeed = 24f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.12f);
            main.startColor = Kit.Hex("FFFFFF").Alpha(0.65f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 120;
            var emission = ps.emission; emission.rateOverTime = 0f;
            var area = ps.shape; area.shapeType = ParticleSystemShapeType.Box; area.scale = V(26f, 7f, 2f);
            var fade = ps.colorOverLifetime; fade.enabled = true;
            var gone = new Gradient();
            gone.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) }, new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.3f), new GradientAlphaKey(0f, 1f) });
            fade.color = gone;
            var look = ps.GetComponent<ParticleSystemRenderer>();
            look.sharedMaterial = Big.Glow("Dot", 5, 1.3f, Color.white);
            look.renderMode = ParticleSystemRenderMode.Stretch;
            look.velocityScale = 0.09f;
            look.lengthScale = 1f;
            gusts.streaks = ps;
        }

        static void GlideHost(GlideRings course) => Host(course.transform, "Wind", "바람 고리 활공", On(-432.5f, 173.5f), 150f,
            "활공대에서 뛰어 바람 고리를 차례로 지나가요.\n보는 쪽으로 날고, 모두 지나면 내려앉는 자리의 상자가 열려요.", course.Begin);

        static void GlideCourse(Transform wind)
        {
            var t = Group("바람 고리", wind);
            var course = t.gameObject.AddComponent<GlideRings>();
            course.wind = Group("Wind", t).gameObject.AddComponent<GlideWind>();
            course.deck = Group("Deck", t, On(-428f, 181f, 1.6f));
            var ring = Kit.Model("Wind Ring", kit =>
            {
                kit.Use("glow#9FE8F0").Ring(Vector3.zero, 3.3f, 0.12f, V(90, 0, 0), 80, 12);
                string[] tones = { "4FBFC4", "FFF6E6", "F6C338" };
                // 고리에 꽂힌 바람개비 깃
                for (int i = 0; i < 12; i++) kit.Within(Vector3.zero, V(0, 0, i * 30f), Vector3.one, () =>
                {
                    foreach (int f in new[] { 1, -1 }) kit.Use("paint").Surface(12, 8, (u, v) => { float w = 0.36f * Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Clamp(u * 0.92f + 0.06f, 0f, 1f)), 0.7f); return V((v - 0.5f) * 2f * w - 0.5f * u * u, 3.3f + u * 1.15f, 0.3f * Mathf.Sin(v * 2.6f) * u + 0.008f * f); }, (u, v) => Color.Lerp(Kit.Hex(tones[i % 3]), Color.white, Mathf.Abs(v - 0.5f) < 0.09f ? 0.55f : u * 0.18f), false, false, f);
                    kit.Tint("F2C14E").Ball(V(0, 3.36f, 0), 0.13f, 14, 10);
                });
            }, false);
            var bright = Kit.Model("Wind Ring Bright", kit => kit.Use("bright#FFD65A").Ring(Vector3.zero, 3.05f, 0.14f, V(90, 0, 0), 80, 12), false, q => Lamp(q, V(0, 0, 0.6f), Big.Hex("FFD65A"), 12f, 6f));
            // 활공대에서 북쪽으로 나가 오른쪽으로 돌며 언덕 뒤쪽 풀밭에 내려앉는다
            var points = new[] { V(-423.3f, 23.8f, 188.0f), V(-415.9f, 23.0f, 195.2f), V(-406.9f, 22.0f, 200.8f), V(-396.9f, 20.8f, 204.6f), V(-386.2f, 19.4f, 206.9f), V(-375.2f, 17.6f, 208.0f) };
            course.rings = points.Select((p, i) =>
            {
                Vector3 way = i + 1 < points.Length ? points[i + 1] - p : p - points[i - 1];
                if (i > 0 && i + 1 < points.Length) way = points[i + 1] - points[i - 1];
                way.y = 0f;
                var one = Group("고리 " + (i + 1), t, p, V(0, Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg, 0));
                Wobble(Set(ring, Group("Turn", one), Vector3.zero).parent, 0f, default, default, default, V(0, 0, 26f));
                return one;
            }).ToArray();
            course.lights = course.rings.Select(r => Set(bright, r, Vector3.zero).gameObject).ToArray();
            GlideHost(course);

            var at = On(-363f, 208f, 0.05f);
            var land = Group("내려앉는 자리", wind, at, V(0, 250f, 0));
            Set(Kit.Model("Landing Ring", kit =>
            {
                string[] tones = { "E8603C", "FFF6E6", "4FBFC4", "FFF6E6" };
                for (int i = 0; i < 24; i++) kit.Use("paint").Tint(tones[i % 4]).Surface(12, 14, (u, v) =>
                {
                    // 둥글린 조약돌이 이어진 고리
                    float a = (i * 15f + 0.5f + u * 14f) * Mathf.Deg2Rad, b = v * Mathf.PI * 2f, k = Mathf.Min(1f, Mathf.Sqrt(Mathf.Max(0f, Mathf.Min(u, 1f - u)) * 9f));
                    float x = Mathf.Sign(Mathf.Cos(b)) * Mathf.Pow(Mathf.Abs(Mathf.Cos(b)), 0.55f), y = Mathf.Sign(Mathf.Sin(b)) * Mathf.Pow(Mathf.Abs(Mathf.Sin(b)), 0.55f), r = 4.4f + x * 0.42f * Mathf.Lerp(0.6f, 1f, k);
                    return V(Mathf.Sin(a) * r, 0.12f + y * 0.17f * k, Mathf.Cos(a) * r);
                }, null, false, true, 0);
            }, false), land, Vector3.zero);
            var chest = Gift<WindChest>(Group("활공 상자", land), "활공 상자", Costs((Mat.Glow, 5), (Mat.Fiber, 6), (Mat.Honey, 4)), 3);
            chest.swirl = Group("Swirl", land).gameObject;
            var twist = Kit.Model("Wind Swirl", kit =>
            {
                for (int k = 0; k < 4; k++)
                    kit.Use(k % 2 == 0 ? "glow#BFF3F6" : "glow#FFFFFF").Tube(Enumerable.Range(0, 34).Select(i => { float q = i / 33f, a = q * 7f + k * Mathf.PI / 2f, r = 1.25f + q * 0.7f; return V(Mathf.Cos(a) * r, 0.1f + q * 3.1f, Mathf.Sin(a) * r); }).ToArray(), q => 0.055f * Mathf.Sin(Mathf.PI * Mathf.Clamp(q, 0.03f, 0.97f)), 6);
            }, false);
            Wobble(Set(twist, Group("Turn", chest.swirl.transform), Vector3.zero).parent, 0f, default, default, default, V(0, -210f, 0));
        }

        static void CapeTop(Kit kit, float r, float h) => kit.Use("paint").Lathe(V(0, -h, 0), r > 3f ? 96 : 52, new[] { Kit.P(0, 0), Kit.P(r * 0.86f, 0), Kit.P(r * 0.95f, h * 0.2f), Kit.P(r * 0.97f, h * 0.45f), Kit.P(r, h * 0.55f), Kit.P(r, h * 0.82f), Kit.P(r - 0.05f, h * 0.95f), Kit.P(r - 0.14f, h), Kit.P(0, h) }, (u, v) => Color.Lerp(Kit.Hex("A48FC4"), Kit.Hex("DCCDF0"), Mathf.Clamp01(v * 2.4f)) * (0.96f + 0.05f * Mathf.Sin(u * 40f)));

        static void CapeShrine(Transform wind)
        {
            const float top = 17f;
            // 벼랑 끝에서 바다 위 신전까지 이어지는 돌기둥
            var pillar = Enumerable.Range(0, 2).Select(k => Kit.Model("Cape Pillar " + k, kit =>
            {
                kit.Use("paint").Column(V(0, -24f, 0), 23.7f, q => Mathf.Lerp(1.75f, 1.32f, Mathf.Pow(q, 0.6f)), "655684", "AC9BCB", k * 5 + 3, 2f + 0.3f * k);
                CapeTop(kit, 1.62f, 0.46f);
                kit.Within(V(0, 0.02f, 0), V(-90f, k * 70f, 0), V(1f, 1f, 0.35f), () => SpiralIcon(kit, "8A63D8", 0.92f, 2.6f));
                foreach (var (a, r) in new[] { (40f, 0.3f), (74f, 0.2f), (205f, 0.26f) }) kit.Use("paint").Tint("7FB46A").Ball(Quaternion.Euler(0, a, 0) * V(0, -0.02f, 1.42f), V(r, 0.1f, r), default, 18, 8);
            }, true)).ToArray();
            var from = V(-561.5f, top, 100.5f); var to = V(-573.5f, top, 78f);
            for (int i = 0; i < 5; i++) { var p = Vector3.Lerp(from, to, i / 4.6f) + V(i % 2 == 0 ? 0.6f : -0.7f, 0.25f * i * 0.5f, 0); Set(pillar[i % 2], wind, p, 1f, i * 40f); }

            var t = Group("바람 신전", wind, V(-576.5f, top + 0.6f, 72.5f), V(0, 28f, 0));
            Set(Kit.Model("Cape Shrine", kit =>
            {
                kit.Use("paint").Column(V(0, -24.5f, 0), 24.1f, q => Mathf.Lerp(3.5f, 5f, Mathf.Pow(q, 2.4f)), "655684", "AC9BCB", 11, 2.6f, 64);
                CapeTop(kit, 5.25f, 0.62f);
                kit.Tint("8A63D8").Ring(V(0, 0.01f, 0), 4.55f, 0.07f, default, 80, 8).Ring(V(0, 0.01f, 0), 1.75f, 0.05f, default, 60, 8);
                for (int i = 0; i < 24; i++) kit.Within(Vector3.zero, i * 15f, () => kit.Tint("A892CC").Box(V(0, 0.005f, 3.15f), V(0.05f, 0.03f, 2.5f), default, 0.01f));
                for (int i = 0; i < 12; i++) kit.Within(V(0, 0.01f, 0), V(-90f, i * 30f + 15f, 0), V(1f, 1f, 0.3f), () => kit.Within(V(0, 4.1f, 0), V(0, 0, 0), Vector3.one, () => SpiralIcon(kit, "8A63D8", 0.3f, 2f)));
                // 바람이 지나는 고둥 문 셋
                for (int k = 0; k < 6; k++) kit.Within(V(0, 0, 0), k * 60f, () =>
                {
                    if (k == 0) return;
                    kit.Use("paint").Fluted(V(0, 0, 4f), 0.44f, 4.5f, "F4ECFF");
                    kit.Use("shell").Conch(V(0, 4.9f, 4f), 0.5f, 1.1f, 2.8f, "8A63D8", "F3E6FF", default, 0.3f, 0.8f, 34, 44);
                });
                kit.Use("paint").Tint("CDBBE6").Tube(Enumerable.Range(0, 41).Select(i => Quaternion.Euler(0, 60f + i * 6f, 0) * V(0, 4.45f, 4f)).ToArray(), q => 0.2f, 16);
                kit.Tint("B9A6D8").Lathe(V(0, 0, -0.6f), 48, new[] { Kit.P(0, 0), Kit.P(1.2f, 0), Kit.P(1.22f, 0.1f), Kit.P(1.02f, 0.18f), Kit.P(0.9f, 0.34f), Kit.P(0.98f, 0.52f), Kit.P(1.14f, 0.6f), Kit.P(1.14f, 0.68f), Kit.P(1.08f, 0.72f), Kit.P(0, 0.72f) });
            }, true, q => { Lamp(q, V(0, 2.6f, 0), Big.Hex("C79BFF"), 13f, 7f); Sparks(q, V(0, 2.4f, 0), V(8, 4, 8), Kit.Hex("DCC4FF"), 8f, 0.22f, 0.6f, 4f); }), t, Vector3.zero);
            var bell = Group("바람 소라", t, V(0, 0.7f, -0.6f));
            var gift = Spot<Treasure>(bell, "바람 신전", V(0, -0.6f, 1.9f), 3f);
            gift.key = "바람 신전";
            gift.words = "E 바람 소라에 귀 대기";
            gift.gifts = Costs((Mat.Pearl, 3), (Mat.Glow, 6));
            gift.strongNets = 4;
            gift.before = Group("Edge", bell).gameObject;
            var shell = Group("Shell", bell, V(0, 0.95f, 0));
            Set(Kit.Model("Wind Conch", kit => kit.Use("shell").Conch(V(0, -0.7f, 0), 0.72f, 1.7f, 3.2f, "7FD6DC", "FFFFFF", default, 0.3f, 0.8f, 30, 40)), shell, Vector3.zero);
            Wobble(shell, 1.4f, default, V(0, 0.14f, 0), default, V(0, 30f, 0));

            // 떨어지면 다시 올라오는 바람 기둥
            var draft = Group("솟는 바람", wind, V(-558.8f, WorldLayout.WaterLevel, 90.5f)).gameObject.AddComponent<Updraft>();
            draft.height = 27f - WorldLayout.WaterLevel;
            draft.land = Group("Land", draft.transform);
            draft.land.position = On(-555.5f, 107f);
            var coil = Kit.Model("Updraft Coil", kit =>
            {
                for (int k = 0; k < 5; k++) kit.Use(k % 2 == 0 ? "glow#BFF3F6" : "glow#FFFFFF").Tube(Enumerable.Range(0, 60).Select(i => { float q = i / 59f, a = q * 11f + k * Mathf.PI * 0.4f, r = 2.2f + 0.5f * Mathf.Sin(q * 5f + k); return V(Mathf.Cos(a) * r, q * 22f, Mathf.Sin(a) * r); }).ToArray(), q => 0.07f * Mathf.Sin(Mathf.PI * Mathf.Clamp(q, 0.02f, 0.98f)), 5);
            }, false);
            Wobble(Set(coil, Group("Turn", draft.transform), Vector3.zero).parent, 0f, default, default, default, V(0, -150f, 0));
            Sparks(draft.transform, V(0, 6f, 0), V(4, 12, 4), Kit.Hex("DDFBFF"), 22f, 0.22f, 9f, 2.2f);
        }

        // 활공대 옆의 검게 탄 바람개비: 이 너머는 훨씬 강한 달팽이가 산다
        static void BurntPinwheels(Transform wind)
        {
            var burnt = Kit.Model("Burnt Pinwheel", kit =>
            {
                kit.Use("paint").Rock(V(0, 0.02f, 0), V(0.72f, 0.36f, 0.62f), "2A2228", "6B5A60", 4).Rock(V(-0.7f, -0.05f, 0.3f), V(0.34f, 0.22f, 0.3f), "2A2228", "6B5A60", 9);
                // 숯이 된 기둥
                var pole = Smooth(new[] { V(0, 0.2f, 0), V(0.1f, 1.3f, 0.03f), V(-0.09f, 2.5f, -0.02f), V(0.05f, 3.5f, 0) }, 0.1f);
                kit.Tube(pole, q => (0.135f - 0.045f * q) * (1f + 0.14f * Mathf.Sin(q * 47f) * Mathf.Sin(q * 13f)), 16, (u, v) => Color.Lerp(Kit.Hex("191214"), Kit.Hex("5A4A48"), Mathf.Clamp01(0.3f + 0.9f * KitShapes.Bumps(V(u * 9f, v * 26f, 1f)))));
                kit.Use("bright#FF6A20"); foreach (float q in new[] { 0.24f, 0.4f, 0.63f }) { int k = (int)(q * pole.Count); kit.Tube(new[] { pole[k] + V(0.02f, 0, 0.1f), pole[k + 1] + V(-0.03f, 0, 0.108f), pole[k + 2] + V(0.015f, 0, 0.1f), pole[k + 3] + V(-0.01f, 0, 0.098f) }, w => 0.02f, 7); }
                for (int i = 0; i < 4; i++)
                {
                    float size = i == 1 ? 0.62f : i == 3 ? 0.8f : 1f;
                    // 타서 너덜너덜해진 날개
                    float Torn(float v) => 1f - 0.3f * Mathf.Abs(Mathf.PerlinNoise(v * 6f + i * 3f, i * 7f) - 0.35f) * 2f - (1f - size) * 0.7f;
                    Vector3 Vane(float u, float v) { float r = u * Torn(v) * 1.75f, a = (v - 0.12f) * 62f * Mathf.Deg2Rad; return V(Mathf.Sin(a) * r, Mathf.Cos(a) * r, 0.36f * Mathf.Sin(v * Mathf.PI) * u + 0.1f * Mathf.Sin(u * 4f + i) * v); }
                    kit.Within(V(0.05f, 3.45f, 0.2f), V(0, 0, i * 90f + 14f), Vector3.one, () =>
                    {
                        foreach (int f in new[] { 1, -1 }) kit.Use("paint").Surface(20, 18, (u, v) => Vane(u, v) + V(0, 0, 0.008f * f), (u, v) => Color.Lerp(Color.Lerp(Kit.Hex("6A5350"), Kit.Hex("2A1E20"), Mathf.Clamp01(u * 1.5f + 0.7f * KitShapes.Bumps(V(u * 5f, v * 5f, i)))), Kit.Hex("0F0A0A"), Mathf.Clamp01((u - 0.8f) * 5f)), false, false, f);
                        kit.Use("bright#FF6A20").Tube(Enumerable.Range(0, 24).Select(k => Vane(1f, k / 23f)).ToArray(), q => 0.024f * (0.4f + 0.9f * Mathf.PerlinNoise(q * 9f, i * 5f)), 7);
                    });
                }
                kit.Use("paint").Tint("4A3E44").Ball(V(0.05f, 3.45f, 0.34f), V(0.17f, 0.17f, 0.12f), default, 24, 14).Tint("8A7378").Ring(V(0.05f, 3.45f, 0.36f), 0.13f, 0.03f, V(90, 0, 0), 28, 8);
                // 할퀸 자국이 난 빈 껍데기
                kit.Use("shell").Conch(V(0.9f, 0.15f, 0.5f), 0.5f, 0.9f, 2.4f, "4A3B42", "A08A8C", V(0, 0, 50f), 0.3f, 0.8f, 34, 44);
                for (int i = 0; i < 3; i++) kit.Use("glow#FF6A20").Rod(V(0.62f + i * 0.17f, 0.62f, 0.9f), V(0.78f + i * 0.17f, 0.2f, 1.02f), 0.026f, 0.008f, 10);
            }, true, q => { Smoke(q, V(0, 3.6f, 0), 1.6f, Kit.Hex("4A4048").Alpha(0.45f), 1.6f, 1.2f, V(0.5f, 0.3f, 0.5f), 4f); Sparks(q, V(0, 3f, 0), V(1.4f, 1.6f, 1.4f), Palette.Fire, 4f, 0.13f, 0.9f, 2.4f); });
            foreach (var (x, z, yaw, s) in new[] { (-434.8f, 179.5f, 200f, 1.15f), (-421.6f, 181f, 165f, 1f), (-437.5f, 174f, 225f, 0.85f) }) Set(burnt, wind, On(x, z, -0.1f), s, yaw);
        }
    }
}
