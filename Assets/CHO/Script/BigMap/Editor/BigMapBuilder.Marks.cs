using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using static TinyWorld.TinyWorldAssets;
using M = TinyWorld.PlaceholderModels;
using Object = UnityEngine.Object;

namespace TinyWorld
{
    // 전망탑, 석상, 둥지, 상자, 야영지, 우두머리 자리. 앞의 다섯은 팀이 만든 모양을 그대로 쓴다
    static partial class BigMapBuilder
    {
        const BindingFlags Hidden = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;

        static void Team(string what, Transform body, params object[] more)
        {
            var method = typeof(WorldMapBuilder).GetMethod(what, Hidden) ?? throw new MissingMethodException("WorldMapBuilder." + what + "가 없습니다. 이름이 바뀌었는지 확인하세요.");
            typeof(TinyWorldBuilder).GetField("random", Hidden).SetValue(null, new System.Random(body.parent.GetSiblingIndex() + 5));
            typeof(WorldMapBuilder).GetField("field", Hidden)?.SetValue(null, field);
            method.Invoke(null, new object[] { body }.Concat(more).ToArray());
        }

        static Transform Body(string name, Transform root, Vector2 at, float yaw = 0f)
        {
            var t = Group("Body", Group(name, root, WorldLayout.OnGround(at)), default, V(0, yaw, 0));
            t.gameObject.AddComponent<Merged>();
            return t;
        }

        static float Yaw(float px, float py, float tx, float ty) => Mathf.Atan2(tx - px, py - ty) * Mathf.Rad2Deg;

        // 땅이 낮아지는 쪽
        static float Downhill(Vector2 p, float reach = 5f)
        {
            Vector2 sum = Vector2.zero;
            for (int i = 0; i < 24; i++) { float a = i * Mathf.PI / 12f; var d = new Vector2(Mathf.Sin(a), Mathf.Cos(a)); sum -= d * WorldLayout.Height(p.x + d.x * reach, p.y + d.y * reach); }
            return Mathf.Atan2(sum.x, sum.y) * Mathf.Rad2Deg;
        }

        static void Marks()
        {
            var root = places;
            int turn = 0;
            foreach (var place in WorldLayout.Places)
            {
                string region = WorldLayout.RegionAt(place.position.x, place.position.y).key;
                turn += 67;
                switch (place.kind)
                {
                    case "tower":
                        if (place.name.StartsWith("등대섬")) Lighthouse(Body(place.name, root, place.position));
                        else Team("Tower", Body(place.name, root, place.position));
                        break;
                    case "statue": Team("Statue", Body(place.name, root, place.position), region); break;
                    case "nest": Team("Nest", Body(place.name, root, place.position)); break;
                    case "chest": Team("Treasure", Body(place.name, root, place.position, turn % 360), Vector3.zero); break;
                    case "camp":
                        var camp = Body(place.name, root, place.position);
                        Team("Camp", camp);
                        foreach (string extra in new[] { "Closed", "Open" }) Object.DestroyImmediate(camp.parent.Find(extra).gameObject);
                        Object.DestroyImmediate(camp.parent.GetComponent<Landmark>());
                        Object.DestroyImmediate(camp.Find("Point").gameObject);
                        break;
                }
            }
        }

        // 등대: 전망탑과 똑같이 올라가서 볼 수 있다
        static void Lighthouse(Transform t)
        {
            var spot = t.parent;
            Object.DestroyImmediate(t.GetComponent<Merged>());
            t.localRotation = Quaternion.Euler(0, 200f, 0);
            const float top = 13f;
            Set(Kit.Model("Lighthouse", kit =>
            {
                kit.Use("stone").Tint("B9B3B8").Drum(V(0, -1.6f, 0), 3.9f, 2.3f, 28, 0.14f, 3.6f);
                kit.Use("paint").Lathe(V(0, 0.4f, 0), 30, Enumerable.Range(0, 13).Select(i => Kit.P(Mathf.Lerp(2.9f, 1.9f, Mathf.Pow(i / 12f, 0.8f)), i / 12f * (top - 1f))).Prepend(Kit.P(0, 0)).ToArray(), (u, v) => Kit.Hex(Mathf.FloorToInt(Mathf.Clamp01((v - 0.18f) / 0.82f) * 5.99f) % 2 == 0 ? "FFF6EA" : "D9483C"));
                Door(kit, V(0, 0.6f, 2.78f), 1.3f, 2.2f);
                foreach (var (a, y, r) in new[] { (30f, 5f, 2.5f), (-40f, 8f, 2.2f), (150f, 6.4f, 2.36f), (100f, 9.4f, 2.1f) }) RoundWindow(kit, Quaternion.Euler(0, a, 0) * V(0, 0, r + 0.05f) + V(0, y, 0), 0.4f, a, "7A4E30", "FFC94A");
                kit.Use("wood").Tint("B98A5E").Drum(V(0, top - 0.5f, 0), 3.1f, 0.45f, 30, 0.06f);
                kit.Tint("8D6244");
                for (int i = 0; i < 16; i++) { if (i == 8) continue; var o = Quaternion.Euler(0, i * 22.5f, 0) * V(0, 0, 2.95f); kit.Rod(o + V(0, top - 0.1f, 0), o + V(0, top + 1f, 0), 0.07f, 0.06f, 7); }
                kit.Tube(Enumerable.Range(0, 30).Select(i => Quaternion.Euler(0, 191.25f + i * 337.5f / 29f, 0) * V(0, 0, 2.95f) + V(0, top + 1f, 0)).ToArray(), q => 0.07f, 7);
                kit.Use("paint").Tint("4F5F78").Drum(V(0, top - 0.06f, 0), 1.35f, 0.6f, 20, 0.05f);
                for (int i = 0; i < 6; i++) { var o = Quaternion.Euler(0, i * 60f, 0) * V(0, 0, 1.2f); kit.Rod(o + V(0, top + 0.5f, 0), o + V(0, top + 2.5f, 0), 0.07f, 0.07f, 6); }
                kit.Lathe(V(0, top + 2.45f, 0), 24, new[] { Kit.P(0, 0), Kit.P(1.65f, 0), Kit.P(1.7f, 0.12f), Kit.P(1.1f, 0.9f), Kit.P(0.16f, 1.7f), Kit.P(0.1f, 2.3f), Kit.P(0, 2.32f) }, (u, v) => Kit.Hex("D9483C"));
                kit.Use("glass").Lathe(V(0, top + 0.5f, 0), 20, new[] { Kit.P(1.12f, 0), Kit.P(1.12f, 1.98f) });
            }, true), t, Vector3.zero);
            var ladder = Kit.Model("Lighthouse Ladder", kit =>
            {
                kit.Use("wood").Tint("7A5238"); foreach (int s in new[] { -1, 1 }) kit.Rod(V(0.42f * s, 0f, 0), V(0.42f * s, top + 1.1f, 0), 0.075f, 0.065f, 7);
                for (float y = 0.4f; y < top + 0.9f; y += 0.46f) kit.Tint("B98A5E").Rod(V(-0.44f, y, 0), V(0.44f, y, 0), 0.05f, 0.05f, 6);
            });
            Set(ladder, t, V(0, -0.2f, -3.35f)); Group("Ladder", t, V(0, -0.3f, -3.35f)).gameObject.AddComponent<Ladder>().height = top + 0.7f;
            GameObject unlit = Group("Unlit", spot).gameObject, lit = Group("Lit", spot).gameObject;
            Part("Ball", unlit.transform, V(0, top + 1.45f, 0), 1.1f, Big.Toon("LighthouseGlassOff", "8C98A8"));
            Part("Ball", lit.transform, V(0, top + 1.45f, 0), 1.2f, Big.Shine("Bright_FFC94A", "FFC94A", 0.3f, 1.7f));
            Lamp(lit.transform, V(0, top + 1.6f, 0), Palette.Gold, 34f, 14f);
            var mark = spot.gameObject.AddComponent<Landmark>();
            mark.kind = LandmarkKind.Tower; mark.title = spot.name; mark.reach = 2.6f; mark.point = Group("Point", t, V(0, top + 0.1f, 0)); mark.before = unlit; mark.after = lit;
        }

        // 우두머리 자리: 왕관처럼 안으로 굽은 뿔 돌이 둘러선 빈터
        static void BossRing(string name, float px, float py, float r, float open, string low, string high, string gem, string material = "stone", int horns = 9, float tall = 1f)
        {
            var p = P(px, py);
            var t = Group(name, places, WorldLayout.OnGround(p));
            var kit = new Kit();
            Color a = Kit.Hex(low), b = Kit.Hex(high);
            for (int i = 0; i < horns; i++)
            {
                float yaw = open + (i + 1f) * 360f / (horns + 1f), k = (i % 2 == 0 ? 1f : 0.7f) * tall;
                var o = Quaternion.Euler(0, yaw, 0) * Vector3.forward;
                float ground = WorldLayout.Height(p.x + o.x * r, p.y + o.z * r) - t.position.y;
                if (ground < -3.5f || ground > 4f) continue;
                Vector3 At(float out_, float y) => o * (r + out_) + V(0, ground + y, 0);
                var path = Smooth(new[] { At(0f, -1.4f), At(0.35f * k, 1.3f * k), At(0.35f * k, 3.2f * k), At(-0.7f * k, 5.2f * k), At(-2.5f * k, 6.7f * k) }, 0.5f);
                kit.Use(material).Tube(path, q => Mathf.Lerp(1.02f, 0.14f, Mathf.Pow(q, 1.25f)) * k, 10, (u, v) => Color.Lerp(a, b, v * 1.15f) * (Mathf.FloorToInt(v * 9f) % 2 == 0 ? 1f : 0.93f));
                kit.Use("paint").Tint("F2C14E").Ring(path[path.Count / 3], 0.95f * k, 0.1f * k, V(0, yaw, 0), 18, 6);
                kit.Use("glow#" + gem).Spire(o * (r - 1.5f) + V(0, WorldLayout.Height(p.x + o.x * (r - 1.5f), p.y + o.z * (r - 1.5f)) - t.position.y - 0.2f, 0), 0.42f * k, 1.35f * k, 6, i + 3, "FFFFFF", "FFFFFF", 0.1f, V(0, i * 40f, 8f), new[] { 0.7f, 1f, 0.8f, 0f });
            }
            for (int i = 0; i < 22; i++)
            {
                var o = Quaternion.Euler(0, i * 360f / 22f, 0) * V(0, 0, r - 3.2f);
                kit.Use(material).Tint(i % 2 == 0 ? low : high, 0.95f).Box(o + V(0, WorldLayout.Height(p.x + o.x, p.y + o.z) - t.position.y - 0.04f, 0), V(1.5f, 0.3f, 0.85f), V(0, i * 360f / 22f, 0), 0.06f);
            }
            kit.Put(name, t, true);
            Decal(t, V(0, 0.09f, 0), (r - 4f) * 2f, Big.Glow("Circle_" + gem, 3, 1.1f, Kit.Hex(gem), 0.7f)).name = "Circle";
            Sparks(t, V(0, 2.5f, 0), V(r * 1.5f, 4f, r * 1.5f), Kit.Hex(gem), 9f, 0.24f, 0.45f, 6f);
            Lamp(t, V(0, 3.4f, 0), Kit.Hex(gem), r * 1.7f, 6f);
        }

        static GameObject SignPost(string tone = "C79A68", string dark = "7A5238", bool snow = false) => Kit.Model("Sign Post" + (snow ? " Snow" : ""), kit =>
        {
            kit.Use("wood").Tint(dark).Rod(V(0, -0.5f, 0), V(0.05f, 2.7f, 0), 0.12f, 0.09f, 8);
            foreach (var (y, yaw, s) in new[] { (2.25f, 14f, 1), (1.65f, -20f, -1) })
                kit.Within(V(0.03f, y, 0), yaw, () => kit.Use("wood").Tint(tone).Extrude(V(0, 0, 0.07f), new[] { new Vector2(-0.42f * s, -0.22f), new Vector2(0.85f * s, -0.22f), new Vector2(1.2f * s, 0f), new Vector2(0.85f * s, 0.22f), new Vector2(-0.42f * s, 0.22f) }, 0.1f, default, 0.025f, true));
            kit.Use("stone").Tint("A79FA8").Ball(V(0.2f, 0.02f, 0.12f), V(0.3f, 0.2f, 0.26f), default, 9, 6).Ball(V(-0.22f, 0f, 0.05f), V(0.24f, 0.17f, 0.22f), default, 9, 6);
            if (snow) kit.Use("paint").Tint("F2F7FF").Ball(V(0.05f, 2.72f, 0), V(0.16f, 0.1f, 0.16f), default, 8, 5).Box(V(0.3f, 2.49f, 0.12f), V(1.2f, 0.07f, 0.16f), V(0, 14, 0), 0.03f);
        }, false, t => { var c = t.gameObject.AddComponent<CapsuleCollider>(); c.center = V(0, 1.2f, 0); c.radius = 0.2f; c.height = 2.8f; });

        static GameObject Tent(string tone, string trim) => Kit.Model("Tent " + tone, kit =>
        {
            foreach (int s in new[] { -1, 1 })
            {
                kit.Use("paint").Surface(24, 8, (u, v) => { float x = 1.9f * (1f - v) * s, sag = 0.12f * Mathf.Sin(v * Mathf.PI) * Mathf.Sin(u * Mathf.PI); return V(x - sag * s, 0.05f + 2.5f * v - sag, (u - 0.5f) * 3.6f); }, (u, v) => v < 0.13f || u < 0.04f || u > 0.96f ? Kit.Hex(trim) : Color.Lerp(Kit.Hex(tone), Kit.Hex(trim), Mathf.FloorToInt(u * 5f) % 2 == 0 ? 0f : 0.55f), false, false, s);
                kit.Surface(8, 8, (u, v) => { float x = 1.9f * (1f - v) * s, sag = 0.12f * Mathf.Sin(v * Mathf.PI) * Mathf.Sin(u * Mathf.PI); return V(x - (sag + 0.05f) * s, 0.01f + 2.5f * v - sag - 0.05f * v, (u - 0.5f) * 3.56f); }, (u, v) => Kit.Hex(tone) * 0.62f, false, false, -s);
                foreach (int e in new[] { -1, 1 }) kit.Use("wood").Tint("7A5238").Rod(V(2f * s, -0.2f, 1.8f * e), V(-0.16f * s, 2.75f, 1.8f * e), 0.065f, 0.055f, 7);
            }
            kit.Use("wood").Tint("7A5238").Rod(V(0, 2.55f, -2f), V(0, 2.55f, 2f), 0.06f, 0.06f, 7);
            kit.Use("paint").Tint("E8D9B8").Box(V(0, 0.09f, 0), V(2.6f, 0.12f, 3f), default, 0.04f).Tint("D98A5A").Box(V(-0.5f, 0.2f, -0.1f), V(0.9f, 0.16f, 2f), default, 0.06f).Tint("FFF7E6").Ball(V(-0.5f, 0.32f, -0.9f), V(0.36f, 0.13f, 0.22f), default, 10, 6);
        }, false, t => Box(t, V(0, 1f, 0), V(2.6f, 2f, 3.5f)));
    }
}
