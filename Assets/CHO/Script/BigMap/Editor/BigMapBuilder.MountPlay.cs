using System.Linq;
using UnityEngine;
using static TinyWorld.TinyWorldAssets;

namespace TinyWorld
{
    // 소라산에서 할 일: 추위, 나선길 밧줄, 관문 등불, 층마다 다른 달팽이, 탐험대의 기록
    static partial class BigMapBuilder
    {
        static void MountPlay(Transform mount)
        {
            var cold = Group("추위", mount).gameObject.AddComponent<Cold>();
            cold.fires = WorldLayout.Places.Where(p => p.kind == "camp").Select(p => Group("모닥불", cold.transform, On(p.position.x, p.position.y))).ToArray();
            foreach (var fire in cold.fires)
            {
                // 멀리서도 보이는 따뜻한 자리
                Lamp(fire, V(0, 2.4f, 0), Big.Hex("FF9A3C"), 18f, 9f);
                Sparks(fire, V(0, 1.4f, 0), V(1.6f, 0.6f, 1.6f), Palette.Fire, 12f, 0.18f, 2.2f, 3f);
                Decal(fire, V(0, 0.12f, 0), 16f, Big.Glow("Circle_FFB25A", 3, 1f, Kit.Hex("FFB25A"), 0.45f)).name = "Warm";
            }
            Rope(mount, "나선길 밧줄 1", 1f);
            Rope(mount, "나선길 밧줄 2", 2f);
            Lamps(mount);
            SpiralSnails(mount);
            LastNote(mount);
        }

        static void Rope(Transform mount, string key, float s)
        {
            var c = P(250, 1000);
            float r = SpiralRadius(s), high = SpiralTop(s), low = high - 20f;
            // 원점은 벼랑 끝의 위쪽. +z가 산 바깥이다
            var t = Group(key, mount, V(c.x, high, c.y - r), V(0, 180f, 0));
            const float hang = 5.6f;
            var rope = t.gameObject.AddComponent<ClimbRope>();
            rope.key = key;
            Set(Kit.Model("Rope Crane", kit =>
            {
                kit.Use("paint").Block(V(0, 0.05f, -1.6f), V(2.1f, 1f, 2.1f), "8475A6", 3, default, 0.32f, 0.05f, 40, 22).Block(V(0, 0.62f, -1.6f), V(1.5f, 0.36f, 1.5f), "9A8ABC", 5, V(0, 8f, 0), 0.34f, 0.04f, 36, 16);
                // 나무 기둥과 쇠 띠, 매듭
                float Grain(float q, float r) => r * (1f + 0.035f * Mathf.Sin(q * 31f) + 0.025f * Mathf.Sin(q * 77f));
                kit.Use("wood").Tint("8D6244").Tube(Smooth(new[] { V(0, 0.5f, -1.6f), V(0.03f, 2.4f, -1.52f), V(0, 4.55f, -1.4f) }, 0.16f), q => Grain(q, 0.26f - 0.04f * q), 22);
                kit.Tint("A5764B").Tube(Smooth(new[] { V(0, 3.96f, -2.9f), V(0, 4.12f, 0.6f), V(0, 4.32f, hang + 0.35f) }, 0.2f), q => Grain(q, 0.21f - 0.05f * q), 20).Tint("8D6244").Tube(Smooth(new[] { V(0, 1.6f, -1.45f), V(0, 2.9f, 0.1f), V(0, 4.05f, 1.7f) }, 0.16f), q => Grain(q, 0.13f), 16);
                kit.Use("paint").Tint("4A5068"); foreach (float y in new[] { 0.95f, 2.5f }) kit.Ring(V(0, y, -1.57f), 0.265f, 0.04f, default, 32, 8, 2.2f);
                kit.Tint("4A5068").Ring(V(0, 3.97f, -2.8f), 0.215f, 0.035f, V(90, 0, 0), 30, 8, 2.2f).Ring(V(0, 4.3f, hang + 0.2f), 0.17f, 0.035f, V(90, 0, 0), 30, 8, 2f);
                kit.Tint("E3C58F"); for (int i = 0; i < 6; i++) kit.Ring(V(0, 3.86f + i * 0.085f, -1.42f), 0.28f, 0.042f, V(i % 2 == 0 ? 12f : -12f, 0, 6f), 30, 8);
                for (int i = 0; i < 4; i++) kit.Ring(V(0, 4.08f + i * 0.02f, 1.48f + i * 0.09f), 0.24f, 0.038f, V(84f, 0, 0), 28, 8);
                // 도르래
                kit.Tint("C79A68").Lathe(V(-0.09f, 4.02f, hang), 36, new[] { Kit.P(0, 0), Kit.P(0.3f, 0), Kit.P(0.32f, 0.03f), Kit.P(0.24f, 0.07f), Kit.P(0.24f, 0.11f), Kit.P(0.32f, 0.15f), Kit.P(0.3f, 0.18f), Kit.P(0, 0.18f) }, null, V(0, 0, -90f)).Tint("F2C14E").Ball(V(0.12f, 4.02f, hang), V(0.05f, 0.09f, 0.09f), default, 18, 10).Ball(V(-0.12f, 4.02f, hang), V(0.05f, 0.09f, 0.09f), default, 18, 10);
                // 쌓인 눈과 매달린 등
                kit.Tint("F7FBFF").Ball(V(0.1f, 0.78f, -1.65f), V(0.72f, 0.14f, 0.7f), default, 28, 10).Ball(V(0, 4.62f, -1.4f), V(0.24f, 0.1f, 0.24f), default, 20, 8).Ball(V(0, 4.36f, 0.4f), V(0.16f, 0.07f, 0.9f), V(-3f, 0, 0), 18, 8);
                foreach (int s_ in new[] { -1, 1 })
                {
                    var at = V(0.62f * s_, 3.1f, -1.44f);
                    kit.Tint("4A5068").Tube(Smooth(new[] { V(0.2f * s_, 3.5f, -1.45f), V(0.5f * s_, 3.68f, -1.44f), V(0.62f * s_, 3.5f, -1.44f) }, 0.05f), q => 0.03f, 10).Lathe(at + V(0, 0.2f, 0), 24, new[] { Kit.P(0, 0), Kit.P(0.2f, 0), Kit.P(0.17f, 0.07f), Kit.P(0.05f, 0.19f), Kit.P(0, 0.2f) }).Drum(at - V(0, 0.26f, 0), 0.17f, 0.06f, 24, 0.02f);
                    kit.Use("bright#FFC94A").Ball(at, V(0.13f, 0.2f, 0.13f), default, 20, 14).Use("paint");
                }
            }, true, q => Lamp(q, V(0, 3f, -0.6f), Big.Hex("FFC860"), 10f, 6f)), t, Vector3.zero);
            rope.coil = Set(Kit.Model("Rope Coil", kit =>
            {
                // 한 줄로 감아 올린 밧줄. 끝은 도르래 쪽으로 늘어진다
                var loop = Enumerable.Range(0, 200).Select(i => { float q = i / 199f, a = q * Mathf.PI * 2f * 5.5f, r = 0.66f - 0.05f * Mathf.Sin(q * 19f); return V(Mathf.Cos(a) * r, 0.1f + q * 0.95f, Mathf.Sin(a) * r); }).ToList();
                var free = Smooth(new[] { loop[loop.Count - 1], V(-0.5f, 1.35f, 0.35f), V(0.2f, 1.7f, 0.5f), V(1.1f, 2.6f, 0.25f), V(1.55f, 3.9f, 0.05f) }, 0.07f);
                kit.Use("paint").Tube(loop.Concat(free.Skip(1)).ToArray(), q => 0.095f, 12, (u, v) => Kit.Hex("E3C58F") * (0.84f + 0.16f * Mathf.Sin(v * 900f + u * 6.28f)));
            }), t, V(-1.7f, 0.05f, -1.4f)).gameObject;
            float length = 4f + 20f;
            rope.line = Group("Line", t, V(0, 4f, hang));
            Set(Kit.Model("Rope Line", kit =>
            {
                kit.Use("paint").Tube(Enumerable.Range(0, 260).Select(i => { float q = i / 259f; return V(0.05f * Mathf.Sin(q * 9f), -q * (length - 0.6f), 0.05f * Mathf.Cos(q * 7f)); }).ToArray(), q => 0.085f, 12, (u, v) => Kit.Hex("E3C58F") * (0.84f + 0.16f * Mathf.Sin(v * 700f + u * 6.28f)));
                // 딛고 오르는 매듭과 색 천
                for (int i = 1; i < 16; i++)
                {
                    var at = V(0.05f * Mathf.Sin(i / 16f * 9f), -i * (length - 1f) / 16f, 0.05f * Mathf.Cos(i / 16f * 7f));
                    kit.Tint("D9B77E").Ball(at, V(0.18f, 0.15f, 0.18f), default, 20, 12).Ring(at + V(0, 0.05f, 0), 0.15f, 0.05f, V(18f, i * 40f, 0), 26, 8).Ring(at - V(0, 0.05f, 0), 0.15f, 0.05f, V(-18f, i * 40f, 0), 26, 8);
                    if (i % 3 == 0) foreach (int f in new[] { 1, -1 }) kit.Surface(6, 8, (u, v) => at + V(0.12f + u * 0.12f, -v * 0.45f, 0.1f + 0.07f * Mathf.Sin(v * 4f + i) + 0.008f * f), (u, v) => Kit.Hex("E8603C"), false, false, f);
                }
            }), rope.line, Vector3.zero);
            rope.path = new[] { V(0, -19.95f, hang + 0.9f), V(0, -19.3f, hang + 0.7f), V(0, 0.9f, hang + 0.7f), V(0, 1.3f, 2f), V(1.6f, 0.4f, -3.2f) }.Select((p, i) => Group("Path " + i, t, p)).ToArray();
            void End(string name, Vector3 at, bool top) { var end = Group(name, t, at).gameObject.AddComponent<RopeEnd>(); end.rope = rope; end.top = top; end.reach = 3.6f; }
            End("Top", V(0, 0.4f, -2.6f), true);
            End("Bottom", V(0, low - high + 0.3f, hang + 0.8f), false);
        }

        static void Lamps(Transform mount)
        {
            int n = Object.FindFirstObjectByType<GameManager>().guardiansNeeded;
            var t = Group("관문 등불", mount, V(P(256, 1072).x, 32f, P(256, 1072).y));
            var lamps = t.gameObject.AddComponent<GateLamps>();
            var cage = Kit.Model("Gate Lantern", kit =>
            {
                kit.Use("paint").Tint("4A3B70").Rod(V(0, 0.9f, 0), V(0, 2.2f, 0), 0.05f, 0.05f, 6).Tint("F2C14E").Lathe(V(0, 0.55f, 0), 16, new[] { Kit.P(0, 0), Kit.P(0.62f, 0), Kit.P(0.2f, 0.36f), Kit.P(0, 0.4f) }).Drum(V(0, -0.72f, 0), 0.5f, 0.16f, 16, 0.05f);
                for (int i = 0; i < 6; i++) kit.Within(Vector3.zero, i * 60f, () => kit.Rod(V(0, -0.6f, 0.5f), V(0, 0.6f, 0.52f), 0.04f, 0.04f, 6));
                kit.Use("glass").Ball(Vector3.zero, V(0.46f, 0.56f, 0.46f), default, 18, 10);
            });
            var flame = Kit.Model("Gate Lantern Lit", kit => kit.Use("bright#FFC94A").Ball(Vector3.zero, V(0.4f, 0.5f, 0.4f), default, 18, 10), false, q => Lamp(q, V(0, 0, -0.8f), Big.Hex("FFC860"), 10f, 7f));
            // 머릿돌 아래에 나란히 매단다
            lamps.lit = Enumerable.Range(0, n).Select(i =>
            {
                float a = Mathf.PI * (1f - (i + 1f) / (n + 1f));
                var one = Group("등 " + (i + 1), t, V(Mathf.Cos(a) * 6.6f, 8.6f + Mathf.Sin(a) * 2.6f, -1.9f));
                Set(cage, one, Vector3.zero, 1.25f);
                return Set(flame, one, Vector3.zero, 1.25f).gameObject;
            }).ToArray();
        }

        static void SpiralSnails(Transform mount)
        {
            var c = P(250, 1000);
            // 첫 바퀴 바람과 물, 둘째 바퀴 땅, 셋째 바퀴 불
            foreach (var (s, kind, level) in new[] { (0.22f, "Wind", 91), (0.42f, "Water", 91), (0.62f, "Wind", 92), (0.82f, "Water", 93), (1.24f, "Ground", 94), (1.5f, "Fossil", 95), (1.76f, "Ground", 95), (2.2f, "Fire", 96), (2.42f, "Obsidian", 97), (2.62f, "Fire", 98) })
            {
                float a = s * Mathf.PI * 2f, r = (SpiralRadius(s) + SpiralRadius(s + 1f) + 4f) / 2f;
                var at = On(c.x + Mathf.Sin(a) * r, c.y - Mathf.Cos(a) * r, 0.1f);
                var one = Group("나선길 달팽이", mount, at).gameObject.AddComponent<PerchedSnail>();
                one.species = Species(kind);
                one.title = one.species.displayName;
                one.level = level;
                one.rank = Rank.Normal;
                one.respawnSeconds = 180f;
            }
        }

        static void LastNote(Transform mount)
        {
            var t = Group("탐험대의 기록", mount, On(-613.3f, -54.3f), V(0, 160f, 0));
            Set(Kit.Model("Frozen Note", kit =>
            {
                Crate(kit, V(0, 0, 0), 1.1f, 8f, "9A8478");
                kit.Use("paint").Tint("6B4A3A").Box(V(0.02f, 1.17f, 0), V(0.86f, 0.1f, 0.62f), V(0, 12f, 0), 0.03f).Tint("F7EFDA").Box(V(0.02f, 1.24f, 0), V(0.78f, 0.06f, 0.54f), V(0, 12f, 0), 0.02f);
                for (int i = 0; i < 5; i++) kit.Tint("8A7A68").Box(V(0.02f + 0.2f * (i % 2 == 0 ? 1 : -1), 1.275f, -0.16f + i * 0.08f), V(0.26f, 0.006f, 0.02f), V(0, 12f, 0), 0.002f);
                FrozenShards(kit, 0.85f, 8, 5, 0.62f);
                kit.Use("paint").Tint("F7FBFF").Ball(V(0, 0, 0), V(1.25f, 0.13f, 1.15f), default, 32, 10);
                // 아직 꺼지지 않은 등
                kit.Use("paint").Tint("4A5A7A").Drum(V(-0.95f, 0, 0.55f), 0.26f, 0.12f, 12, 0.03f).Drum(V(-0.95f, 0.66f, 0.55f), 0.24f, 0.14f, 12, 0.04f).Use("bright#FFC94A").Ball(V(-0.95f, 0.4f, 0.55f), V(0.18f, 0.25f, 0.18f), default, 12, 8);
            }, true, q => Lamp(q, V(-0.95f, 0.8f, 0.7f), Big.Hex("FFC860"), 8f, 5f)), t, Vector3.zero);
            var note = Group("Read", t, V(0, 0.6f, 0.6f)).gameObject.AddComponent<FrozenNote>();
            note.reach = 3f;
            note.title = "탐험대의 마지막 기록";
            note.pages = new[]
            {
                "이레째 눈보라다. 불 달팽이 덕분에 버텼는데, 어젯밤 그 아이가 지쳐 잠들자마자 추위가 몰려왔다. 다리가 말을 듣지 않는다.",
                "나선길은 세 바퀴다. 바퀴마다 다른 달팽이가 길을 지킨다. 처음은 바람과 물, 다음은 땅, 마지막은 불이었다.",
                "첫 바퀴와 둘째 바퀴 끝에 밧줄을 감아 두고 왔다. 미처 내리지 못했다. 다음에 오르는 이가 풀어 주면 좋겠다. 우리는 여기서 조금만 쉬었다 가겠다."
            };
        }
    }
}
