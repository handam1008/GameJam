using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using static TinyWorld.TinyWorldAssets;

namespace TinyWorld
{
    // 거울 바다: 물속 랜드마크와 부두
    static partial class BigMapBuilder
    {
        // 바닥에서 수면까지 올라가는 공기 방울
        static void Bubbles(Transform t, Vector3 at, float depth, float wide, float rate, float size, float speed = 2.4f) =>
            Ambient(t, at, V(wide, 0.4f, wide), Kit.Hex("E9FDFF"), rate, size, V(0, speed, 0), Big.Glow("BubbleDot", 1, 1.25f, Color.white, 0.95f), Mathf.Max(1.5f, depth / speed));

        static float Depth(Vector3 at) => WorldLayout.WaterLevel - at.y;

        static void SeaPlaces()
        {
            Vents(); Spring(); Current(); MirrorTemple(); MirrorPalace(); Wreck(); ConeField(); ReefCave(); Docks(); SunkenRuins(); DeepHole();
        }

        static void Vents()
        {
            var vent = Kit.Model("Bubble Vent", kit =>
            {
                kit.Use("rock").Surface(16, 12, (u, v) =>
                {
                    float a = u * Mathf.PI * 2f, wave = 1f + 0.09f * Mathf.Sin(a * 3f + v * 4f) + 0.05f * Mathf.Sin(a * 7f);
                    var p = v < 0.75f ? new Vector2(Mathf.Lerp(2.5f, 0.95f, Mathf.Pow(v / 0.75f, 0.6f)), Mathf.Lerp(-0.7f, 1.9f, v / 0.75f)) : new Vector2(Mathf.Lerp(0.95f, 0.45f, (v - 0.75f) * 4f), Mathf.Lerp(1.9f, 1.1f, (v - 0.75f) * 4f));
                    return V(Mathf.Cos(a) * p.x * wave, p.y, Mathf.Sin(a) * p.x * wave);
                }, (u, v) => Color.Lerp(Kit.Hex("5F7288"), Kit.Hex("B9CAD8"), v < 0.75f ? v * 1.3f : 0.4f));
                foreach (var (x, z, r) in new[] { (2.4f, 0.6f, 0.7f), (-2f, 1.5f, 0.55f), (0.3f, -2.5f, 0.6f), (-2.2f, -1.2f, 0.42f) }) kit.Tint("8196A8").Ball(V(x, 0f, z), V(r, r * 0.72f, r * 0.9f), V(0, x * 60f, 9), 10, 7);
                kit.Use("glow#BFF6FF").Drum(V(0, 1.05f, 0), 0.52f, 0.08f, 14, 0.01f);
                for (int i = 0; i < 4; i++) kit.Use("bubble").Ball(V(0.3f * Mathf.Sin(i * 2.4f), 2.6f + i * 1.7f, 0.3f * Mathf.Cos(i * 2.4f)), 0.26f + i * 0.11f, 14, 9);
            }, true);
            foreach (var place in WorldLayout.Places.Where(q => q.kind == "vent"))
            {
                var t = Set(vent, places, V(place.position.x, WorldLayout.Lowest(place.position, 1f), place.position.y), 1f, place.position.x * 5f);
                t.name = place.name;
                Bubbles(t, V(0, 1.6f, 0), Depth(t.position) - 1.6f, 0.5f, 9f, 0.75f);
            }
            // 구멍에서 구멍으로 이어지는 방울 길
            var kit_ = new Kit();
            foreach (var line in new[] { new[] { (836f, 182f), (860f, 180f), (894f, 176f), (924f, 170f), (957f, 156f) }, new[] { (980f, 150f), (1019f, 148f), (1040f, 112f), (1058f, 97f), (1086f, 92f) } })
                foreach (var p in Smooth(line.Select(q => G(q.Item1, q.Item2)).ToArray(), 5.5f)) { float y = Mathf.Max(WorldLayout.Height(p.x, p.z) + 2.6f, -22f); if (y < WorldLayout.WaterLevel - 0.6f) kit_.Use("bubble").Ball(V(p.x, y + 0.3f * Mathf.Sin(p.x), p.z), 0.34f + 0.12f * Mathf.Abs(Mathf.Sin(p.z)), 12, 8); }
            kit_.Put("Bubble Trail", places);
        }

        static void Spring()
        {
            var c = P(968, 152);
            var t = Group("큰 샘", places, V(c.x, WorldLayout.Lowest(c, 3f), c.y));
            float depth = Depth(t.position);
            Set(Kit.Model("Great Spring", kit =>
            {
                kit.Use("rock").Surface(48, 22, (u, v) =>
                {
                    float a = u * Mathf.PI * 2f, wave = 1f + 0.07f * Mathf.Sin(a * 5f + v * 3f) + 0.035f * Mathf.Sin(a * 13f + 1f);
                    var p = v < 0.68f ? new Vector2(Mathf.Lerp(12.5f, 5.5f, Mathf.Pow(v / 0.68f, 0.55f)), Mathf.Lerp(-1.5f, 4.6f, Mathf.Pow(v / 0.68f, 1.15f))) : new Vector2(Mathf.Lerp(5.5f, 3.7f, (v - 0.68f) / 0.32f), Mathf.Lerp(4.6f, 1.4f, Mathf.Pow((v - 0.68f) / 0.32f, 1.4f)));
                    return V(Mathf.Cos(a) * p.x * wave, p.y * (1f + 0.05f * Mathf.Sin(a * 4f)), Mathf.Sin(a) * p.x * wave);
                }, (u, v) => Color.Lerp(Kit.Hex("5B6F86"), Kit.Hex("C6D8E4"), v < 0.68f ? v * 1.45f : 0.55f) * (Mathf.RoundToInt(u * 48f) % 5 == 0 ? 0.9f : 1f));
                for (int i = 0; i < 13; i++) { var o = Quaternion.Euler(0, i * 28f, 0) * V(0, 0, 11.5f + (i * 5 % 4)); kit.Tint(i % 2 == 0 ? "8CA0B2" : "74899E").Ball(o, V(1.5f, 1.1f, 1.2f) * (0.7f + 0.2f * (i % 3)), V(0, i * 50f, 8), 12, 8); }
                kit.Use("glow#A6F4FF").Drum(V(0, 1.3f, 0), 4.2f, 0.1f, 32, 0.02f);
                kit.Use("glow#E9FFFF").Ring(V(0, 4.55f, 0), 5.2f, 0.17f, default, 48, 6);
                kit.Use("bubble").Lathe(V(0, 3.6f, 0), 34, new[] { Kit.P(5f, 0), Kit.P(3.9f, 2.4f), Kit.P(3.5f, 6f), Kit.P(3.6f, 11f), Kit.P(4.3f, 15f), Kit.P(5.8f, 17.4f) });
                for (int i = 0; i < 34; i++) { float a = i * 2.4f, r = 0.5f + (i * 7 % 10) * 0.29f, y = 3f + i * 0.52f; kit.Ball(V(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r), 0.3f + (i * 3 % 5) * 0.17f, 16, 10); }
            }, true), t, Vector3.zero);
            Bubbles(t, V(0, 3f, 0), depth - 3f, 5.6f, 46f, 1.3f, 4.2f);
            Bubbles(t, V(0, 3f, 0), depth - 3f, 3f, 20f, 2.1f, 3.4f);
            Lamp(t, V(0, 5f, 0), Big.Hex("A6F4FF"), 26f, 14f); Lamp(t, V(0, 14f, 0), Big.Hex("CFFBFF"), 22f, 8f);
            // 물 위에서도 자리가 보이게
            Decal(t, V(0, depth + 0.07f, 0), 15f, Big.Glow("SpringRing", 1, 1.15f, Kit.Hex("EFFFFF"), 0.75f)); Decal(t, V(0, depth + 0.08f, 0), 8.5f, Big.Glow("SpringRing", 1, 1.15f, Kit.Hex("EFFFFF"), 0.75f));
            Bubbles(t, V(0, depth - 0.1f, 0), 0.7f, 8f, 16f, 0.9f, 0.5f);
        }

        // 돌아오는 해류: 바깥을 돌아 얕은 여울로 데려다준다
        static List<Vector3> CurrentLine(float step) => Smooth(new[] { (1104f, 74f), (1092f, 66f), (1045f, 46f), (965f, 38f), (888f, 48f), (842f, 86f), (828f, 140f) }.Select(q => V(P(q.Item1, q.Item2).x, WorldLayout.WaterLevel - 2.6f, P(q.Item1, q.Item2).y)).ToArray(), step);

        static void Current()
        {
            var path = CurrentLine(2f);
            var t = Group("돌아오는 해류", places);
            Vector3 Along(int i) => Flat(path[Mathf.Min(i + 1, path.Count - 1)] - path[Mathf.Max(i - 1, 0)]).normalized;
            Vector3 Across(int i) { var a = Along(i); return V(a.z, 0, -a.x); }
            var kit = new Kit();
            kit.Use("bubble").Surface(8, path.Count - 1, (u, v) => { int i = Mathf.RoundToInt(v * (path.Count - 1)); float x = (u - 0.5f) * 2f; return path[i] + Across(i) * x * 5.4f + V(0, 0.9f - x * x * 0.9f, 0); }, null, false, false, 1);
            foreach (int s in new[] { -1, 1 }) kit.Use("glow#D6FBFF").Tube(Enumerable.Range(0, path.Count).Select(i => path[i] + Across(i) * 5.4f * s).ToArray(), q => 0.07f, 5);
            for (int i = 5; i < path.Count - 3; i += 7)
                foreach (int s in new[] { -1, 1 }) kit.Use("glow#F2FFFF").Beam(path[i] + Along(i) * 1.5f + V(0, 1.1f, 0), path[i] - Along(i) * 1f + Across(i) * 2.5f * s + V(0, 0.95f, 0), 0.55f, 0.14f, 0.04f);
            kit.Put("Current", t);
            for (int i = 8; i < path.Count; i += 17) Ambient(t, path[i] + V(0, 0.4f, 0), V(9, 1.6f, 9), Kit.Hex("E9FDFF"), 5f, 0.5f, Along(i) * 4.5f, Big.Glow("BubbleDot", 1, 1.25f, Color.white, 0.95f), 7f);
            var buoy = Kit.Model("Buoy", kit_ =>
            {
                kit_.Use("paint").Ball(V(0, 0.2f, 0), V(1.55f, 1.4f, 1.55f), default, 24, 16, d => Kit.Hex(Mathf.Abs(d.y) < 0.27f ? "FFF8F0" : "E8483C"));
                kit_.Tint("FFF8F0").Ring(V(0, -0.1f, 0), 1.62f, 0.3f, default, 28, 9).Tint("5B5566").Rod(V(0, 1.4f, 0), V(0, 3.6f, 0), 0.1f, 0.08f, 8);
                kit_.Use("bright#FFC94A").Ball(V(0, 3.85f, 0), 0.32f, 14, 9);
            }, false, p => Lamp(p, V(0, 3.9f, 0), Big.Hex("FFC94A"), 11f, 5f));
            foreach (var (x, y) in new[] { (905f, 31f), (1010f, 26f), (1090f, 42f), (1146f, 100f), (846f, 187f) }) Afloat("Buoy", x, y, x, x < 850f ? 0.8f : 1.35f);
        }

        static void MirrorTemple()
        {
            var temple = Kit.Model("Mirror Temple", kit =>
            {
                kit.Use("stone").Tint("9FB6CF").Drum(V(0, -1.6f, 0), 13f, 2.2f, 48, 0.16f).Tint("BACDE2").Drum(V(0, 0.5f, 0), 11.4f, 0.55f, 48, 0.12f).Tint("D6E3F1").Drum(V(0, 1f, 0), 9.8f, 0.5f, 48, 0.1f);
                kit.Use("paint").Tint("F4F9FF").Ring(V(0, 1.55f, 0), 8f, 0.42f, default, 60, 8);
                kit.Use("glow#9ADFFF").Drum(V(0, 1.2f, 0), 7.8f, 0.36f, 60, 0.03f);
                foreach (var (x, w) in new[] { (-2.4f, 1.3f), (-0.4f, 0.5f), (3.4f, 0.8f) }) kit.Use("glow#F0FCFF").Box(Quaternion.Euler(0, 35, 0) * V(x, 0, 0) + V(0, 1.575f, 0), V(w, 0.02f, 11f - Mathf.Abs(x) * 1.2f), V(0, 35, 0), 0f);
                float[] tall = { 10f, 6.2f, 10f, 3.1f, 10f, 10f, 4.4f, 7.4f };
                for (int i = 0; i < 8; i++)
                {
                    float yaw = i * 45f + 22.5f;
                    var o = Quaternion.Euler(0, yaw, 0) * V(0, 0, 10.3f);
                    kit.Use("stone").Tint("BACDE2").Box(o + V(0, 1.35f, 0), V(2.3f, 0.7f, 2.3f), V(0, yaw, 0), 0.1f);
                    for (int k = 0; k * 1.5f < tall[i]; k++) kit.Tint(k % 2 == 0 ? "DCE8F4" : "C3D5E8").Box(o + V(0, 2.4f + k * 1.5f, 0), V(1.55f, 1.48f, 1.55f), V(0, yaw + (k * 7 % 5 - 2) * 0.8f, 0), 0.1f, 0.98f);
                    if (tall[i] < 9f) { kit.Tint("C3D5E8").Box(o + V(0.2f, 2.2f + Mathf.Ceil(tall[i] / 1.5f) * 1.5f, 0.1f), V(1.4f, 0.9f, 1.4f), V(9, yaw + 20f, 13), 0.12f, 0.7f); continue; }
                    kit.Tint("BACDE2").Box(o + V(0, 12.7f, 0), V(2.3f, 0.7f, 2.3f), V(0, yaw, 0), 0.1f);
                    kit.Use("glow#BFEFFF").Conch(o + V(0, 13f, 0), 0.75f, 1.3f, 2.6f, "FFFFFF", "FFFFFF", default, 0.3f, 0.8f, 18, 20);
                }
                Vector3 Top(int i) => Quaternion.Euler(0, i * 45f + 22.5f, 0) * V(0, 13.45f, 10.3f);
                kit.Use("stone").Tint("D6E3F1").Beam(Top(4) + V(0, 0.2f, 0), Top(5) + V(0, 0.2f, 0), 1.9f, 0.9f, 0.1f);
                // 쓰러진 기둥
                foreach (var (p, yaw, n) in new[] { (V(13.6f, 0.3f, 6f), 24f, 4), (V(-9f, 0.2f, -14f), 105f, 3) }) for (int k = 0; k < n; k++) kit.Tint(k % 2 == 0 ? "DCE8F4" : "C3D5E8").Box(p + Quaternion.Euler(0, yaw, 0) * V(0, k * 0.05f, k * 1.62f), V(1.55f, 1.55f, 1.5f), V(k * 4f, yaw + k * 5f, 12f + k * 6f), 0.1f);
                for (int i = 0; i < 5; i++) kit.Use("paint").Tint("4F9A7C").Ball(Quaternion.Euler(0, i * 77f, 0) * V(0, 1.05f, 10.8f), V(1f, 0.12f, 0.7f), V(0, i * 60f, 0), 10, 5);
            }, true, p => { Lamp(p, V(0, 4.6f, 0), Big.Hex("AEE6FF"), 24f, 13f); Sparks(p, V(0, 5f, 0), V(18, 9, 18), Kit.Hex("DDF7FF"), 12f, 0.26f, 0.35f, 7f); });
            Stand(temple, 1040, 80, 12f, 4f, 1f, 0.2f, "거울 신전");
        }

        static void MirrorPalace()
        {
            var c = P(1112, 88);
            var t = Group("거울 궁전", places, V(c.x, WorldLayout.Height(c.x, c.y), c.y), V(0, Yaw(1112, 88, 1052, 104), 0));
            var palace = Kit.Model("Mirror Palace", kit =>
            {
                kit.Use("stone").Tint("D9C7A4").Drum(V(0, -1f, 0), 20.5f, 1.35f, 64, 0.14f).Tint("EADCC0").Drum(V(0, 0.3f, 0), 18.6f, 0.36f, 64, 0.08f);
                for (int i = 0; i < 48; i++) kit.Tint(i % 2 == 0 ? "5AA6DC" : "F6FAFF").Box(Quaternion.Euler(0, i * 7.5f, 0) * V(0, 0.68f, 15.4f), V(1.96f, 0.1f, 1.5f), V(0, i * 7.5f, 0), 0.03f);
                for (int i = 0; i < 30; i++) kit.Tint(i % 2 == 0 ? "F6FAFF" : "86C6EA").Box(Quaternion.Euler(0, i * 12f, 0) * V(0, 0.68f, 10.6f), V(2.12f, 0.1f, 0.9f), V(0, i * 12f, 0), 0.03f);
                // 짝지은 기둥. +z가 들어오는 쪽
                foreach (float a in new[] { 38f, 88f, 138f, -38f, -88f, -138f })
                {
                    Vector3 L(float d) => Quaternion.Euler(0, a + d, 0) * V(0, 0, 17f);
                    foreach (float d in new[] { -6.5f, 6.5f })
                    {
                        kit.Use("stone").Tint("B9CDE4").Drum(L(d) + V(0, 0.6f, 0), 1.25f, 0.6f, 20, 0.08f).Tint("B9CDE4").Drum(L(d) + V(0, 8.9f, 0), 1.2f, 0.6f, 20, 0.08f);
                        kit.Use("paint").Lathe(L(d) + V(0, 1.1f, 0), 20, Enumerable.Range(0, 9).Select(i => Kit.P(0.86f - 0.012f * i, i * 0.98f)).ToArray(), (u, v) => Kit.Hex("EDF4FC") * (Mathf.RoundToInt(u * 20f) % 2 == 0 ? 1f : 0.88f));
                    }
                    kit.Use("stone").Tint("D3E1F0").Beam(Quaternion.Euler(0, a - 9.5f, 0) * V(0, 9.95f, 17f), Quaternion.Euler(0, a + 9.5f, 0) * V(0, 9.95f, 17f), 2.3f, 0.95f, 0.1f);
                    kit.Use("glow#BFEFFF").Conch(Quaternion.Euler(0, a, 0) * V(0, 10.4f, 17f), 0.9f, 1.7f, 2.8f, "FFFFFF", "FFFFFF", default, 0.3f, 0.8f, 20, 22);
                }
                // 부채 조개 왕좌
                kit.Within(V(0, 0.6f, -14.6f), V(-9f, 0, 0), Vector3.one, () =>
                {
                    foreach (int f in new[] { 1, -1 }) kit.Use("shell").Surface(66, 12, (u, v) => { float a = Mathf.Lerp(-8f, 188f, u) * Mathf.Deg2Rad, wave = Mathf.Cos(u * Mathf.PI * 22f), r = 8.2f * v * (1f + 0.035f * wave * v); return V(Mathf.Cos(a) * r, 0.6f + Mathf.Sin(a) * r * 1.02f, 0.5f * v * wave * 0.6f + 1.7f * v * v + 0.09f * f); }, (u, v) => Color.Lerp(Kit.Hex(f > 0 ? "7FC4EA" : "4F86C4"), Kit.Hex(f > 0 ? "F2FBFF" : "9FD2F0"), v) * (Mathf.Cos(u * Mathf.PI * 22f) > 0f ? 1f : 0.86f), false, false, f);
                    kit.Use("paint").Tint("F2C14E").Ball(V(0, 0.5f, 0.5f), V(1.5f, 1f, 1f), default, 16, 10);
                });
                kit.Use("stone").Tint("B9CDE4").Drum(V(0, 0.5f, -11f), 4f, 0.9f, 30, 0.12f).Tint("D3E1F0").Drum(V(0, 1.3f, -11f), 3f, 0.5f, 30, 0.1f);
                // 왕관
                kit.Use("paint").Tint("F2C14E").Lathe(V(0, 9.4f, -11.8f), 30, new[] { Kit.P(1.75f, 0), Kit.P(1.8f, 0.05f), Kit.P(1.95f, 0.9f), Kit.P(1.85f, 0.9f), Kit.P(1.68f, 0f) });
                for (int i = 0; i < 7; i++) { var o = Quaternion.Euler(0, i * 360f / 7f, 0) * V(0, 0, 1.9f); kit.Lathe(V(0, 10.2f, -11.8f) + o, 8, new[] { Kit.P(0, 0), Kit.P(0.45f, 0), Kit.P(0.08f, 1.5f), Kit.P(0, 1.5f) }).Use("glow#9ADFFF").Ball(V(0, 11.8f, -11.8f) + o, 0.22f, 10, 7).Use("paint").Tint("F2C14E"); }
            }, true, p => { Lamp(p, V(0, 6f, 2f), Big.Hex("BFEFFF"), 28f, 11f); Lamp(p, V(0, 7f, -10f), Big.Hex("FFE6A8"), 16f, 8f); Decal(p, V(0, 0.74f, 0), 18f, Big.Glow("Circle_8FE8FF", 3, 1.1f, Kit.Hex("8FE8FF"), 0.7f)); });
            Set(palace, t, Vector3.zero);
            Dome(t, "Palace Dome", 23.5f, 18.5f, Vector3.zero, "D9E8F6");
            var pearl = PearlStand(); foreach (int s in new[] { -1, 1 }) Set(pearl, t, V(5.4f * s, 0.1f, 20.5f), 1f, 0f);
            var a_ = CoralPlant("Coral Palace A", "4F7FD0", "CFE6FF", 41); var b_ = CoralPlant("Coral Palace B", "B06CD8", "F2D6FF", 42);
            for (int i = 0; i < 9; i++) { float a = 28f + i * 38f; var o = Quaternion.Euler(0, a, 0) * V(0, 0, 26f + i % 3 * 1.6f); var w = t.TransformPoint(o); o.y = WorldLayout.Height(w.x, w.z) - t.position.y; Set(i % 2 == 0 ? a_ : b_, t, o, 1.2f + 0.3f * (i % 3), a * 3f); }
        }

        static void Wreck()
        {
            var ship = Kit.Model("Sunken Ship", kit =>
            {
                var random = new System.Random(17);
                float R(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());
                Vector3 Hull(float u, float v, float shrink = 1f)
                {
                    float w = (Kit.Pow(Mathf.Sin(Mathf.PI * Mathf.Lerp(0.2f, 1f, v)), 0.6f) * 4.4f + 0.06f) * shrink, a = u * Mathf.PI / 2f, lift = Mathf.Pow(Mathf.Abs(v - 0.42f) / 0.58f, 2.4f) * 2.7f;
                    return V(Mathf.Sin(a) * w, Mathf.Lerp(4.3f, -1.5f * shrink, Kit.Pow(Mathf.Cos(a), 0.7f)) + lift * (0.45f + 0.55f * Mathf.Abs(Mathf.Sin(a))), Mathf.Lerp(-13f, 14.5f, v));
                }
                bool Gone(float u, float v) => u < -0.18f && u > -0.86f && Mathf.Abs(v - 0.55f) < 0.1f + 0.05f * Mathf.Sin(u * 17f) || u > 0.62f && Mathf.Abs(v - 0.34f) < 0.09f;
                const int strakes = 16, along = 13;
                for (int i = 0; i < strakes; i++)
                    for (int j = 0; j < along; j++)
                    {
                        float a = -1f + 2f * i / strakes, b = a + 2f / strakes * 0.985f, shift = (i % 3) * 0.33f / along, c = Mathf.Clamp01((float)j / along + shift - 0.33f / along), d = Mathf.Clamp01((j + 0.985f) / along + shift - 0.33f / along);
                        if (j == 0) c = 0f; if (j == along - 1) d = 1f;
                        if (Gone((a + b) / 2f, (c + d) / 2f) || random.NextDouble() < 0.045) continue;
                        kit.Use("wood").Tint((i + j) % 3 == 0 ? "8A6244" : (i + j) % 3 == 1 ? "7A553A" : "94704F", R(0.88f, 1.08f)).Slab(Hull(a, c), Hull(b, c), Hull(b, d), Hull(a, d), 0.17f, 0.035f);
                    }
                for (int k = 0; k < 11; k++) { float v = 0.07f + k * 0.085f; kit.Tint("5E4330").Tube(Enumerable.Range(0, 15).Select(i => Hull(-1f + i / 7f, v, 0.95f)).ToArray(), q => 0.17f, 7); }
                kit.Tint("5E4330").Tube(Enumerable.Range(0, 20).Select(i => Hull(0f, i / 19f, 1.05f)).ToArray(), q => 0.32f, 8);
                foreach (int s in new[] { -1, 1 }) kit.Tint("A67B52").Tube(Enumerable.Range(0, 20).Select(i => Hull(s, i / 19f) + V(0, 0.12f, 0)).ToArray(), q => 0.2f, 8);
                // 갑판: 가운데가 꺼졌다
                for (int i = 0; i < 44; i++)
                {
                    float v = 0.1f + i * 0.0195f; if (v > 0.42f && v < 0.64f && random.NextDouble() < 0.72) continue;
                    var edge = Hull(0.86f, v, 0.98f);
                    kit.Tint(i % 2 == 0 ? "9A7552" : "85623F", R(0.9f, 1.06f)).Box(V(0, 3.1f + Mathf.Pow(Mathf.Abs(v - 0.42f) / 0.58f, 2.4f) * 2.3f, edge.z), V(edge.x * 2f, 0.16f, 0.5f), V(R(-2f, 2f), 0, R(-1.5f, 1.5f)), 0.03f);
                }
                // 고물 선실
                kit.Tint("85623F").Box(V(0, 6.4f, -9.4f), V(5.4f, 3f, 5f), default, 0.12f, 0.94f).Tint("5E4330").Box(V(0, 8.05f, -9.4f), V(6f, 0.35f, 5.7f), V(0, 0, 0), 0.08f);
                for (int i = 0; i < 3; i++) { kit.Use("wood").Tint("5E4330").Box(V(-1.7f + i * 1.7f, 6.5f, -11.96f), V(1.25f, 1.4f, 0.16f), default, 0.04f); kit.Use("glow#7FE9E0").Box(V(-1.7f + i * 1.7f, 6.5f, -12.02f), V(0.95f, 1.1f, 0.12f), default, 0.02f); }
                kit.Use("paint").Tint("2A2226").Extrude(V(0, 4.95f, -6.86f), Kit.ArchLine(1.5f, 2.4f), 0.05f, default, 0.01f);
                // 부러진 돛대와 찢어진 돛
                kit.Use("wood").Tint("6E4F37").Rod(V(0, -0.4f, 1.6f), V(-0.4f, 10.6f, 0.9f), 0.42f, 0.32f, 12).Rod(V(-0.2f, 10f, 1f), V(8.2f, 5.2f, 5.2f), 0.33f, 0.2f, 10).Rod(V(-4.4f, 8f, 1.5f), V(4.2f, 9.2f, 0.2f), 0.2f, 0.17f, 8);
                kit.Rod(V(0, 6.4f, 13.4f), V(0.3f, 9.4f, 20f), 0.3f, 0.14f, 9);
                kit.Use("paint").Surface(18, 14, (u, v) => { var top = Vector3.Lerp(V(-4.2f, 7.9f, 1.6f), V(4f, 9.1f, 0.3f), u); float drop = 5.6f * (0.62f + 0.38f * Mathf.Abs(Mathf.Sin(u * 9.4f + 0.5f))) * v; return top + V(0, -drop, 1.3f * Mathf.Sin(v * 2.6f) + 0.3f * Mathf.Sin(u * 8f)); }, (u, v) => Kit.Hex(Mathf.FloorToInt(u * 6f) % 2 == 0 ? "E9E0CC" : "C9BDA8") * Mathf.Lerp(1f, 0.82f, v), false, false, 1);
                kit.Surface(18, 14, (u, v) => { var top = Vector3.Lerp(V(-4.2f, 7.9f, 1.6f), V(4f, 9.1f, 0.3f), u); float drop = 5.6f * (0.62f + 0.38f * Mathf.Abs(Mathf.Sin(u * 9.4f + 0.5f))) * v; return top + V(0, -drop, 1.27f * Mathf.Sin(v * 2.6f) + 0.3f * Mathf.Sin(u * 8f) - 0.03f); }, (u, v) => Kit.Hex("B5AA98") * Mathf.Lerp(1f, 0.82f, v), false, false, -1);
                // 달팽이 뱃머리 장식
                kit.Use("paint").Tint("F2C14E").Conch(V(0, 6.9f, 14.6f), 0.95f, 1.7f, 2.6f, "F2C14E", "FFE9A8", V(70, 0, 0), 0.3f, 0.7f, 22, 24);
                // 산호와 해초가 앉은 자리
                for (int i = 0; i < 14; i++) { var p = Hull((i % 2 == 0 ? 1f : -1f) * (0.45f + 0.04f * (i * 5 % 9)), 0.1f + i * 0.06f, 1.02f); kit.Tint(i % 3 == 0 ? "4F9A7C" : i % 3 == 1 ? "E38A9C" : "D9B45A").Ball(p, V(0.55f, 0.4f, 0.6f) * (0.7f + 0.15f * (i % 4)), V(0, i * 40f, 0), 9, 6); }
            }, true, p => { Lamp(p, V(0, 6.5f, -13.6f), Big.Hex("7FE9E0"), 14f, 8f); Lamp(p, V(-2.5f, 1.5f, 2f), Big.Hex("FFD98A"), 9f, 5f); });
            var t = Stand(ship, 1096, 187, 0f, 5f, 1f, 1.3f, "가라앉은 배");
            t.localRotation = Quaternion.Euler(-3f, 64f, 15f);
            Stand(Kit.Model("Ship Cargo", kit =>
            {
                Barrel(kit, V(0, 0.1f, 0), 0.75f, 1.8f, "8A6244"); kit.Within(V(2.6f, 0.6f, 1.2f), V(84, 30, 0), Vector3.one, () => Barrel(kit, Vector3.zero, 0.7f, 1.7f, "7A553A"));
                Crate(kit, V(-2.6f, 0.1f, 0.8f), 1.5f, 20f, "94704F"); kit.Within(V(-1.2f, 0.1f, 3f), V(14, 60, 12), Vector3.one, () => Crate(kit, Vector3.zero, 1.2f, 0f, "85623F"));
                // 닻
                kit.Within(V(5.2f, 1.6f, -2f), V(0, 30, 28), Vector3.one, () => { kit.Use("paint").Tint("5F6B7C").Rod(V(0, -1.6f, 0), V(0, 2.2f, 0), 0.18f, 0.16f, 9).Ring(V(0, 2.6f, 0), 0.42f, 0.11f, V(90, 0, 0), 18, 7).Rod(V(-0.9f, 1.7f, 0), V(0.9f, 1.7f, 0), 0.12f, 0.12f, 8).Tube(Enumerable.Range(0, 11).Select(i => { float a = Mathf.PI * (1.12f + 0.76f * i / 10f); return V(Mathf.Cos(a) * 1.8f, Mathf.Sin(a) * 1.8f + 0.1f, 0); }).ToArray(), q => 0.17f, 9); });
            }, true), 1086, 179, 40f, 2f);
        }

        static void ConeField()
        {
            var shells = new[] { "D9772E", "B5542E", "8A5CB0" }.Select((tone, k) => Kit.Model("Cone Shell " + k, kit => ConeShape(kit, tone), true)).ToArray();
            int n = 0;
            foreach (var (x, y, s, yaw, tilt) in new[] { (866f, 204f, 1.25f, 20f, 66f), (879f, 214f, 1f, 140f, 74f), (892f, 206f, 1.4f, 250f, 60f), (872f, 219f, 0.85f, 310f, 80f), (898f, 217f, 1.05f, 80f, 70f), (884f, 199f, 0.8f, 190f, 76f), (860f, 214f, 0.9f, 110f, 64f) })
            {
                var t = Stand(shells[n++ % 3], x, y, 0f, 1f, s, 1.15f * s, "청자고둥 껍데기");
                t.localRotation = Quaternion.Euler(0, yaw, 0) * Quaternion.Euler(tilt, 0, 0);
            }
        }

        // 세모 무늬가 있는 원뿔 껍데기. 뾰족한 쪽이 아래다
        static void ConeShape(Kit kit, string tone)
        {
            Color white = Kit.Hex("FFF9F0"), mark = Kit.Hex(tone);
            Vector2 Line(float v) => v < 0.74f ? new Vector2(0.14f + 1.72f * Mathf.Pow(v / 0.74f, 0.9f), -4.8f + 4.8f * v / 0.74f) : new Vector2(1.86f * Mathf.Pow(1f - (v - 0.74f) / 0.26f, 0.85f), 1.9f * Mathf.Pow((v - 0.74f) / 0.26f, 1.2f) + 0.16f * Mathf.Sin((v - 0.74f) / 0.26f * Mathf.PI * 5f));
            kit.Use("shell").Surface(60, 72, (u, v) => { var p = Line(v); float a = u * Mathf.PI * 2f; return V(Mathf.Cos(a) * p.x, p.y, Mathf.Sin(a) * p.x); }, (u, v) =>
            {
                if (v > 0.74f) return Color.Lerp(mark, white, 0.5f + 0.5f * Mathf.Sin((v - 0.74f) / 0.26f * Mathf.PI * 10f + u * 6.28f));
                float row = v / 0.74f * 9f, across = u * 10f + Mathf.Floor(row) * 0.5f, f = Mathf.Abs(across - Mathf.Floor(across) - 0.5f) * 2f, g = row - Mathf.Floor(row);
                return Color.Lerp(white, mark, Mathf.Clamp01((g * 0.86f - f) * 8f)) * Mathf.Lerp(0.86f, 1f, v);
            });
            kit.Use("paint").Tint("4A2F3A").Box(V(1.02f, -2.6f, 0), V(0.5f, 3.6f, 0.28f), V(0, 0, -19), 0.1f);
        }

        static void ReefCave()
        {
            var t = Group("산호 굴", places, G(985, 225, 0f), V(0, 0, 0));
            Set(Kit.Model("Reef Cave", kit =>
            {
                kit.Use("rock").Cave(7f, 6.2f, 3.2f, 13f, 22, "4B4A6E", "A79AB8", "C08AA8", 0.32f, 14, 5f);
                foreach (var (x, z, r) in new[] { (-7.2f, 3.8f, 2f), (7.4f, 3.4f, 2.4f), (-9.6f, -1f, 2.6f), (9.8f, -1.6f, 2.8f) }) kit.Spire(V(x, -2.8f, z), r, r * 1.5f + 2.4f, 8, (int)(x * 7f + 90f), "45446A", "9C90B4", 0.2f, V(0, x * 20f, 0), new[] { 1f, 1.05f, 0.86f, 0.5f, 0f });
            }, true), t, Vector3.zero);
            Lamp(t, V(0, 2.4f, 1.6f), Big.Hex("9A8CFF"), 14f, 6f);
            var kinds = new[] { ("Coral Cave A", "E0506E", "FFC0CC", 51), ("Coral Cave B", "F08A3C", "FFE0A8", 52), ("Coral Cave C", "A65BD8", "F0D0FF", 53) }.Select(q => CoralPlant(q.Item1, q.Item2, q.Item3, q.Item4)).ToArray();
            int n = 0;
            foreach (var (x, z, s) in new[] { (-5.6f, 7.2f, 1.5f), (5.9f, 7f, 1.3f), (-10.4f, 4.6f, 1.6f), (10.8f, 4.4f, 1.8f), (-8.4f, 8.8f, 1f), (8.8f, 8.6f, 1.1f), (-12.6f, 0.8f, 1.4f), (12.8f, 0.6f, 1.3f) })
            {
                var w = t.TransformPoint(V(x, 0, z));
                Set(kinds[n % 3], t, V(x, WorldLayout.Height(w.x, w.z) - t.position.y, z), s, n++ * 71f);
            }
            Sparks(t, V(0, 3f, 3f), V(16, 6, 9), Kit.Hex("D9CCFF"), 7f, 0.24f, 0.3f, 6f);
        }

        static void Docks()
        {
            Pier("Pier West", new[] { (818f, 184.6f), (826f, 185f), (838f, 186f) }, 1.4f, "lake");
            Afloat("Boat Sail", 832, 190.4f, 96f, 1.1f); Afloat("Rowboat Blue", 829, 180.6f, 80f, 1.05f);
            Pier("Pier East", new[] { (1111f, 258f), (1108.4f, 249f), (1106f, 236f) }, 1.3f, "lake");
            Afloat("Boat Sail Pink", 1100.6f, 240f, 200f, 1.1f);
        }

        static void SunkenRuins()
        {
            var ruin = Kit.Model("Sunken Ruins", kit =>
            {
                kit.Use("stone").Tint("8FA9A0").Box(V(0, -2.6f, 0), V(15f, 1.6f, 11f), V(2, 0, -2), 0.16f);
                foreach (var (x, z, h, lean) in new[] { (-5.4f, 3.4f, 7.6f, 2f), (-1.8f, 3.6f, 7.6f, -1f), (2.2f, 3.4f, 4.2f, 4f), (5.8f, 3f, 6.4f, -3f), (-5.6f, -3.2f, 5.2f, -4f), (4.8f, -3.4f, 2.8f, 6f) })
                    kit.Within(V(x, -2f, z), V(lean, x * 20f, -lean), Vector3.one, () => { kit.Tint("8FA9A0").Box(V(0, 0.3f, 0), V(2f, 0.7f, 2f), default, 0.08f); for (int k = 0; k * 1.1f < h; k++) kit.Tint(k * 1.1f < 2.2f ? "7D9A86" : k % 2 == 0 ? "C3D3CC" : "AFC2BB").Drum(V(0.03f * (k % 3 - 1), 0.6f + k * 1.1f, 0), 0.78f, 1.08f, 16, 0.08f); });
                kit.Tint("B7C9C1").Box(V(-3.6f, 6.9f, 3.5f), V(5.4f, 0.8f, 1.7f), V(0, 2, -3), 0.1f).Tint("A3B8B0").Box(V(1.2f, -1f, -0.4f), V(1.6f, 1.3f, 4.6f), V(6, 40, 18), 0.12f).Drum(V(6.6f, -1.4f, -0.4f), 0.78f, 2.4f, 16, 0.08f);
                for (int i = 0; i < 10; i++) kit.Use("paint").Tint("5E9A62").Ball(V(-6f + i * 1.3f, -1.75f, (i * 37 % 9) - 4f), V(0.9f, 0.14f, 0.7f), V(0, i * 45f, 0), 10, 5);
            }, true);
            Stand(ruin, 1072, 301, 24f, 3f, 1.1f, 2.9f, "잠긴 폐허");
        }

        static void DeepHole()
        {
            var c = G(1040, 128);
            var t = Group("깊은 구멍", places, c);
            Sparks(t, V(0, 19f, 0), V(34, 36, 26), Kit.Hex("7FF2FF"), 30f, 0.34f, 0.25f, 8f);
            Sparks(t, V(0, 14f, 0), V(24, 24, 18), Kit.Hex("C79BFF"), 12f, 0.3f, 0.2f, 8f);
            Lamp(t, V(0, 5f, 0), Big.Hex("4FD6FF"), 26f, 14f); Lamp(t, V(0, 26f, 0), Big.Hex("3FA6E6"), 26f, 7f);
            var kit = new Kit();
            for (int i = 0; i < 15; i++)
            {
                float a = i * 24f + (i * 13 % 7); bool low = i % 3 == 2;
                var o = Quaternion.Euler(0, a, 0) * V(0, 0, 1f); var p = V(o.x * (low ? 15f : 27f), 0, o.z * (low ? 11f : 22f));
                p.y = WorldLayout.Height(c.x + p.x, c.z + p.z) - c.y;
                for (int k = 0; k < 3; k++) kit.Use(i % 2 == 0 ? "glow#6FE6FF" : "glow#B79BFF").Spire(p + V(0.9f * (k - 1), -0.4f, 0.5f * (k % 2)), 0.42f, 2.6f - 0.7f * Mathf.Abs(k - 1), 6, i * 3 + k, "FFFFFF", "FFFFFF", 0.1f, V(14f * (k - 1), a, 12f * (k - 1)), new[] { 0.7f, 1f, 0.8f, 0f });
            }
            kit.Put("Deep Crystals", t);
        }
    }
}
