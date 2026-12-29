using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using static TinyWorld.TinyWorldAssets;
using Object = UnityEngine.Object;

namespace TinyWorld
{
    // 소라산 관문, 나선길 등불, 꼭대기 결전장
    static partial class BigMapBuilder
    {
        const float ArenaRim = 25.4f, ArenaOpen = 0.8f;

        static void Summit()
        {
            var arena = manager.gate.parent;
            foreach (string old in new[] { "Scenery", "Boulder", "Boulder" }) if (arena.Find(old) is Transform gone) Object.DestroyImmediate(gone.gameObject);
            Gate(arena);
            SpiralLamps();

            var c = P(250, 1000);
            var center = V(c.x, MountTop, c.y);
            manager.boss.arenaCenter.position = center;
            manager.boss.transform.SetPositionAndRotation(center + V(0, 0.05f, 5f), Quaternion.Euler(0, 180f, 0));

            var t = Group("꼭대기 결전장", places, center);
            Vector3 Out(float turn) => V(Mathf.Sin(turn * Mathf.PI * 2f), 0f, -Mathf.Cos(turn * Mathf.PI * 2f));
            float Yaw_(float turn) => Mathf.Atan2(Out(turn).x, Out(turn).z) * Mathf.Rad2Deg;
            var kit = new Kit();
            Color deep = Kit.Hex("46357A"), violet = Kit.Hex("8C68D0"), pale = Kit.Hex("FFF0E8");
            const int horns = 21;
            for (int i = 0; i < horns; i++)
            {
                float turn = Mathf.Lerp(0.012f, ArenaOpen - 0.012f, i / (horns - 1f)), k = i == 0 || i == horns - 1 ? 1.35f : i % 2 == 0 ? 1.08f : 0.74f, yaw = Yaw_(turn);
                var o = Out(turn) * ArenaRim;
                Vector3 At(float out_, float y) => o + Out(turn) * out_ + V(0, y, 0);
                var path = Smooth(new[] { At(-0.2f, -1.6f), At(0.5f * k, 1.6f * k), At(0.9f * k, 4.2f * k), At(0.2f * k, 7.2f * k), At(-1.9f * k, 9.6f * k), At(-3.4f * k, 10.6f * k) }, 0.55f);
                kit.Use("shell").Tube(path, q => Mathf.Lerp(1.5f, 0.12f, Mathf.Pow(q, 1.15f)) * k * (1f + 0.07f * Mathf.Sin(q * 60f)), 14, (u, v) => (v < 0.45f ? Color.Lerp(deep, violet, v / 0.45f) : Color.Lerp(violet, pale, (v - 0.45f) / 0.5f)) * (Mathf.Sin(v * 60f) > 0f ? 1f : 0.88f));
                kit.Use("paint").Tint("F2C14E").Ring(path[path.Count / 4], 1.42f * k, 0.15f * k, V(0, yaw, 0), 22, 7);
            }
            // 뿔 사이를 잇는 낮은 조개 담
            const int wall = 40;
            for (int i = 0; i < wall; i++)
            {
                float turn = Mathf.Lerp(0.02f, ArenaOpen - 0.02f, (i + 0.5f) / wall), yaw = Yaw_(turn);
                kit.Within(Out(turn) * (ArenaRim + 0.5f) + V(0, -0.5f, 0), yaw, () => kit.Use("shell").Tint(i % 3 == 0 ? "C9A9EC" : i % 3 == 1 ? "F2D9E6" : "A98BDC").Extrude(V(0, 0, -0.45f), Kit.ArchLine(3.7f, 2.9f + 0.5f * (i % 2), 9), 0.9f, default, 0.2f, true));
            }
            // 수정 화로
            for (int i = 0; i < 8; i++)
            {
                float turn = Mathf.Lerp(0.05f, ArenaOpen - 0.05f, i / 7f);
                var o = Out(turn) * 21.4f;
                kit.Use("stone").Tint("5E4B86").Lathe(o, 14, new[] { Kit.P(0, 0), Kit.P(1.05f, 0), Kit.P(0.8f, 0.4f), Kit.P(0.5f, 1.1f), Kit.P(1.1f, 1.7f), Kit.P(0.95f, 1.8f), Kit.P(0, 1.6f) });
                for (int s = 0; s < 3; s++) kit.Use(s == 1 ? "bright#C48CFF" : "glow#B98CFF").Spire(o + V((s - 1) * 0.36f, 1.4f, 0.1f * (s % 2)), 0.34f, s == 1 ? 2.3f : 1.4f, 6, i * 3 + s, "FFFFFF", "FFFFFF", 0.1f, V(0, i * 40f, (1 - s) * 16f), new[] { 0.7f, 1f, 0.8f, 0f });
                Lamp(t, o + V(0, 3.2f, 0), Big.Hex("B98CFF"), 13f, 7f);
            }
            kit.Put("Summit Ring", t, false);
            for (int i = 0; i < 34; i++) { float turn = Mathf.Lerp(0f, ArenaOpen, (i + 0.5f) / 34f); Box(t, Out(turn) * (ArenaRim + 0.7f) + V(0, 4f, 0), V(4.6f, 11f, 1.8f), Yaw_(turn)); }
            Decal(t, V(0, 0.1f, 0), 41f, Big.Glow("Circle_B98CFF", 3, 1.1f, Kit.Hex("B98CFF"), 0.75f)).name = "Circle";
            Sparks(t, V(0, 4f, 0), V(46, 7, 46), Kit.Hex("D3B0FF"), 26f, 0.32f, 0.7f, 7f);
            Smoke(t, V(0, 6f, 0), 26f, Kit.Hex("9C86C8").Alpha(0.16f), 1.6f, 1.2f, V(44, 4, 44), 10f);
        }

        static void Gate(Transform arena)
        {
            var at = V(P(256, 1072).x, 32f, P(256, 1072).y);
            var gate = manager.gate;
            gate.position = at + V(0, 4f, 0);
            gate.rotation = Quaternion.identity;
            foreach (var old in gate.Cast<Transform>().ToArray()) Object.DestroyImmediate(old.gameObject);
            gate.GetComponent<BoxCollider>().size = V(12.5f, 12f, 1.4f);
            manager.gateLabel.transform.position = at + V(0, 15.4f, -3f);
            // 열리면 땅속으로 내려가는 보랏빛 소용돌이
            Kit seal = new Kit();
            seal.Use("plain").Tint("3A2170").Extrude(V(0, 1.4f, -0.12f), Kit.Disc(5.3f, 44, 1.16f), 0.24f, default, 0.08f, true);
            seal.Use("glow#9B5CFF").Surface(56, 8, (u, v) => { float a = u * Mathf.PI * 2f, b = v * Mathf.PI * 2f, r = 5.5f + Mathf.Cos(b) * 0.4f; return V(Mathf.Cos(a) * r, 1.4f + Mathf.Sin(a) * r * 1.16f, Mathf.Sin(b) * 0.5f); }, null, true, true);
            seal.Put("Gate Seal", Group("Seal", gate));
            foreach (int s in new[] { -1, 1 })
            {
                var swirl = Decal(gate, V(0, 1.4f, 0.32f * s), 10.4f, Big.Glow("GateSwirl", 3, 1.6f, Kit.Hex("C99BFF"), 0.95f));
                swirl.localRotation = Quaternion.Euler(0, s > 0 ? 180f : 0f, 0); swirl.localScale = V(10.4f, 12f, 1f);
                var core = Decal(gate, V(0, 1.4f, 0.36f * s), 5f, Big.Glow("GateCore", 0, 1.5f, Kit.Hex("F3E2FF"), 0.85f));
                core.localRotation = swirl.localRotation; core.localScale = V(4.4f, 6.4f, 1f);
            }
            Lamp(gate, V(0, 1.4f, -2.6f), Big.Hex("B06CFF"), 20f, 12f);

            var t = Group("소라산 관문", places, at);
            var kit = new Kit();
            var gems = new[] { ("E8A23C", "FF5A2E"), ("5FE0A8", "3FA9FF") };
            foreach (int s in new[] { -1, 1 })
                kit.Within(V(8.1f * s, 0, 0), 0f, () =>
                {
                    kit.Use("stone").Tint("4E4168").Box(V(0, 0.2f, 0), V(5f, 2.4f, 4.4f), default, 0.18f).Tint("5D4E7A").Box(V(0, 6.6f, 0), V(3.9f, 11.4f, 3.4f), default, 0.2f, 0.82f).Tint("6C5B8C").Box(V(0, 4f, 0), V(4.2f, 0.7f, 3.7f), default, 0.12f).Box(V(0, 9.4f, 0), V(3.8f, 0.7f, 3.3f), default, 0.12f);
                    kit.Tint("8475A6").Box(V(0, 12.7f, 0), V(4.4f, 1f, 3.9f), default, 0.16f);
                    kit.Use("paint").Tint("F4F9FF").Box(V(0, 13.4f, 0), V(4.7f, 0.6f, 4.2f), default, 0.24f).Ball(V(0.2f * s, 13.6f, 0), V(2f, 0.7f, 1.7f), default, 18, 9);
                    kit.Use("shell").Conch(V(0, 14f, 0), 1.5f, 3f, 2.8f, "B79BE8", "FFF0E8", default, 0.3f, 0.8f, 28, 32);
                    var pair = s < 0 ? gems[0] : gems[1];
                    foreach (var (y, hex) in new[] { (7.6f, pair.Item1), (5.5f, pair.Item2) })
                        foreach (int f in new[] { -1, 1 })
                        {
                            float z = (1.7f - (y - 0.9f) * 0.026f) * f;
                            kit.Use("paint").Tint("F2C14E").Ring(V(0, y, z), 0.72f, 0.16f, V(90, 0, 0), 24, 8);
                            kit.Use("bright#" + hex).Ball(V(0, y, z), V(0.62f, 0.62f, 0.34f), default, 18, 10);
                        }
                });
            // 머릿돌
            kit.Use("stone").Tint("5D4E7A").Tube(Enumerable.Range(0, 21).Select(i => { float a = Mathf.PI * i / 20f; return V(Mathf.Cos(a) * 7.6f, 10.4f + Mathf.Sin(a) * 3.6f, 0); }).ToArray(), q => 0.95f, 10, (u, v) => Kit.Hex(Mathf.FloorToInt(v * 15f) % 2 == 0 ? "6C5B8C" : "5A4B76"));
            kit.Use("paint").Tint("F4F9FF").Tube(Enumerable.Range(3, 15).Select(i => { float a = Mathf.PI * i / 20f; return V(Mathf.Cos(a) * 7.8f, 11.2f + Mathf.Sin(a) * 3.7f, 0); }).ToArray(), q => 0.62f * Mathf.Sqrt(Mathf.Sin(Mathf.PI * Mathf.Clamp(q, 0.02f, 0.98f))), 9);
            kit.Within(V(0, 14.4f, -0.95f), 180f, () => SpiralIcon(kit, "F2C14E", 1.15f, 2.6f));
            // 양옆 성벽: 소라산 벼랑까지 이어 샛길을 막는다
            foreach (var line in new[] { new[] { (248.6f, 1072f), (241f, 1070.4f), (236.6f, 1064f), (236f, 1051f) }, new[] { (263.4f, 1072f), (275f, 1071f), (287f, 1064.6f), (296f, 1054f), (298f, 1045f) } })
            {
                var path = Smooth(line.Select(q => G(q.Item1, q.Item2) - at).ToArray(), 2.05f);
                for (int i = 0; i + 1 < path.Count; i++)
                {
                    Vector3 a = path[i], b = path[i + 1], m = (a + b) / 2f; float yaw = Toward(a, b), high = 5f + 0.5f * (i % 2) + (i % 5 == 4 ? 1.7f : 0f), low = Mathf.Min(a.y, b.y), wide = i % 5 == 4 ? 3f : 2.2f;
                    kit.Use("stone").Tint(i % 3 == 0 ? "6C5B8C" : i % 3 == 1 ? "5D4E7A" : "655585").Box(V(m.x, low + high / 2f - 1f, m.z), V(wide, high + 2f, 2.12f), V(0, yaw, 0), 0.14f, 0.9f, 1f);
                    kit.Use("paint").Tint("F4F9FF").Box(V(m.x, low + high + 0.12f, m.z), V(wide * 1.02f, 0.5f, 2.2f), V(0, yaw, 0), 0.18f);
                }
            }
            kit.Put("Mountain Gate", t, true);
        }

        // 나선길 바깥 가장자리의 등불
        static void SpiralLamps()
        {
            var c = P(250, 1000);
            var lamp = Kit.Model("Spiral Lamp", kit =>
            {
                kit.Use("stone").Tint("8475A6").Lathe(V(0, -0.4f, 0), 14, new[] { Kit.P(0, 0), Kit.P(0.62f, 0), Kit.P(0.5f, 0.7f), Kit.P(0.24f, 1.1f), Kit.P(0.2f, 2.3f), Kit.P(0.5f, 2.6f), Kit.P(0.44f, 2.72f), Kit.P(0, 2.66f) });
                kit.Use("bright#FFC94A").Conch(V(0, 2.3f, 0), 0.46f, 0.95f, 2.6f, "FFFFFF", "FFFFFF", default, 0.3f, 0.8f, 20, 22);
                kit.Use("paint").Tint("F4F9FF").Ball(V(0, 0.05f, 0), V(0.72f, 0.2f, 0.72f), default, 12, 6);
            }, false, t => Lamp(t, V(0, 3f, 0), Big.Hex("FFC860"), 12f, 6f));
            for (float s = 0.12f; s < 2.8f; s += 0.17f)
            {
                float a = s * Mathf.PI * 2f;
                Vector2 At(float shift) { float r = SpiralRadius(s) - 2.1f + shift; return new Vector2(c.x + Mathf.Sin(a) * r, c.y - Mathf.Cos(a) * r); }
                // 벼랑 끝에 걸치지 않게 평평한 쪽으로 옮긴다
                var p = At(0f);
                for (int k = 1; k < 16 && WorldLayout.Height(p.x, p.y) - WorldLayout.Lowest(p, 0.8f) > 0.3f; k++) p = At((k % 2 == 0 ? -0.35f : 0.35f) * (k + 1) / 2);
                Set(lamp, places, WorldLayout.OnGround(p), 1f, a * Mathf.Rad2Deg);
            }
        }
    }
}
