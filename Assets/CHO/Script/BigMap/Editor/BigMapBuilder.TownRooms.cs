using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
using static TinyWorld.TinyWorldAssets;

namespace TinyWorld
{
    // 조개 도시, 등불마을, 화덕마을에서 할 일이 있는 집의 안. 문으로 들어가면 주인 달팽이가 안에서 맞는다.
    // 바깥은 마을마다, 가구는 하는 일마다 다르게 만든다
    static partial class BigMapBuilder
    {
        // 버섯마을 집, 세 마을의 집 안, 마을에 놓인 문과 주민만 다시 만든다. 다른 지역의 할 일은 그대로 둔다
        [MenuItem("TinyWorld/마을 네 곳 다시 만들기")]
        static void VillagesOnly()
        {
            Big.Begin();
            WorldLayout.Load(AssetDatabase.LoadAssetAtPath<TextAsset>(Big.Assets + "/BigWorldMap.bytes"));
            DressHomes();
            PaperPost();
            string path = Big.Assets + "/Prefabs/Map Content.prefab";
            var content = PrefabUtility.LoadPrefabContents(path).transform;
            Transform Region(string name) => content.Find(name) ?? Group(name, content);
            void Clear(Transform region, params string[] names) { foreach (var old in region.Cast<Transform>().Where(c => names.Contains(c.name)).ToArray()) UnityEngine.Object.DestroyImmediate(old.gameObject); }

            var meadow = Region("이슬 초원");
            Clear(meadow, "버섯마을");
            MeadowPlay(meadow);
            var sea = Region("거울 바다");
            Clear(sea, "조개 도시");
            SeaTown(sea);
            var swamp = Region("안개 늪");
            Clear(swamp, "등불마을", "강가 나루", "늪 등불");
            LanternTown(swamp);
            HeldLantern(swamp);
            var fire = Region("잿불 분지");
            Clear(fire, "화덕마을");
            FireTown(fire);

            PrefabUtility.SaveAsPrefabAsset(content.gameObject, path);
            PrefabUtility.UnloadPrefabContents(content.gameObject);
            AssetDatabase.SaveAssets();
        }

        // 집 앞에 문을 단다. step은 집 기준으로 문 앞 자리다
        static HouseDoor Enter(Transform house, GameObject room, Vector3 step, float reach = 3.2f)
        {
            var door = Spot<HouseDoor>(Group("Door", house), house.name, step, reach);
            door.room = room.GetComponent<HouseRoom>();
            return door;
        }

        // 방 안에서 주인과 이야기하는 자리. 지도에는 바깥 문만 표시한다
        static T Inside<T>(Transform t, string title, Vector3 step, float reach = 3f) where T : TownPlace => Spot<T>(Group(title, t), title, step, reach, false);

        static GameObject Mood(GameObject made, string light, float brightness, string above, string around, string below)
        {
            var room = made.GetComponent<HouseRoom>();
            room.light_ = Kit.Hex(light);
            room.brightness = brightness;
            room.above = Kit.Hex(above);
            room.around = Kit.Hex(around);
            room.below = Kit.Hex(below);
            EditorUtility.SetDirty(made);
            return made;
        }

        // ---------- 마을마다 다른 벽과 지붕 ----------

        // 가운데에서 퍼지는 바닥 조각. 조각마다 가장자리가 둥글게 내려간다
        static void TileFloor(Kit kit, string skin, string bed, params string[] tones)
        {
            kit.Use("stone").Tint(bed).Drum(V(0, -0.38f, 0), RoomR + 0.2f, 0.33f, 72, 0.02f);
            kit.Use(skin).Tint(tones[0]).Drum(V(0, -0.05f, 0), 0.5f, 0.06f, 40, 0.02f);
            for (int ring = 0; ring < 6; ring++)
            {
                float near = 0.54f + ring * 0.99f, far = near + 0.95f, gap = 0.02f / (near + 0.5f);
                int n = 7 + ring * 6;
                for (int i = 0; i < n; i++)
                {
                    float from = (i + ring % 2 * 0.5f) / n, to = from + 1f / n;
                    kit.Use(skin).Tint(tones[(i * 3 + ring * 5 + i * i % 7) % tones.Length]).Surface(6, 5, (u, v) =>
                    {
                        float a = Mathf.Lerp(from + gap, to - gap, u) * Mathf.PI * 2f, r = Mathf.Lerp(near, far, v);
                        float edge = Mathf.Max(Mathf.Abs(u * 2f - 1f), Mathf.Abs(v * 2f - 1f));
                        return V(Mathf.Sin(a) * r, 0.012f - 0.06f * Mathf.Pow(edge, 16f), Mathf.Cos(a) * r);
                    }, null, false, false, 1);
                }
            }
        }

        static Vector3 OnDome(float u, float v, float shrink = 0f)
        {
            float a = u * Mathf.PI * 2f, b = v * Mathf.PI / 2f, r = (RoomR - shrink) * Mathf.Cos(b);
            return V(Mathf.Sin(a) * r, RoomH + (2.6f - shrink) * Mathf.Sin(b), Mathf.Cos(a) * r);
        }

        static void Mat_(Kit kit, string tone, string pale)
        {
            for (int i = 0; i < 3; i++) kit.Use("paint").Tint(i == 1 ? pale : tone).Box(V(0, 0.02f + i * 0.01f, RoomR - 1.15f), V(1.9f - i * 0.28f, 0.05f, 1f - i * 0.28f), default, 0.02f);
        }

        // 조개 도시: 골이 진 껍데기 벽과 위로 감겨 올라가는 소용돌이 천장
        static void SeaShell(Kit kit, string tone, string pale)
        {
            TileFloor(kit, "shell", "D8C7A2", "FFF3DE", "F6E3C6", "FBEBDD", "EFD9BE");
            Color deep = Kit.Hex(tone), soft = Kit.Hex(pale);
            kit.Use("shell").Surface(168, 12, (u, v) => { float a = u * Mathf.PI * 2f, r = RoomR + 0.06f * Mathf.Cos(a * 28f); return V(Mathf.Sin(a) * r, v * (RoomH + 0.1f), Mathf.Cos(a) * r); },
                (u, v) => Color.Lerp(deep, soft, 0.25f + v * 0.95f) * (0.96f + 0.05f * Mathf.Cos(u * Mathf.PI * 56f)), true, false, 1);
            kit.Surface(168, 40, (u, v) => { float coil = 0.5f + 0.5f * Mathf.Cos((v * 4f - u) * Mathf.PI * 2f); return OnDome(u, v, 0.2f * coil); },
                (u, v) => Color.Lerp(soft, deep, Mathf.Pow(0.5f + 0.5f * Mathf.Cos((v * 4f - u) * Mathf.PI * 2f + 2.4f), 3f) * 0.8f), true, false, 1);
            kit.Use("paint").Tint("E9C46A").Ring(V(0, RoomH, 0), RoomR - 0.06f, 0.14f, default, 96, 12).Ring(V(0, 0.08f, 0), RoomR - 0.1f, 0.1f, default, 96, 10);
            for (int i = 0; i < 48; i++) kit.Use("shell").Tint(i % 4 == 0 ? pale : "FFFBF6").Ball(Quaternion.Euler(0, i * 7.5f, 0) * V(0, RoomH - 0.03f, RoomR - 0.24f), i % 4 == 0 ? 0.13f : 0.09f, 16, 10);
            foreach (float a in new[] { 64f, 118f, -64f, -118f }) Around(kit, a, RoomR - 0.02f, () =>
            {
                kit.Use("glow#8FDCFF").Extrude(V(0, 2.42f, -0.1f), Kit.Disc(0.64f, 40), 0.12f, default, 0.01f);
                kit.Use("paint").Tint("E9C46A").Ring(V(0, 2.42f, 0.03f), 0.64f, 0.1f, V(90, 0, 0), 48, 12);
                for (int i = 0; i < 8; i++) kit.Use("shell").Tint("FFFBF6").Ball(V(Mathf.Cos(i * Mathf.PI / 4f) * 0.64f, 2.42f + Mathf.Sin(i * Mathf.PI / 4f) * 0.64f, 0.12f), 0.055f, 14, 9);
                // 창밖의 해초와 물방울
                foreach (float x in new[] { -0.3f, -0.08f, 0.22f }) kit.Use("paint").Tint("2F8F7A").Tube(Enumerable.Range(0, 11).Select(k => V(x + 0.05f * Mathf.Sin(k * 0.8f + x * 9f), 1.9f + k * (0.06f + 0.02f * Mathf.Abs(x)), 0.03f)).ToArray(), q => 0.035f * (1f - q) + 0.008f, 8);
                foreach (var (x, y, r) in new[] { (0.34f, 2.62f, 0.05f), (0.28f, 2.78f, 0.035f), (-0.2f, 2.8f, 0.04f) }) kit.Use("glow#F4FDFF").Ball(V(x, y, 0.03f), V(r, r, 0.02f), default, 14, 8);
            });
            // 가운데 매달린 큰 진주와 해파리 등
            kit.Use("paint").Tint("E9C46A").Rod(V(0, 5.95f, 0), V(0, 4.75f, 0), 0.03f, 0.03f, 12);
            for (int i = 0; i < 5; i++) kit.Within(V(0, 4.32f, 0), V(0, i * 72f, 0), Vector3.one, () => kit.Use("paint").Tint("E9C46A").Tube(new[] { V(0, 0.46f, 0.05f), V(0, 0.36f, 0.34f), V(0, 0.02f, 0.47f), V(0, -0.24f, 0.4f) }, q => 0.04f - 0.02f * q, 12));
            kit.Use("glow#FFF1DC").Ball(V(0, 4.32f, 0), 0.42f, 40, 26);
            string[] jelly = { "FFC2DC", "BFE8FF", "D9C8FF", "FFE0B0", "C4F5DE" };
            for (int i = 0; i < 5; i++) Jelly(kit, Quaternion.Euler(0, i * 72f + 20f, 0) * V(0, 0, 2.6f) + V(0, 3.95f - 0.22f * (i % 3), 0), 0.24f, jelly[i], i);
            kit.Within(V(0, 0, RoomR + 0.06f), 180f, () =>
            {
                Door(kit, Vector3.zero, 1.8f, 2.8f, "5FAFC0", "E9D2A4");
                kit.Use("shell").Tint(tone).Tube(Kit.ArchLine(2.5f, 3.2f, 24).Skip(1).Append(new Vector2(-1.25f, 0f)).Select(p => V(p.x, p.y, 0.16f)).ToArray(), q => 0.15f, 14);
            });
            Mat_(kit, tone, pale);
        }

        // 해파리 등: 둥근 갓 아래로 하늘거리는 다리
        static void Jelly(Kit kit, Vector3 at, float r, string tone, int seed)
        {
            kit.Use("glow#" + tone).Lathe(at, 32, new[] { Kit.P(0, r * 0.2f), Kit.P(r * 0.7f, r * 0.06f), Kit.P(r * 1.02f, -r * 0.04f), Kit.P(r * 1.05f, r * 0.12f), Kit.P(r * 0.94f, r * 0.5f), Kit.P(r * 0.66f, r * 0.84f), Kit.P(r * 0.3f, r * 0.98f), Kit.P(0, r) });
            for (int i = 0; i < 7; i++)
            {
                var foot = at + Quaternion.Euler(0, i * 360f / 7f, 0) * V(0, 0, r * 0.62f);
                kit.Use("glow#" + tone).Tube(Enumerable.Range(0, 13).Select(k => foot + V(0.045f * Mathf.Sin(k * 0.9f + i + seed), -k * r * (0.13f + 0.03f * (i % 3)), 0.045f * Mathf.Cos(k * 0.8f + i * 2f))).ToArray(), q => r * 0.075f * (1f - q) + 0.004f, 8);
            }
        }

        // 해초 화분. 물속 집의 화분이다
        static void SeaPot(Kit kit, Vector3 at, float s, int seed, string pot = "F3D9C0")
        {
            kit.Use("shell").Tint(pot).Lathe(at, 40, new[] { Kit.P(0, 0), Kit.P(0.28f * s, 0), Kit.P(0.42f * s, 0.22f * s), Kit.P(0.4f * s, 0.44f * s), Kit.P(0.46f * s, 0.52f * s), Kit.P(0.38f * s, 0.54f * s), Kit.P(0, 0.48f * s) }, (u, v) => Kit.Hex(pot) * (0.93f + 0.07f * Mathf.Cos(u * Mathf.PI * 28f)));
            for (int i = 0; i < 9; i++)
            {
                float yaw = i * 137.5f + seed * 31f, tall = (1.1f + 0.7f * ((i * 5 + seed) % 7) / 6f) * s;
                kit.Within(at + V(0, 0.46f * s, 0) + Quaternion.Euler(0, yaw, 0) * V(0, 0, 0.14f * s), yaw, () => Both(kit.Use("paint"), 6, 22, (u, v) => { float x = (u - 0.5f) * 2f, w = 0.1f * s * Mathf.Sin(Mathf.PI * Mathf.Lerp(0.1f, 1f, v)); return V(x * w + 0.06f * s * Mathf.Sin(v * 7f + i), tall * v, 0.05f * s * Mathf.Sin(v * 9f + i * 2f) + 0.16f * s * v * v + x * x * 0.02f); },
                    (u, v) => Color.Lerp(Kit.Hex("1F6B5A"), Kit.Hex(i % 3 == 0 ? "A8D86A" : "5CC8A0"), v)));
            }
        }

        // 등불마을: 이끼 낀 나무판 벽과 짚을 엮은 고깔 지붕
        static void StiltShell(Kit kit, string tone)
        {
            Planks(kit, "8F7452", "A2855F", "7D6546", "967A56");
            string[] boards = { "C9AC7C", "BC9E6E", "D3B788", "B39466" };
            for (int i = 0; i < 56; i++) kit.Within(Vector3.zero, i * 360f / 56f, () => kit.Use("wood").Tint(boards[(i * 3 + i / 5) % 4], 0.95f + 0.02f * (i * 7 % 5)).Box(V(0, RoomH / 2f, RoomR + 0.02f + 0.02f * (i % 2)), V(0.735f, RoomH + 0.16f, 0.12f), V(0, 0, (i * 5 % 3 - 1) * 0.35f), 0.022f));
            for (int i = 0; i < 12; i++) kit.Within(Quaternion.Euler(0, i * 30f + 15f, 0) * V(0, 0, RoomR - 0.14f), i * 30f + 15f, () =>
            {
                kit.Use("wood").Tint("6B4A32").Tube(new[] { V(0, -0.1f, 0), V(0.03f, 1.2f, 0), V(-0.02f, 2.4f, 0), V(0, RoomH + 0.1f, 0) }, q => 0.18f - 0.03f * q, 22, (u, v) => Kit.Hex("6B4A32") * (0.92f + 0.12f * Mathf.Sin(u * 25f + Mathf.Sin(v * 8f) * 2f)));
                foreach (float y in new[] { 0.92f, 3.05f }) for (int k = 0; k < 4; k++) kit.Use("paint").Tint(k % 2 == 0 ? "DCC48E" : "C9AC70").Ring(V(0, y + k * 0.05f, 0), 0.175f, 0.03f, V(4, 0, 3), 26, 8);
                // 기둥 발치의 이끼
                if (i % 3 != 1) kit.Use("paint").Tint(i % 2 == 0 ? "6FA048" : "5C8C40").Ball(V(0.12f, 0.02f, -0.12f), V(0.3f, 0.09f, 0.24f), default, 24, 10);
            });
            kit.Use("wood").Tint("5E4630").Ring(V(0, RoomH, 0), RoomR - 0.06f, 0.18f, default, 72, 12);
            Arc(kit, 0.09f, RoomR - 0.12f, 0.09f, 10f);
            // 짚 지붕과 서까래
            kit.Use("wood").Surface(180, 10, (u, v) => { float a = u * Mathf.PI * 2f, r = Mathf.Lerp(RoomR + 0.05f, 0.5f, v); return V(Mathf.Sin(a) * r, RoomH + 2.75f * Kit.Pow(v, 0.92f) + 0.03f * Mathf.Sin(u * Mathf.PI * 120f), Mathf.Cos(a) * r); },
                (u, v) => Color.Lerp(Kit.Hex("9A7C46"), Kit.Hex("D9C083"), 0.5f + 0.3f * Mathf.Sin(u * Mathf.PI * 120f) + 0.2f * Mathf.Sin(u * 311f + v * 5f)) * (Mathf.Repeat(v * 5f, 1f) < 0.12f ? 0.84f : 1f), true, false, 1);
            for (int i = 0; i < 16; i++) kit.Within(Vector3.zero, i * 22.5f, () => kit.Use("wood").Tint(i % 2 == 0 ? "7A5A3C" : "6B4A32").Rod(V(0, RoomH, RoomR - 0.18f), V(0, RoomH + 2.58f, 0.5f), 0.11f, 0.075f, 16));
            foreach (var (r, y) in new[] { (4.15f, 0.98f), (2.1f, 1.9f) }) kit.Use("wood").Tint("5E4630").Ring(V(0, RoomH + y, 0), r, 0.07f, default, 72, 10);
            kit.Use("paint").Tint(tone).Ball(V(0, RoomH + 2.5f, 0), V(0.62f, 0.3f, 0.62f), default, 36, 16);
            foreach (float a in new[] { 64f, 118f, -64f, -118f }) Around(kit, a, RoomR - 0.02f, () => RoundWindow(kit, V(0, 2.42f, 0.15f), 0.62f, 0f, "5E4630", "D6EE9C"));
            // 종이 등이 저마다 다른 높이로 매달려 있다
            string[] glow = { "FFC03A", "FF9A4A", "9FE07A", "C99BFF" };
            for (int i = 0; i < 6; i++) Hang(kit, Quaternion.Euler(0, i * 60f + 30f, 0) * V(0, 0, 2.3f) + V(0, 3.75f + 0.24f * (i % 3), 0), glow[i % 4], 0.22f);
            Hang(kit, V(0, 4.15f, 0), "FFC03A", 0.42f);
            kit.Within(V(0, 0, RoomR + 0.06f), 180f, () => Door(kit, Vector3.zero, 1.8f, 2.8f, "7C5236", "4A3122"));
            Mat_(kit, "B59A5E", "D9C38A");
        }

        // 지붕에서 줄로 내려온 종이 등
        static void Hang(Kit kit, Vector3 at, string glow, float r)
        {
            kit.Use("paint").Tint("4A3A2A").Rod(at + V(0, r * 1.8f, 0), V(at.x, RoomH + 2.75f * Kit.Pow(1f - at.magnitude * 0f - V(at.x, 0, at.z).magnitude / RoomR, 0.92f), at.z), 0.014f, 0.014f, 8);
            PaperLamp(kit, at, glow, "5E3C26", r);
        }

        // 화덕마을: 벽돌 벽과 구리 갈비뼈, 벽 아래로 불씨가 흐르는 홈
        static void HearthShell(Kit kit)
        {
            TileFloor(kit, "stone", "3B313A", "75656D", "685860", "7E6C72", "5E5058");
            kit.Use("bright#FF7A2A").Ring(V(0, 0.005f, 0), 5.98f, 0.13f, default, 96, 8, 0.12f);
            foreach (float r in new[] { 5.8f, 6.16f }) kit.Use("stone").Tint("3B313A").Ring(V(0, 0.01f, 0), r, 0.07f, default, 96, 10);
            kit.Use("stone").Surface(96, 4, (u, v) => { float a = u * Mathf.PI * 2f; return V(Mathf.Sin(a) * (RoomR + 0.05f), v * (RoomH + 0.1f), Mathf.Cos(a) * (RoomR + 0.05f)); }, (u, v) => Kit.Hex("4A3E46"), true, false, 1);
            string[] bricks = { "9C837E", "86706F", "A88C80", "766266", "B0755A" };
            for (int row = 0; row < 9; row++) for (int i = 0; i < 44; i++)
            {
                float yaw = (i + row % 2 * 0.5f) * 360f / 44f;
                if (Mathf.Abs(Mathf.DeltaAngle(yaw, 0f)) < 8f && row < 7) continue;
                int pick = (row * 7 + i * 5 + i * row) % 13;
                kit.Within(Vector3.zero, yaw, () => kit.Use("stone").Tint(bricks[pick == 0 ? 4 : pick % 4], 0.94f + 0.02f * (pick % 6)).Box(V(0, 0.2f + row * 0.395f, RoomR + 0.02f), V(0.885f, 0.37f, 0.18f + 0.02f * (pick % 3)), default, 0.045f));
            }
            foreach (float a in new[] { 32f, 148f, -148f, -32f }) kit.Within(Vector3.zero, a, () =>
            {
                kit.Use("stone").Tint("4B3F49").Box(V(0, RoomH / 2f, RoomR - 0.14f), V(0.66f, RoomH, 0.42f), default, 0.08f);
                foreach (float y in new[] { 0.2f, RoomH - 0.2f }) kit.Use("paint").Tint("C77B45").Box(V(0, y, RoomR - 0.18f), V(0.8f, 0.3f, 0.54f), default, 0.07f);
                kit.Use("bright#FFB54A").Ball(V(0, 2.5f, RoomR - 0.36f), V(0.1f, 0.2f, 0.05f), default, 20, 12);
                kit.Use("paint").Tint("C77B45").Ring(V(0, 2.5f, RoomR - 0.36f), 0.17f, 0.035f, V(90, 0, 0), 28, 8);
            });
            kit.Use("stone").Surface(120, 36, (u, v) => OnDome(u, v, Mathf.Repeat(v * 9f, 1f) < 0.1f ? -0.04f : 0f), (u, v) => Color.Lerp(Kit.Hex("8A7072"), Kit.Hex("3A2E36"), v) * (Mathf.Repeat(v * 9f, 1f) < 0.1f ? 0.7f : 0.94f + 0.08f * Mathf.Sin(u * 251f + v * 40f)), true, false, 1);
            for (int i = 0; i < 12; i++) kit.Use("paint").Tint(i % 2 == 0 ? "C77B45" : "B0683A").Tube(Enumerable.Range(0, 15).Select(k => OnDome(i / 12f, k / 14f * 0.93f, 0.08f)).ToArray(), q => 0.1f - 0.03f * q, 14);
            kit.Tint("C77B45").Ring(V(0, RoomH, 0), RoomR - 0.05f, 0.16f, default, 80, 12).Ring(V(0, RoomH + 2.42f, 0), 0.72f, 0.12f, default, 48, 12);
            kit.Use("bright#FF9A4A").Ball(V(0, RoomH + 2.52f, 0), V(0.68f, 0.12f, 0.68f), default, 36, 12);
            // 쇠고리에 얹은 불 그릇
            foreach (float a in new[] { 0f, 120f, 240f }) kit.Use("paint").Tint("3A2C34").Rod(Quaternion.Euler(0, a, 0) * V(0, RoomH + 2.3f, 0.4f), Quaternion.Euler(0, a, 0) * V(0, 4.12f, 1.05f), 0.03f, 0.03f, 10);
            kit.Tint("3A2C34").Ring(V(0, 4.1f, 0), 1.08f, 0.075f, default, 56, 12);
            for (int i = 0; i < 6; i++)
            {
                var at = Quaternion.Euler(0, i * 60f, 0) * V(0, 4.12f, 1.08f);
                kit.Use("paint").Tint("C77B45").Lathe(at, 28, new[] { Kit.P(0, 0), Kit.P(0.1f, 0.01f), Kit.P(0.2f, 0.1f), Kit.P(0.22f, 0.17f), Kit.P(0.17f, 0.17f), Kit.P(0, 0.1f) });
                kit.Fire(at + V(0, 0.12f, 0), 0.24f, i + 3);
            }
            foreach (float a in new[] { 64f, 118f, -64f, -118f }) Around(kit, a, RoomR - 0.02f, () => RoundWindow(kit, V(0, 2.42f, 0.17f), 0.6f, 0f, "3A2A2E", "FFB25A"));
            kit.Within(V(0, 0, RoomR + 0.06f), 180f, () => Door(kit, Vector3.zero, 1.8f, 2.8f, "7A3E2C", "2E262D"));
            Mat_(kit, "8E3A2A", "E0A23A");
        }

        // ---------- 같이 쓰는 가구 ----------

        // 앞을 기둥으로 꾸민 계산대
        static void Counter(Kit kit, float w, string body, string top, string trim)
        {
            kit.Use("wood").Tint(body).Box(V(0, 0.52f, 0), V(w, 1.04f, 0.92f), default, 0.08f).Tint(top).Box(V(0, 1.08f, 0.03f), V(w + 0.32f, 0.13f, 1.2f), default, 0.055f);
            kit.Use("wood").Tint(top).Box(V(0, 0.44f, -1.12f), V(1.5f, 0.86f, 1.15f), default, 0.06f).Tint(body).Box(V(0, 0.18f, -1.12f), V(1.62f, 0.2f, 1.25f), default, 0.05f);
            int n = Mathf.RoundToInt(w / 0.62f);
            for (int i = 0; i <= n; i++)
            {
                float x = Mathf.Lerp(-w / 2f + 0.14f, w / 2f - 0.14f, (float)i / n);
                kit.Use("paint").Tint(trim).Rod(V(x, 0.1f, 0.47f), V(x, 0.98f, 0.47f), 0.05f, 0.05f, 16).Ball(V(x, 0.1f, 0.47f), 0.08f, 18, 12).Ball(V(x, 0.96f, 0.47f), 0.08f, 18, 12);
            }
        }

        // 푸른 종이에 하얀 줄로 그린 설계도
        static void Plan_(Kit kit, Vector3 at, float yaw, Action picture) => kit.Within(at, yaw, () =>
        {
            kit.Use("paint").Tint("3E78B8").Box(Vector3.zero, V(1.05f, 0.014f, 0.72f), default, 0.004f).Tint("E9F4FF");
            foreach (int s in new[] { -1, 1 }) kit.Box(V(0.48f * s, 0.009f, 0), V(0.012f, 0.006f, 0.64f), default, 0f).Box(V(0, 0.009f, 0.32f * s), V(0.97f, 0.006f, 0.012f), default, 0f);
            kit.Within(V(0, 0.012f, 0), V(-90, 0, 0), Vector3.one, picture);
        });

        static void Lines(Kit kit, float thick, params Vector2[] line) => kit.Use("paint").Tint("E9F4FF").Tube(line.Select(p => V(p.x, p.y, 0)).ToArray(), q => thick, 6);

        // 벽에 거는 무기 판. shape는 무기 하나를 원점에 그린다
        static void Rack(Kit kit, float degrees, float y, string board, string trim, int count, float gap, Vector3 lean, float size, Action shape) => Around(kit, degrees, RoomR - 0.2f, () =>
        {
            float w = gap * (count - 1) + 1f;
            foreach (int s in new[] { -1, 1 }) kit.Use("wood").Tint(board).Box(V(0, y + 0.42f * s, 0.06f), V(w, 0.2f, 0.12f), default, 0.04f);
            foreach (int s in new[] { -1, 1 }) kit.Use("paint").Tint(trim).Ball(V(w / 2f * s, y + 0.42f, 0.08f), 0.11f, 20, 14).Ball(V(w / 2f * s, y - 0.42f, 0.08f), 0.11f, 20, 14);
            for (int i = 0; i < count; i++)
            {
                float x = (i - (count - 1) / 2f) * gap;
                foreach (int s in new[] { -1, 1 }) kit.Use("paint").Tint(trim).Tube(new[] { V(x + 0.11f * s, y + 0.4f, 0.1f), V(x + 0.12f * s, y + 0.4f, 0.3f), V(x + 0.12f * s, y + 0.48f, 0.34f) }, q => 0.024f, 10);
                kit.Within(V(x, y, 0.26f), lean, Vector3.one * size, shape);
            }
        });

        // 골이 진 아래 껍데기. 위로 갈수록 벌어진다
        static void Basin(Kit kit, Vector3 at, float rx, float rz, float h, string dark, string pale) => kit.Use("shell").Surface(96, 14, (u, v) =>
        {
            float a = u * Mathf.PI * 2f, r = (0.42f + 0.58f * Mathf.Sin(v * Mathf.PI / 2f)) * (1f + 0.035f * v * Mathf.Cos(a * 16f));
            return at + V(Mathf.Sin(a) * r * rx, h * Mathf.Pow(v, 1.5f), Mathf.Cos(a) * r * rz);
        }, (u, v) => Color.Lerp(Kit.Hex(dark), Kit.Hex(pale), v) * (0.93f + 0.07f * Mathf.Cos(u * Mathf.PI * 32f)), true, false, 1);

        // 자는 달팽이가 누운 조개 침대. 발치가 +z다
        static void ClamBed(Kit kit, Vector3 at, float yaw, string dark, string pale, string shell, string cap, params string[] quilt) => kit.Within(at, yaw, () =>
        {
            Basin(kit, V(0, 0, 0.2f), 1.36f, 1.14f, 0.68f, dark, pale);
            Clam(kit, V(0, 0.14f, 0.02f), 0.74f, 80f, dark, pale, false);
            kit.Use("paint").Tint("FFFDF4").Ball(V(0, 0.62f, 0.2f), V(1.22f, 0.26f, 0.98f), default, 44, 18);
            Pillow(kit, V(0.8f, 0.88f, 0.2f), V(0.66f, 0.3f, 0.86f));
            SleepySnail(kit, V(-0.18f, 0.72f, 0.2f), 90f, 0.44f, shell, "FFFDF4", "F9DDB6", cap);
            Quilt(kit, 4, 4, (u, v) => { float x = Mathf.Lerp(-1.24f, -0.36f, u), z = Mathf.Lerp(-0.62f, 1.02f, v); return V(x, 0.84f + 0.17f * Mathf.Exp(-(z - 0.2f) * (z - 0.2f) * 7f) * Mathf.InverseLerp(-1.3f, -0.6f, x) - 0.16f * Mathf.Pow(Mathf.Abs(v - 0.5f) * 2f, 4f), z); }, quilt);
        });

        static void Towels(Kit kit, Vector3 at, params string[] tones)
        {
            for (int i = 0; i < tones.Length; i++)
            {
                int row = i < 3 ? 0 : 1;
                var c = at + V((i - (row == 0 ? 1f : 3.5f)) * 0.3f, 0.14f + row * 0.24f, 0);
                kit.Use("paint").Tint(tones[i]).Rod(c + V(0, 0, -0.28f), c + V(0, 0, 0.28f), 0.14f, 0.14f, 28).Tint("FFFFFF").Within(c + V(0, 0, 0.285f), 0f, () => SpiralIcon(kit, "FFFFFF", 0.1f, 2f));
            }
        }

        // ---------- 조개 도시의 집 안 ----------

        static GameObject SeaChiefRoom() => Mood(Room("Sea Chief", "B48CF0", kit =>
        {
            Carpet(kit, -2.3f, 4.6f, 2f, 0.035f, "7E57C2");
            // 촌장의 조개 의자. 벌어진 위 껍데기에 왕관이 걸려 있다
            kit.Use("shell").Tint("E6DAF7").Drum(V(0, 0, -4.1f), 2.05f, 0.22f, 72, 0.07f).Tint("CDB6F0").Drum(V(0, 0.2f, -4.1f), 1.7f, 0.2f, 72, 0.07f);
            kit.Use("paint").Tint("E9C46A").Ring(V(0, 0.22f, -4.1f), 1.88f, 0.05f, default, 72, 10);
            Basin(kit, V(0, 0.38f, -3.95f), 1.34f, 1.1f, 0.7f, "9A6FE0", "F4ECFF");
            Clam(kit, V(0, 0.28f, -4.1f), 0.86f, 70f, "9A6FE0", "F4ECFF", false);
            kit.Use("paint").Tint("F9DDEB").Ball(V(0, 1.02f, -3.95f), V(1.2f, 0.27f, 0.95f), default, 48, 20);
            for (int i = 0; i < 9; i++) kit.Tint("E9C46A").Ball(V(Mathf.Sin(i * 0.698f) * 0.6f, 1.27f - 0.05f * (i % 2), -3.95f + Mathf.Cos(i * 0.698f) * 0.5f), 0.045f, 14, 9);
            Crown(kit, V(0, 2.62f, -4.72f), 0.52f, 0.56f);

            // 바다 모형 탁자: 도시 동쪽의 깊은 구멍과 북쪽의 거울 신전
            kit.Within(V(-3.6f, 0, -0.4f), 40f, () =>
            {
                kit.Use("shell").Tint("DCCBF2").Lathe(Vector3.zero, 56, new[] { Kit.P(0, 0), Kit.P(0.82f, 0), Kit.P(0.84f, 0.09f), Kit.P(0.42f, 0.22f), Kit.P(0.32f, 0.6f), Kit.P(0.5f, 0.8f), Kit.P(1.3f, 0.92f), Kit.P(1.36f, 1.03f), Kit.P(1.3f, 1.09f), Kit.P(1.2f, 1.05f), Kit.P(1.16f, 0.98f), Kit.P(0, 0.98f) });
                kit.Use("glow#3F9BD8").Drum(V(0, 0.95f, 0), 1.18f, 0.06f, 56, 0.01f);
                foreach (var (x, z, r) in new[] { (-0.72f, 0.42f, 0.3f), (-0.5f, 0.66f, 0.2f), (0.62f, 0.7f, 0.24f), (-0.86f, -0.3f, 0.2f) }) kit.Use("paint").Ball(V(x, 1f, z), V(r, r * 0.45f, r * 0.8f), default, 30, 14, d => Color.Lerp(Kit.Hex("E9D2A0"), Kit.Hex("7DBB4B"), d.y * 1.6f - 0.2f));
                for (int i = 0; i < 4; i++) kit.Use("shell").Conch(V(-0.24f + 0.15f * (i % 3), 1f, 0.02f + 0.16f * (i % 2)), 0.085f, 0.2f + 0.05f * (i == 1 ? 2 : i % 2), 3f, new[] { "FFA676", "B48CF0", "FFC95E", "FF8CA8" }[i], "FFFDF4", V(0, i * 80f, 0), 0.3f, 0.9f, 20, 24);
                kit.Use("paint").Tint("12305C").Drum(V(0.56f, 1.005f, 0), 0.24f, 0.012f, 48, 0.003f).Use("glow#8FE6FF").Ring(V(0.56f, 1.02f, 0), 0.26f, 0.018f, default, 48, 10);
                for (int i = 0; i < 6; i++) kit.Use("shell").Tint("EAF2FF").Rod(V(0.32f + 0.09f * (i % 3), 1f, -0.72f + 0.2f * (i / 3)), V(0.32f + 0.09f * (i % 3), 1.2f, -0.72f + 0.2f * (i / 3)), 0.02f, 0.018f, 14);
                kit.Tint("BFD4EC").Box(V(0.41f, 1.22f, -0.62f), V(0.32f, 0.04f, 0.32f), default, 0.012f);
                foreach (var (x, z, tone) in new[] { (0.56f, 0f, "E8483C"), (0.41f, -0.62f, "F2B731") }) kit.Use("wood").Tint("7A5238").Rod(V(x, 1.02f, z), V(x, 1.5f, z), 0.012f, 0.012f, 8).Use("paint").Tint(tone).Extrude(V(x, 1.36f, z), new[] { new Vector2(0, 0), new Vector2(0.2f, 0.07f), new Vector2(0, 0.14f) }, 0.012f, default, 0.002f, true);
            });
            // 부탁을 적는 책상
            Around(kit, 84f, RoomR - 1.05f, () =>
            {
                Desk(kit, Vector3.zero, 2.3f, 0.95f, 0.95f, "E3C9A0");
                kit.Within(V(-0.35f, 1.02f, 0.05f), V(0, 12f, 0), Vector3.one * 0.62f, () => ScrollShape(kit));
                kit.Use("shell").Conch(V(0.62f, 1.02f, 0.05f), 0.17f, 0.42f, 3f, "FF9DB6", "FFFDF4", V(0, 40f, 0), 0.3f, 0.9f, 26, 32);
                kit.Use("paint").Tint("FFFDF8").Tube(new[] { V(0.62f, 1.36f, 0.05f), V(0.7f, 1.64f, 0), V(0.86f, 1.9f, -0.02f) }, q => 0.035f * Mathf.Sin(Mathf.PI * Mathf.Lerp(0.12f, 0.95f, q)) + 0.004f, 10);
                foreach (var (x, tone) in new[] { (-0.92f, "7E57C2"), (-0.86f, "4FB7E0") }) kit.Use("paint").Tint(tone).Box(V(x, x < -0.9f ? 1.06f : 1.15f, -0.12f), V(0.36f, 0.09f, 0.48f), V(0, x * 30f, 0), 0.02f);
            });
            Shelf(kit, 146f, 2.2f, 2.5f, 4, (r, c, at) => { if ((r + c) % 3 == 1) kit.Use("shell").Conch(at, 0.13f, 0.34f, 3f, bright[(r * 2 + c) % 8], "FFFDF4", V(0, c * 70f, 0), 0.3f, 0.9f, 22, 26); else Books(kit, r, c, at, 0.34f); });
            Shelf(kit, -146f, 2.2f, 2.5f, 4, (r, c, at) => { if ((r * 2 + c) % 4 == 1) kit.Use("glow#FFF3F6").Ball(at + V(0, 0.15f, 0), 0.14f, 26, 18).Use("paint").Tint("E9C46A").Ring(at + V(0, 0.03f, 0), 0.09f, 0.025f, default, 24, 8); else Books(kit, r + 4, c, at, 0.34f); });
            Around(kit, -84f, RoomR - 0.12f, () => Banner(kit, V(0, 3.3f, 0.1f), 0f, 1.3f, 2.2f, "7E57C2", "FFE08A"));
            foreach (int s in new[] { -1, 1 })
            {
                SeaPot(kit, V(3.5f * s, 0, 4f), 1.05f, 3 + s, "D9C6F2");
                kit.Use("shell").Tint("F3E6DA").Ball(V(2.5f * s, 0.06f, -4.75f), V(0.62f, 0.2f, 0.5f), default, 32, 12);
                Coral(kit, V(2.5f * s, 0.1f, -4.75f), 40f * s, 0f, 2.1f, "FF7F8E", "FFD0B8");
            }
        }, t =>
        {
            Guest(t, "Water", V(0, 1.24f, -3.85f), 0f, 1.05f);
            Inside<SeaChief>(t, "촌장 집", V(0, 0.2f, -1f), 3.1f);
            Box(t, V(0, 0.7f, -4.2f), V(3.7f, 1.4f, 3.2f)); Box(t, V(-3.6f, 0.5f, -0.4f), V(2.1f, 1.1f, 2.1f), 40f);
            Solid(t, 84f, RoomR - 1.05f, 2.4f, 1.1f, 1.1f); foreach (int s in new[] { -1, 1 }) Solid(t, 146f * s, RoomR - 0.5f, 2.3f, 2.5f, 0.7f);
            Lamp(t, V(-3.4f, 1.9f, -0.3f), Big.Hex("8FD8FF"), 4.5f, 4f); Lamp(t, V(0, 2.2f, -2.6f), Big.Hex("FFD9A8"), 6f, 4f);
            Bubbles(t, V(0, 0.4f, 0), V(9f, 0.4f, 9f), 5f);
        }, kit => SeaShell(kit, "B48CF0", "F1E8FF"), "FFEBD6"), "FFF0E2", 0.72f, "6A6488", "5E5A80", "4C4258");

        static void Bubbles(Transform t, Vector3 at, Vector3 area, float rate) => Ambient(t, at, area, Color.white, rate, 0.12f, V(0.08f, 0.7f, 0f), Big.Glow("RoomBubble", 5, 1.2f, Kit.Hex("D8F6FF"), 0.8f), 5f);

        // 구리 테에 둥근 유리를 끼운 물방울 투구. 지름은 size의 두 배쯤이다
        static void Helmet(Kit kit, Vector3 at, float size, float yaw = 0f) => kit.Within(at, V(0, yaw, 0), Vector3.one * size, () =>
        {
            kit.Use("paint").Tint("C9783A").Lathe(Vector3.zero, 44, new[] { Kit.P(0.5f, 0), Kit.P(0.98f, 0), Kit.P(1.02f, 0.08f), Kit.P(0.92f, 0.2f), Kit.P(0.72f, 0.32f), Kit.P(0.66f, 0.42f), Kit.P(0.56f, 0.42f), Kit.P(0.5f, 0) });
            for (int i = 0; i < 10; i++) kit.Tint("F2C14E").Ball(Quaternion.Euler(0, i * 36f, 0) * V(0, 0.13f, 0.95f), 0.06f, 16, 10);
            kit.Use("bubble").Ball(V(0, 0.98f, 0), 0.78f, 40, 26);
            kit.Use("paint").Tint("D98A46").Ring(V(0, 0.98f, 0), 0.79f, 0.045f, V(0, 0, 90f), 52, 12).Ring(V(0, 0.98f, 0.5f), 0.56f, 0.07f, V(90, 0, 0), 44, 12);
            for (int i = 0; i < 6; i++) kit.Tint("F2C14E").Ball(V(Mathf.Cos(i * Mathf.PI / 3f) * 0.56f, 0.98f + Mathf.Sin(i * Mathf.PI / 3f) * 0.56f, 0.57f), 0.05f, 14, 9);
            kit.Tint("C9783A").Drum(V(0, 1.74f, 0), 0.16f, 0.14f, 28, 0.03f).Tint("F2C14E").Ring(V(0, 1.88f, 0), 0.12f, 0.035f, default, 28, 10);
        });

        static void AirBottle(Kit kit, Vector3 at, float s, string tone)
        {
            kit.Use("paint").Tint(tone).Lathe(at, 36, new[] { Kit.P(0, 0), Kit.P(0.24f * s, 0), Kit.P(0.26f * s, 0.06f * s), Kit.P(0.26f * s, 0.88f * s), Kit.P(0.2f * s, 1.02f * s), Kit.P(0.08f * s, 1.1f * s), Kit.P(0.08f * s, 1.2f * s), Kit.P(0, 1.2f * s) });
            kit.Tint("FFF6E2").Ring(at + V(0, 0.24f * s, 0), 0.262f * s, 0.022f * s, default, 36, 8).Ring(at + V(0, 0.72f * s, 0), 0.262f * s, 0.022f * s, default, 36, 8);
            kit.Tint("5B6670").Ring(at + V(0, 1.22f * s, 0), 0.11f * s, 0.028f * s, default, 28, 10);
        }

        static GameObject BreathRoom() => Mood(Room("Breath", "FFA676", kit =>
        {
            Rug(kit, V(0, 0, 1.1f), 2.1f, "E27F44");
            // 물방울을 부는 구리 기계: 가마, 눈금판, 손잡이, 양옆 유리통
            kit.Within(V(0, 0, -4.7f), 0f, () =>
            {
                kit.Use("stone").Tint("C9B79A").Drum(V(0, -0.02f, 0), 1.3f, 0.3f, 56, 0.07f);
                kit.Use("paint").Lathe(V(0, 0.26f, 0), 56, new[] { Kit.P(0, 0), Kit.P(0.84f, 0), Kit.P(1.02f, 0.24f), Kit.P(1.08f, 0.7f), Kit.P(1f, 1.2f), Kit.P(0.72f, 1.62f), Kit.P(0.36f, 1.84f), Kit.P(0.3f, 2.3f), Kit.P(0.46f, 2.5f), Kit.P(0.4f, 2.58f), Kit.P(0, 2.5f) }, (u, v) => Color.Lerp(Kit.Hex("A85E2C"), Kit.Hex("E39A56"), 0.5f + 0.5f * Mathf.Sin(u * Mathf.PI * 2f + 0.9f)));
                foreach (float y in new[] { 0.62f, 1.42f }) { float r = y < 1f ? 1.07f : 1.0f; kit.Tint("F2C14E").Ring(V(0, y + 0.02f, 0), r, 0.05f, default, 60, 10); for (int i = 0; i < 16; i++) kit.Ball(Quaternion.Euler(0, i * 22.5f, 0) * V(0, y + 0.02f, r + 0.04f), 0.045f, 12, 8); }
                kit.Within(V(0, 1.02f, 1.04f), 0f, () =>
                {
                    kit.Use("paint").Tint("FFF8E8").Extrude(V(0, 0, 0), Kit.Disc(0.36f, 44), 0.08f, default, 0.02f).Tint("F2C14E").Ring(V(0, 0, 0.08f), 0.37f, 0.05f, V(90, 0, 0), 44, 12);
                    for (int i = 0; i < 9; i++) { float a = Mathf.Lerp(210f, -30f, i / 8f) * Mathf.Deg2Rad; kit.Tint(i > 6 ? "E8483C" : "4A6A80").Ball(V(Mathf.Cos(a) * 0.27f, Mathf.Sin(a) * 0.27f, 0.09f), 0.025f, 10, 7); }
                    kit.Tint("E8483C").Rod(V(0, 0, 0.1f), V(0.17f, 0.14f, 0.1f), 0.022f, 0.008f, 10).Tint("3A4A56").Ball(V(0, 0, 0.1f), 0.045f, 14, 10);
                });
                foreach (int s in new[] { -1, 1 })
                {
                    // 유리통 안에서 물방울이 줄지어 오른다
                    kit.Within(V(2.05f * s, 0, 0.35f), 0f, () =>
                    {
                        kit.Use("paint").Tint("C9783A").Drum(Vector3.zero, 0.62f, 0.34f, 44, 0.07f).Drum(V(0, 2.3f, 0), 0.62f, 0.3f, 44, 0.07f, 0.4f).Tint("F2C14E").Ring(V(0, 0.36f, 0), 0.55f, 0.05f, default, 44, 10).Ring(V(0, 2.28f, 0), 0.55f, 0.05f, default, 44, 10);
                        for (int i = 0; i < 4; i++) kit.Tint("D98A46").Rod(Quaternion.Euler(0, i * 90f + 45f, 0) * V(0, 0.3f, 0.54f), Quaternion.Euler(0, i * 90f + 45f, 0) * V(0, 2.32f, 0.54f), 0.035f, 0.035f, 14);
                        kit.Use("glow#6FCBEE").Drum(V(0, 0.34f, 0), 0.4f, 1.94f, 40, 0.02f);
                        for (int i = 0; i < 14; i++) kit.Use("glow#F2FCFF").Ball(Quaternion.Euler(0, i * 137f, 0) * V(0, 0.5f + i * 0.125f, 0.4f), 0.05f + 0.03f * (i % 3), 16, 10);
                    });
                    kit.Use("paint").Tint("D98A46").Tube(new[] { V(0.9f * s, 1.5f, 0.1f), V(1.25f * s, 2.1f, 0.15f), V(1.6f * s, 2.95f, 0.3f), V(2.05f * s, 2.95f, 0.35f), V(2.05f * s, 2.5f, 0.35f) }, q => 0.085f, 18);
                }
                kit.Use("bubble").Ball(V(0, 3.2f, 0), 0.52f, 40, 26);
            });
            // 투구를 고치는 작업대
            kit.Within(V(0, 0, -1.9f), 0f, () =>
            {
                Counter(kit, 3.4f, "D8B48C", "F0D9B4", "E9C46A");
                Helmet(kit, V(-1.05f, 1.15f, 0), 0.42f, 18f);
                kit.Use("paint").Tint("8FA3B0").Rod(V(0.1f, 1.18f, 0.26f), V(0.56f, 1.18f, 0.1f), 0.025f, 0.03f, 14).Ring(V(0.63f, 1.18f, 0.075f), 0.06f, 0.025f, default, 22, 8);
                foreach (var (x, z) in new[] { (0.1f, -0.05f), (0.25f, -0.18f), (-0.08f, -0.2f) }) kit.Tint("F2C14E").Ring(V(x, 1.17f, z), 0.045f, 0.018f, default, 20, 8);
                kit.Use("shell").Tint("FFE6D2").Lathe(V(1.15f, 1.14f, 0.02f), 40, new[] { Kit.P(0, 0), Kit.P(0.16f, 0), Kit.P(0.36f, 0.16f), Kit.P(0.38f, 0.22f), Kit.P(0.32f, 0.22f), Kit.P(0, 0.08f) });
                for (int i = 0; i < 7; i++) kit.Use("glow#BDEBFF").Ball(V(1.15f, 1.3f, 0.02f) + Quaternion.Euler(0, i * 60f, 0) * V(0, i == 6 ? 0.09f : 0f, i == 6 ? 0f : 0.17f), 0.095f, 20, 14);
            });
            // 투구와 산소통 선반
            Shelf(kit, 118f, 2.6f, 2.5f, 2, (r, c, at) => { if (r == 1) Helmet(kit, at + V(0, 0.02f, 0.02f), 0.36f, c * 14f - 14f); else AirBottle(kit, at, 0.88f, c % 3 == 0 ? "E8603C" : c % 3 == 1 ? "F2B731" : "3F9BC8"); }, 3);
            Shelf(kit, -118f, 2.6f, 2.5f, 2, (r, c, at) => { if (r == 0) Helmet(kit, at + V(0, 0.02f, 0.02f), 0.36f, 14f - c * 14f); else AirBottle(kit, at, 0.88f, c % 3 == 0 ? "3F9BC8" : c % 3 == 1 ? "E8603C" : "F2B731"); }, 3);
            // 벽에 감아 둔 숨 호스
            foreach (float a in new[] { 88f, -88f }) Around(kit, a, RoomR - 0.2f, () =>
            {
                kit.Use("wood").Tint("8D6244").Rod(V(0, 1.72f, -0.1f), V(0, 1.78f, 0.34f), 0.06f, 0.05f, 16);
                for (int i = 0; i < 4; i++) kit.Use("paint").Tint(i % 2 == 0 ? "3E6C88" : "5B8FAC").Ring(V(0.02f * i, 1.28f - 0.015f * i, 0.04f + 0.075f * i), 0.5f + 0.02f * (i % 2), 0.055f, V(90, 0, 4f * i), 52, 12);
            });
            foreach (var (x, y, z, r) in new[] { (-3.5f, 3f, 1.2f, 0.34f), (3.3f, 2.7f, 0.6f, 0.42f), (2.7f, 3.4f, 1.6f, 0.2f), (-2.9f, 2.4f, 2f, 0.18f) }) kit.Use("bubble").Ball(V(x, y, z), r, 32, 20);
            SeaPot(kit, V(3.5f, 0, 4f), 1f, 2, "FFD9BE"); SeaPot(kit, V(-3.5f, 0, 4f), 0.95f, 6, "FFD9BE");
        }, t =>
        {
            Guest(t, "Wind", V(0.05f, 0.92f, -2.95f), 0f, 1.05f);
            Inside<BreathShop>(t, "숨 공방", V(0, 0.2f, -0.9f));
            Box(t, V(0, 0.55f, -1.9f), V(3.7f, 1.15f, 1.2f)); Box(t, V(0, 1f, -4.8f), V(5.4f, 2.2f, 2.2f));
            foreach (int s in new[] { -1, 1 }) Solid(t, 118f * s, RoomR - 0.5f, 2.7f, 2.5f, 0.7f);
            Lamp(t, V(0, 2.2f, -3.2f), Big.Hex("9FE4FF"), 6f, 5f);
            Bubbles(t, V(0, 3.3f, -4.6f), V(0.5f, 0.1f, 0.5f), 5f); Bubbles(t, V(0, 0.4f, 1f), V(8f, 0.4f, 7f), 4f);
        }, kit => SeaShell(kit, "FFA676", "FFEFE0"), "FFEBD6"), "FFEEDC", 0.74f, "7A6A68", "6E5F66", "5A4640");

        static GameObject PearlArmsRoom() => Mood(Room("Pearl Arms", "FFC95E", kit =>
        {
            Rug(kit, V(0, 0, 1.1f), 2.1f, "D9A02E");
            kit.Within(V(0, 0, -1.9f), 0f, () =>
            {
                Counter(kit, 4.4f, "E3C48E", "FFF0CF", "FFFBF6");
                Plan_(kit, V(-0.95f, 1.16f, 0.12f), 8f, () => { Lines(kit, 0.012f, new Vector2(0, -0.26f), new Vector2(0, 0.06f)); kit.Ring(V(0, 0.15f, 0), 0.09f, 0.012f, V(90, 0, 0), 30, 6); foreach (int s in new[] { -1, 1 }) Lines(kit, 0.01f, new Vector2(0.03f * s, 0.05f), new Vector2(0.17f * s, 0.1f), new Vector2(0.19f * s, 0.24f)); });
                kit.Use("shell").Tint("FFE3EC").Lathe(V(1.4f, 1.14f, 0), 44, new[] { Kit.P(0, 0), Kit.P(0.18f, 0), Kit.P(0.42f, 0.17f), Kit.P(0.44f, 0.23f), Kit.P(0.38f, 0.23f), Kit.P(0, 0.08f) });
                for (int i = 0; i < 12; i++) { int row = i < 7 ? 0 : i < 11 ? 1 : 2; kit.Use(i % 3 == 0 ? "glow#FFF3F6" : "shell").Tint(i % 3 == 1 ? "FFD9E6" : "FFFDF8").Ball(V(1.4f, 1.3f + row * 0.12f, 0) + Quaternion.Euler(0, i * 51.4f + row * 20f, 0) * V(0, 0, row == 0 ? 0.24f : row == 1 ? 0.13f : 0f), 0.1f, 24, 16); }
            });
            // 뒤쪽의 큰 진주 조개
            kit.Use("shell").Tint("FFF0C2").Drum(V(0, 0, -5f), 1.6f, 0.3f, 64, 0.08f);
            Basin(kit, V(0, 0.26f, -4.7f), 1.2f, 0.98f, 0.7f, "E0A02E", "FFF6DC");
            Clam(kit, V(0, 0.2f, -4.8f), 0.78f, 74f, "E0A02E", "FFF6DC", false);
            kit.Use("paint").Tint("F6A9C4").Ball(V(0, 0.92f, -4.7f), V(1.05f, 0.2f, 0.8f), default, 44, 16);
            kit.Use("glow#FFF3F6").Ball(V(0, 1.5f, -4.75f), 0.56f, 44, 30).Use("paint").Tint("FFFFFF").Ball(V(0.2f, 1.78f, -4.3f), V(0.1f, 0.07f, 0.03f), V(-30, 20, 0), 16, 10);
            // 벽에 걸린 마법봉
            foreach (float a in new[] { 91f, -91f }) Rack(kit, a, 2f, "C99A5A", "E9C46A", 3, 0.74f, V(0, 0, 0), 1.05f, () => kit.Within(V(0, -0.55f, 0), 0f, () => WandShape(kit)));
            Shelf(kit, 142f, 2.2f, 2.4f, 3, (r, c, at) => { if ((r + c) % 2 == 0) kit.Use("shell").Conch(at, 0.17f, 0.42f, 3f, bright[(r + c * 2) % 8], "FFFDF4", V(0, c * 60f, 0), 0.3f, 0.9f, 24, 28); else kit.Use("paint").Tint("E9C46A").Ring(at + V(0, 0.04f, 0), 0.12f, 0.03f, default, 30, 10).Use("glow#FFF3F6").Ball(at + V(0, 0.2f, 0), 0.17f, 28, 18); }, 5);
            Shelf(kit, -142f, 2.2f, 2.4f, 3, (r, c, at) => { if (c % 2 == 0) Jar(kit, at, 1.3f, new[] { "FFB9C9", "9FDCF0", "FFE39A" }[(r + c) % 3]); else kit.Within(at + V(0, 0.05f, -0.05f), V(-68f, 0, 0), Vector3.one, () => Scallop(kit, 0.4f, bright[(r * 3 + c) % 8], "FFFDF4")); }, 5);
            // 진주 자루와 조개 궤짝
            foreach (int s in new[] { -1, 1 }) kit.Within(V(3.9f * s, 0, 2.6f), -60f * s, () =>
            {
                kit.Use("wood").Tint("B98A5E").Box(V(0, 0.36f, 0), V(1.2f, 0.72f, 0.86f), default, 0.05f).Use("paint").Tint("E9C46A"); foreach (float x in new[] { -0.5f, 0f, 0.5f }) kit.Box(V(x, 0.37f, 0), V(0.09f, 0.76f, 0.9f), default, 0.02f);
                for (int i = 0; i < 16; i++) kit.Use("shell").Tint(new[] { "FFFDF8", "FFD9E6", "FFEFC4", "DDF0FF" }[i % 4]).Ball(V(-0.42f + i % 5 * 0.21f, 0.76f + 0.06f * (i % 3), -0.26f + i / 5 * 0.2f), 0.125f, 22, 14);
            });
            SeaPot(kit, V(2.5f, 0, 4.7f), 0.85f, 4, "FFE9B8"); SeaPot(kit, V(-2.5f, 0, 4.7f), 0.85f, 9, "FFE9B8");
        }, t =>
        {
            Guest(t, "Nomal", V(0.1f, 0.88f, -2.95f), 0f, 1.05f);
            var arms = Inside<BlueprintShop>(t, "진주 무기고", V(0, 0.2f, -0.9f));
            arms.weapon = Craft.PearlWand;
            arms.gold = 600;
            arms.words = "진주의 힘을 담은 마법봉이에요. 물방울이 적을 따라가 터지고, 둘레의 적까지 느려진답니다. 설계도를 드릴까요?";
            arms.thanks = "재료를 모아 오면 여기서 바로 만들 수 있어요. 물방울구슬은 조개 시장에서 바꿔 준답니다.";
            Show(t, WandModel(), V(3.15f, 0, -1.7f), 1.15f, "CFDCE8", "F6CE5A");
            Box(t, V(0, 0.55f, -1.9f), V(4.7f, 1.15f, 1.2f)); Box(t, V(0, 0.8f, -4.9f), V(3f, 1.8f, 2f));
            foreach (int s in new[] { -1, 1 }) { Solid(t, 142f * s, RoomR - 0.5f, 2.3f, 2.4f, 0.7f); Box(t, V(3.9f * s, 0.4f, 2.6f), V(1.3f, 0.9f, 1f), -60f * s); }
            Lamp(t, V(0, 2.3f, -3.6f), Big.Hex("FFE6F0"), 6f, 5f);
            Sparks(t, V(0, 2f, -2f), V(8f, 3f, 6f), Kit.Hex("FFF3D0"), 6f, 0.09f, 0.15f, 5f);
        }, kit => SeaShell(kit, "F2BE4E", "FFF6DE"), "FFF0D6"), "FFF2DC", 0.74f, "78705F", "6A6468", "58503F");

        static GameObject SeaRestRoom() => Mood(Room("Sea Rest", "FF8CA8", kit =>
        {
            Rug(kit, V(0, 0, 0.9f), 2.2f, "E8698C");
            ClamBed(kit, V(-3.6f, 0, -1.7f), 60f, "E0587C", "FFE2E9", "6FD6B6", "E0587C", "9FE3D2", "FFF4DC", "FFB9C9", "BFA8F0");
            ClamBed(kit, V(0, 0, -4.2f), 0f, "6F9FE0", "E2EEFF", "FFB26A", "5B7FD0", "BFE0FF", "FFFDF4", "9FC4F0", "FFE0A8");
            ClamBed(kit, V(3.6f, 0, -1.7f), -60f, "B07FE0", "F1E4FF", "FF9DB6", "8A5CC4", "E3CCFF", "FFFDF4", "FFC9DA", "B8E6D0");
            // 침대 사이의 작은 탁자와 해파리 스탠드
            foreach (int s in new[] { -1, 1 })
            {
                var at = V(2.1f * s, 0, -4.1f);
                kit.Use("shell").Tint("FFE2E9").Lathe(at, 40, new[] { Kit.P(0, 0), Kit.P(0.3f, 0), Kit.P(0.32f, 0.06f), Kit.P(0.14f, 0.2f), Kit.P(0.13f, 0.52f), Kit.P(0.42f, 0.66f), Kit.P(0.44f, 0.74f), Kit.P(0, 0.74f) });
                kit.Use("paint").Tint("E9C46A").Rod(at + V(0.2f * s, 0.74f, 0), at + V(0.2f * s, 1.62f, 0), 0.02f, 0.018f, 12);
                Jelly(kit, at + V(0.2f * s, 1.56f, 0), 0.24f, s < 0 ? "FFC2DC" : "C9D8FF", s + 4);
                kit.Use("shell").Tint("FFFDF8").Lathe(at + V(-0.16f * s, 0.74f, 0.08f), 28, new[] { Kit.P(0, 0), Kit.P(0.07f, 0), Kit.P(0.09f, 0.14f), Kit.P(0.075f, 0.14f), Kit.P(0, 0.05f) });
            }
            // 거품 목욕통
            kit.Within(V(-4.1f, 0, 1.9f), 0f, () =>
            {
                kit.Use("shell").Lathe(Vector3.zero, 60, new[] { Kit.P(0, 0), Kit.P(0.7f, 0), Kit.P(1.02f, 0.3f), Kit.P(1.12f, 0.62f), Kit.P(1.02f, 0.66f), Kit.P(0.9f, 0.4f), Kit.P(0, 0.4f) }, (u, v) => Color.Lerp(Kit.Hex("FF9DB6"), Kit.Hex("FFF6F2"), v * 1.4f) * (0.95f + 0.05f * Mathf.Cos(u * Mathf.PI * 32f)));
                kit.Use("glow#8FDCF5").Drum(V(0, 0.44f, 0), 0.96f, 0.05f, 52, 0.01f);
                for (int i = 0; i < 22; i++) { float r = 0.34f + 0.56f * ((i * 7 % 22) / 22f); kit.Use("glow#FAFEFF").Ball(Quaternion.Euler(0, i * 47f, 0) * V(0, 0.52f + 0.03f * (i % 3), r), 0.09f + 0.035f * (i % 4), 18, 12); }
                kit.Use("paint").Tint("FFD84E").Ball(V(0.12f, 0.6f, 0.1f), V(0.13f, 0.1f, 0.16f), default, 24, 16).Ball(V(0.12f, 0.74f, 0.2f), 0.08f, 20, 14).Tint("F28A3A").Ball(V(0.12f, 0.73f, 0.29f), V(0.045f, 0.018f, 0.04f), default, 14, 8);
            });
            Around(kit, 74f, RoomR - 0.85f, () => { Desk(kit, Vector3.zero, 2f, 0.6f, 0.8f, "FFE9DC"); Towels(kit, V(-0.36f, 0.66f, 0), "FF9DB6", "FFFDF4", "9FDCF0", "FFE39A", "C9B4F0"); kit.Use("shell").Conch(V(0.72f, 0.66f, 0), 0.18f, 0.46f, 3f, "FFB9C9", "FFFDF4", default, 0.3f, 0.9f, 26, 30); });
            // 불가사리 모빌
            for (int i = 0; i < 8; i++)
            {
                var at = Quaternion.Euler(0, i * 45f + 10f, 0) * V(0, 0, 3.4f) + V(0, 3.85f - 0.2f * (i % 3), 0);
                kit.Use("paint").Tint("E9DDBF").Rod(at, V(at.x, 5.2f, at.z), 0.01f, 0.01f, 6);
                kit.Tint(new[] { "FF9A6A", "FFC95E", "FF8CA8", "8FD6C4" }[i % 4]).Extrude(at + V(0, -0.16f, -0.03f), Enumerable.Range(0, 10).Select(k => { float a = k * Mathf.PI / 5f + Mathf.PI / 2f, r = k % 2 == 0 ? 0.2f : 0.095f; return new Vector2(Mathf.Cos(a) * r, Mathf.Sin(a) * r); }).ToArray(), 0.06f, V(0, i * 53f, 0), 0.02f, true);
            }
            SeaPot(kit, V(3.5f, 0, 4f), 1f, 1, "FFD0DC"); SeaPot(kit, V(-3f, 0, 4.6f), 0.85f, 5, "FFD0DC");
        }, t =>
        {
            Guest(t, "Ground", V(1.75f, 0.02f, -2.3f), -20f, 0.95f);
            Inside<SnailInn>(t, "물 달팽이 쉼터", V(0.6f, 0.2f, -0.9f), 3.1f);
            foreach (var (x, z, a) in new[] { (-3.6f, -1.7f, 60f), (0f, -4.2f, 0f), (3.6f, -1.7f, -60f) }) Box(t, V(x, 0.45f, z), V(2.7f, 0.9f, 2f), a);
            foreach (int s in new[] { -1, 1 }) Box(t, V(2.1f * s, 0.5f, -4.1f), V(0.8f, 1f, 0.8f));
            Box(t, V(-4.1f, 0.3f, 1.9f), V(1.8f, 0.7f, 1.8f)); Solid(t, 74f, RoomR - 0.85f, 2.1f, 0.9f, 1f);
            Lamp(t, V(0, 2.7f, -1.6f), Big.Hex("FFC9DE"), 7f, 3f);
            Bubbles(t, V(-4.1f, 0.6f, 1.9f), V(1.2f, 0.1f, 1.2f), 4f);
        }, kit => SeaShell(kit, "FF9DB4", "FFF0F2"), "FFE4DC"), "FFE9E4", 0.66f, "76667A", "6A5A72", "584652");

        // ---------- 등불마을의 집 안 ----------

        static GameObject SwampChiefRoom() => Mood(Room("Swamp Chief", "7355A8", kit =>
        {
            Carpet(kit, -2.6f, 4.6f, 2f, 0.035f, "7355A8");
            // 그루터기 의자와 등받이의 버섯 갓
            kit.Within(V(0, 0, -4.5f), 0f, () =>
            {
                kit.Use("wood").Surface(72, 12, (u, v) => { float a = u * Mathf.PI * 2f, r = 1.02f + 0.42f * Mathf.Pow(1f - v, 3f) * (0.55f + 0.45f * Mathf.Cos(a * 5f)) + 0.03f * Mathf.Cos(a * 17f); return V(Mathf.Sin(a) * r, v * 0.82f, Mathf.Cos(a) * r); }, (u, v) => Color.Lerp(Kit.Hex("5E4630"), Kit.Hex("8F7050"), v) * (0.93f + 0.09f * Mathf.Cos(u * Mathf.PI * 34f)), true, false, 1);
                kit.Tint("D9B98A").Drum(V(0, 0.76f, 0), 1f, 0.07f, 60, 0.02f); foreach (float r in new[] { 0.3f, 0.55f, 0.8f }) kit.Tint("B08D60").Ring(V(0, 0.83f, 0), r, 0.012f, default, 52, 6);
                kit.Use("paint").Tint("8E6FC4").Ball(V(0, 0.92f, 0.1f), V(0.86f, 0.18f, 0.76f), default, 48, 18);
                foreach (int s in new[] { -1, 1 }) kit.Use("wood").Tint("6B4A32").Tube(new[] { V(0.8f * s, 0.4f, -0.7f), V(0.95f * s, 1.5f, -0.86f), V(0.72f * s, 2.35f, -0.9f), V(0.3f * s, 2.62f, -0.88f) }, q => 0.15f - 0.05f * q, 20);
                kit.Cap(V(0, 2.42f, -0.82f), 1.3f, 0.72f, "7E5FB8", "EFD9E9", "F6EDFF", 9, 0.17f, 4, 0.12f, V(8, 0, 0));
            });
            Crown(kit, V(0, 3.18f, -5.3f), 0.42f, 0.5f);
            Hearth(kit, -90f);
            // 꺼진 등불 세 개와 물에 잠긴 사당을 만들어 놓은 탁자
            kit.Within(V(3.5f, 0, -0.9f), -30f, () =>
            {
                RoundTable(kit, Vector3.zero, 1.3f, 0.98f);
                kit.Use("paint").Tint("6E8A54").Drum(V(0, 1.02f, 0), 1.14f, 0.05f, 52, 0.02f).Use("glow#4F9A86").Drum(V(0.1f, 1.045f, 0.05f), 0.62f, 0.03f, 44, 0.008f);
                for (int i = 0; i < 4; i++) kit.Use("stone").Tint("9AAAA0").Rod(V(0.1f + 0.2f * (i % 2 * 2 - 1), 1.05f, 0.05f + 0.16f * (i / 2 * 2 - 1)), V(0.1f + 0.2f * (i % 2 * 2 - 1), 1.36f, 0.05f + 0.16f * (i / 2 * 2 - 1)), 0.035f, 0.03f, 16);
                kit.Use("paint").Tint("5E7C6A").Lathe(V(0.1f, 1.34f, 0.05f), 40, new[] { Kit.P(0, 0), Kit.P(0.42f, 0), Kit.P(0.4f, 0.05f), Kit.P(0.18f, 0.16f), Kit.P(0.05f, 0.26f), Kit.P(0, 0.28f) });
                foreach (var (x, z) in new[] { (-0.82f, 0.3f), (0.5f, -0.78f), (0.66f, 0.72f) })
                {
                    kit.Use("wood").Tint("6B4A32").Tube(new[] { V(x, 1.05f, z), V(x + 0.02f, 1.32f, z), V(x + 0.1f, 1.42f, z) }, q => 0.022f, 10);
                    kit.Use("paint").Tint("A9A294").Ball(V(x + 0.1f, 1.33f, z), V(0.07f, 0.08f, 0.07f), default, 20, 14).Tint("5E3C26").Drum(V(x + 0.1f, 1.39f, z), 0.06f, 0.025f, 18, 0.006f);
                }
                for (int i = 0; i < 9; i++) kit.Use("glow#C8FF9A").Ball(Quaternion.Euler(0, 200f + i * 13f, 0) * V(0, 1.09f, 0.95f - 0.03f * i), 0.03f, 12, 8);
                for (int i = 0; i < 6; i++) kit.Use("paint").Tint(i % 2 == 0 ? "4C7440" : "6FA048").Lathe(Quaternion.Euler(0, 40f + i * 26f, 0) * V(0, 1.06f, 0.98f), 16, new[] { Kit.P(0, 0), Kit.P(0.09f, 0), Kit.P(0.05f, 0.14f), Kit.P(0, 0.26f) });
            });
            Shelf(kit, 142f, 2.4f, 2.7f, 4, (r, c, at) => { if (r == 1 && c % 2 == 0) PaperLamp(kit, at + V(0, 0.22f, 0), new[] { "FFC03A", "9FE07A", "C99BFF" }[c / 2 % 3], "5E3C26", 0.11f); else Books(kit, r + 9, c, at, 0.36f); });
            Shelf(kit, -142f, 2.4f, 2.7f, 4, (r, c, at) => { if (r == 2 && c > 1) Jar(kit, at, 1f, new[] { "7FA85A", "8E6FC4", "C9A24A", "5E9A8C" }[c % 4]); else Books(kit, r + 14, c, at, 0.36f); });
            foreach (float a in new[] { 91f, -122f }) if (a > 0) Around(kit, a, RoomR - 0.34f, () => Banner(kit, V(0, 3.2f, 0.1f), 0f, 1.2f, 2.1f, "7355A8", "FFE08A"));
            Pot(kit, V(-3.4f, 0, 4.1f), 1f, 3); Pot(kit, V(3.4f, 0, 4.1f), 1.05f, 8);
        }, t =>
        {
            Guest(t, "Ground", V(0, 1.06f, -4.3f), 0f, 1.05f);
            Inside<SwampChief>(t, "촌장 집", V(0, 0.2f, -1.4f), 3.1f);
            Box(t, V(0, 0.9f, -4.6f), V(2.5f, 1.8f, 2.4f)); Box(t, V(3.5f, 0.5f, -0.9f), V(2f, 1.05f, 2f), -30f);
            Solid(t, -90f, RoomR - 0.6f, 3f, 2.2f, 1.3f); foreach (int s in new[] { -1, 1 }) Solid(t, 142f * s, RoomR - 0.5f, 2.5f, 2.7f, 0.7f);
            Lamp(t, V(-RoomR + 1.5f, 0.9f, 0), Big.Hex("FF8A3A"), 5.5f, 6f); Lamp(t, V(3.4f, 2f, -0.8f), Big.Hex("C8FF9A"), 4f, 3f);
        }, kit => StiltShell(kit, "7355A8"), "FFD08A"), "FFE3B4", 0.72f, "5C5A4C", "564C42", "44392C");

        static GameObject LanternRoom() => Mood(Room("Lantern Shop", "E9A83A", kit =>
        {
            Rug(kit, V(0, 0, 1.1f), 2.1f, "C8732E");
            string[] glow = { "FFC03A", "FF9A4A", "9FE07A", "C99BFF", "8FD8F0", "FF9DB6" };
            // 등을 엮는 계산대: 살만 세운 등, 종이 두루마리, 풀통
            kit.Within(V(0, 0, -1.9f), 0f, () =>
            {
                Counter(kit, 4.4f, "8D6A48", "C9A06A", "E9B949");
                kit.Within(V(-1.25f, 1.6f, 0), 0f, () =>
                {
                    for (int i = 0; i < 10; i++) kit.Use("wood").Tint("B98A5E").Tube(Enumerable.Range(0, 17).Select(k => { var p = PaperLine(k / 16f, 0.34f, 0.4f, 1, 0f); return Quaternion.Euler(0, i * 36f, 0) * V(0, p.y, p.x); }).ToArray(), q => 0.014f, 8);
                    foreach (float y in new[] { -0.39f, 0.39f }) kit.Use("paint").Tint("E9B949").Ring(V(0, y, 0), 0.17f, 0.022f, default, 32, 8);
                    PaperBody(kit, V(0, 0, 0), 0.2f, 0.26f, "FFC03A", 5, 28, 4);
                });
                foreach (var (x, tone) in new[] { (0.25f, "FFF1D0"), (0.52f, "FFD9A0"), (0.38f, "D9F0C4") }) kit.Use("paint").Tint(tone).Rod(V(x, x == 0.38f ? 1.43f : 1.24f, -0.42f), V(x, x == 0.38f ? 1.43f : 1.24f, 0.36f), 0.11f, 0.11f, 28);
                Jar(kit, V(1.05f, 1.14f, 0.05f), 1.1f, "FFFDF0"); kit.Use("wood").Tint("A87449").Rod(V(1.05f, 1.4f, 0.05f), V(1.22f, 1.86f, 0), 0.02f, 0.024f, 10);
                PaperLamp(kit, V(1.7f, 1.52f, 0), "FF9A4A", "5E3C26", 0.2f);
            });
            // 뒤 벽의 등 선반
            Shelf(kit, 180f, 3.6f, 2.9f, 4, (r, c, at) => PaperLamp(kit, at + V(0, 0.3f, 0.02f), glow[(r * 2 + c) % 6], "5E3C26", 0.155f), 7);
            foreach (int s in new[] { -1, 1 }) Shelf(kit, 128f * s, 2.2f, 2.4f, 3, (r, c, at) =>
            {
                if ((r + c) % 2 == 0) kit.Use("paint").Tint(new[] { "FFF1D0", "FFC98A", "D9F0C4", "E3D0FF" }[(r + c) % 4]).Rod(at + V(0, 0.13f, -0.2f), at + V(0, 0.13f, 0.24f), 0.12f, 0.12f, 26).Tint("B98A5E").Rod(at + V(0, 0.13f, -0.21f), at + V(0, 0.13f, 0.25f), 0.03f, 0.03f, 12);
                else Jar(kit, at, 1.3f, glow[(r * 2 + c) % 6]);
            }, 5);
            // 천장 가득 매달린 등
            for (int i = 0; i < 12; i++) { float a = i * 30f + 15f; Hang(kit, Quaternion.Euler(0, a, 0) * V(0, 0, 3.7f + 0.5f * (i % 2)) + V(0, 3.42f + 0.24f * (i * 5 % 3), 0), glow[i * 5 % 6], 0.2f + 0.03f * (i % 3)); }
        }, t =>
        {
            Guest(t, "Fire", V(0.1f, 0.88f, -2.95f), 0f, 1.05f);
            var lamps = Inside<DecorShop>(t, "등불 가게", V(0, 0.2f, -0.9f));
            lamps.shelf = "등불 가게";
            lamps.givesLantern = true;
            lamps.words = "어둠이 깊은 늪에서는 등불이 제일이죠. 비바리움에 놓을 등도 있답니다.";
            Display(t, "PaperStand", V(-4.2f, 0, 0.9f), 0.85f, 70f); Display(t, "LotusLamp", V(4.2f, 0, 0.9f), 0.85f, -70f); Display(t, "LampLine", V(-3.6f, 0, 3.1f), 0.8f, 50f); Display(t, "FireflyJar", V(3.6f, 0, 3.1f), 0.85f, -50f);
            Box(t, V(0, 0.55f, -1.9f), V(4.7f, 1.15f, 1.2f)); Solid(t, 180f, RoomR - 0.5f, 3.7f, 2.9f, 0.7f);
            foreach (int s in new[] { -1, 1 }) { Solid(t, 128f * s, RoomR - 0.5f, 2.3f, 2.4f, 0.7f); Box(t, V(4.2f * s, 0.6f, 0.9f), V(1.1f, 1.3f, 1.1f)); Box(t, V(3.6f * s, 0.6f, 3.1f), V(1.1f, 1.3f, 1.1f)); }
            Lamp(t, V(-2.8f, 2.7f, 0), Big.Hex("FFB24A"), 6f, 5f); Lamp(t, V(2.8f, 2.7f, 0), Big.Hex("D9B4FF"), 6f, 3.5f);
            Sparks(t, V(0, 2.2f, 0), V(9f, 3f, 9f), Kit.Hex("FFE29A"), 7f, 0.09f, 0.12f, 6f);
        }, kit => StiltShell(kit, "C8732E"), "FFC87A"), "FFDDA4", 0.62f, "5A5044", "58473A", "46382A");

        // 진흙: 숟가락으로 저은 것 같은 결
        static Color MudTone(float x, float z) => Color.Lerp(Kit.Hex("5E4632"), Kit.Hex("9A7650"), 0.5f + 0.5f * Mathf.Sin(Mathf.Sqrt(x * x + z * z) * 11f + Mathf.Atan2(z, x) * 2f));

        static GameObject MudRestRoom() => Mood(Room("Mud Rest", "A8794E", kit =>
        {
            Rug(kit, V(0, 0, 1.6f), 1.8f, "A8693E");
            // 큰 진흙 온탕
            var pool = V(0, 0, -3f);
            for (int i = 0; i < 20; i++) { float a = i * 18f; kit.Use("stone").Rock(pool + Quaternion.Euler(0, a, 0) * V(0, 0.16f, 2.36f), V(0.46f, 0.3f + 0.05f * (i % 3), 0.38f), "6F6A5E", i % 3 == 0 ? "B5AC98" : "A39A88", i + 3, V(0, a, 0), 0.1f, i % 4 == 0 ? "6FA048" : null, 26, 16); }
            kit.Use("shell").Surface(72, 20, (u, v) => { float a = u * Mathf.PI * 2f, r = 2.15f * v; return pool + V(Mathf.Sin(a) * r, 0.31f + 0.025f * Mathf.Sin(r * 11f + a * 2f), Mathf.Cos(a) * r); }, (u, v) => { float a = u * Mathf.PI * 2f, r = 2.15f * v; return MudTone(Mathf.Sin(a) * r, Mathf.Cos(a) * r); }, true, false, 1);
            foreach (var (x, z, r) in new[] { (0.2f, 1.2f, 0.17f), (-1.3f, 0.7f, 0.13f), (1.5f, 0.5f, 0.14f), (-0.2f, -1.3f, 0.16f), (1.1f, -1.2f, 0.1f), (0.1f, 0.1f, 0.12f) }) kit.Use("shell").Tint("AF8A62").Ball(pool + V(x, 0.33f, z), V(r, r * 0.85f, r), default, 26, 16);
            // 대나무 물길에서 진흙이 흘러내린다
            Around(kit, 180f, RoomR - 0.3f, () =>
            {
                kit.Use("wood").Tint("A9B865").Rod(V(0, 2.05f, -0.2f), V(0, 1.75f, 1.05f), 0.15f, 0.15f, 26); foreach (float z in new[] { 0.1f, 0.6f }) kit.Tint("8A9A4C").Ring(V(0, 2.02f - z * 0.24f, z), 0.155f, 0.025f, V(103, 0, 0), 30, 8);
                kit.Use("shell").Tube(new[] { V(0, 1.72f, 1f), V(0, 1.55f, 1.2f), V(0, 1f, 1.28f), V(0, 0.3f, 1.28f) }, q => 0.1f + 0.04f * q, 20, (u, v) => Color.Lerp(Kit.Hex("6E5238"), Kit.Hex("A07C54"), 0.5f + 0.5f * Mathf.Sin(u * 19f + v * 30f)));
            });
            // 온탕 손님 머리에 얹은 수건
            foreach (var (x, y, z, yaw) in new[] { (-0.95f, 1.12f, -2.72f, 24f), (0.98f, 1.12f, -3.25f, -30f) }) kit.Use("paint").Tint("FFFDF4").Box(V(x, y, z), V(0.36f, 0.09f, 0.26f), V(0, yaw, 4f), 0.035f).Tint("7FC4D8").Box(V(x, y + 0.03f, z), V(0.37f, 0.045f, 0.07f), V(0, yaw, 4f), 0.015f);
            // 수건 선반과 긴 의자
            Around(kit, 92f, RoomR - 0.85f, () =>
            {
                kit.Use("wood").Tint("A2855F").Box(V(0, 0.46f, 0), V(2.7f, 0.12f, 0.8f), default, 0.045f); foreach (int s in new[] { -1, 1 }) kit.Tint("7A5E42").Box(V(1.05f * s, 0.2f, 0), V(0.18f, 0.42f, 0.66f), default, 0.04f);
                Towels(kit, V(-0.7f, 0.52f, 0), "FFFDF4", "F2B36A", "7FC4D8", "FFFDF4", "9BC46A"); Towels(kit, V(0.6f, 0.52f, 0), "9BC46A", "FFFDF4", "F2B36A");
            });
            Shelf(kit, 138f, 2.2f, 2.4f, 3, (r, c, at) => { if (r == 1) Towels(kit, at + V(0, 0, -0.05f), bright[c * 2 % 8]); else Jar(kit, at, 1.3f, new[] { "8A6A48", "C9A24A", "7FA85A", "B0683A" }[(r + c) % 4]); }, 5);
            Shelf(kit, -138f, 2.2f, 2.4f, 3, (r, c, at) => Jar(kit, at, r == 2 ? 1.05f : 1.35f, new[] { "B0683A", "8A6A48", "E9C46A", "7FA85A" }[(r * 2 + c) % 4]), 5);
            // 나무 바가지와 물통
            Barrel(kit, V(2.75f, 0, -0.7f), 0.36f, 0.6f, "A2855F"); kit.Use("glow#8FDCF5").Drum(V(2.75f, 0.52f, -0.7f), 0.3f, 0.04f, 36, 0.01f);
            kit.Use("wood").Tint("C79A68").Lathe(V(2.65f, 0.58f, -0.62f), 28, new[] { Kit.P(0, 0), Kit.P(0.11f, 0), Kit.P(0.14f, 0.12f), Kit.P(0.12f, 0.12f), Kit.P(0, 0.03f) }).Rod(V(2.76f, 0.67f, -0.58f), V(3.12f, 0.78f, -0.4f), 0.02f, 0.022f, 12);
            Pot(kit, V(3.5f, 0, 4f), 1f, 2); Pot(kit, V(-3.5f, 0, 4f), 0.95f, 6);
        }, t =>
        {
            Guest(t, "Nomal", V(-0.95f, 0.1f, -2.85f), 24f, 0.95f); Guest(t, "Water", V(1f, 0.1f, -3.35f), -30f, 0.95f);
            Guest(t, "Slug", V(-2.75f, 0.02f, -0.35f), 40f, 1.05f);
            Set(MudTub(), t, V(-4.3f, 0, 1.5f), 1.25f, 20f);
            Inside<SnailInn>(t, "머드 쉼터", V(-0.6f, 0.2f, 0.1f), 2.9f);
            for (int i = 0; i < 10; i++) Box(t, V(0, 0.3f, -3f) + Quaternion.Euler(0, i * 36f, 0) * V(0, 0, 2.2f), V(1.6f, 0.75f, 0.7f), i * 36f);
            Box(t, V(0, 0.15f, -3f), V(3.6f, 0.32f, 3.6f)); Box(t, V(-4.3f, 0.4f, 1.5f), V(1.5f, 0.85f, 1.5f)); Box(t, V(2.75f, 0.3f, -0.7f), V(0.8f, 0.7f, 0.8f)); Box(t, V(-2.75f, 0.4f, -0.35f), V(0.8f, 0.8f, 0.8f));
            Solid(t, 92f, RoomR - 0.85f, 2.8f, 0.9f, 1f); foreach (int s in new[] { -1, 1 }) Solid(t, 138f * s, RoomR - 0.5f, 2.3f, 2.4f, 0.7f);
            Smoke(t, V(0, 0.6f, -3f), 1.1f, Kit.Hex("F6EEDC").Alpha(0.26f), 3f, 0.45f, V(3.2f, 0.1f, 3.2f), 4f);
            Lamp(t, V(0, 1.8f, -2.4f), Big.Hex("FFC27A"), 6f, 5f);
        }, kit => StiltShell(kit, "A8794E"), "FFD08A"), "FFE0B0", 0.7f, "5E584A", "584A3C", "473828");

        static GameObject BoatmanRoom() => Mood(Room("Boatman", "3F8A84", kit =>
        {
            Rug(kit, V(0.6f, 0, 1.2f), 1.9f, "2F7A74");
            // 새총 작업대
            kit.Within(V(0.9f, 0, -2.2f), 0f, () =>
            {
                Counter(kit, 3.6f, "8D6A48", "C9A06A", "3F8A84");
                Plan_(kit, V(-0.75f, 1.16f, 0.12f), -7f, () => { Lines(kit, 0.014f, new Vector2(0, -0.26f), new Vector2(0, -0.02f)); foreach (int s in new[] { -1, 1 }) Lines(kit, 0.014f, new Vector2(0, -0.02f), new Vector2(0.13f * s, 0.08f), new Vector2(0.14f * s, 0.25f)); Lines(kit, 0.007f, new Vector2(-0.14f, 0.22f), new Vector2(0, 0.1f), new Vector2(0.14f, 0.22f)); });
                kit.Within(V(0.35f, 1.26f, 0.05f), V(-90f, 30f, 0), Vector3.one * 0.9f, () => SlingShape(kit));
                kit.Use("wood").Tint("B98A5E").Lathe(V(1.25f, 1.14f, 0), 36, new[] { Kit.P(0, 0), Kit.P(0.24f, 0), Kit.P(0.32f, 0.17f), Kit.P(0.28f, 0.17f), Kit.P(0, 0.05f) });
                for (int i = 0; i < 10; i++) kit.Use("bright#D8FF7A").Ball(V(1.25f, 1.28f + (i > 6 ? 0.09f : 0f), 0) + Quaternion.Euler(0, i * 51f, 0) * V(0, 0, i == 9 ? 0f : i > 6 ? 0.09f : 0.18f), 0.075f, 20, 13);
            });
            // 고치는 중인 배를 올린 받침대
            foreach (float z in new[] { -1.9f, 0.5f }) foreach (int s in new[] { -1, 1 }) kit.Within(V(-3.75f, 0, -0.7f), 14f, () => kit.Use("wood").Tint("7A5E42").Rod(V(0.95f * s, 0, z + 0.7f), V(-0.35f * s, 0.95f, z + 0.7f), 0.075f, 0.065f, 16));
            // 과녁: 연습하던 돌이 박혀 있다
            Around(kit, 146f, RoomR - 0.22f, () =>
            {
                string[] ring = { "FFF6E2", "3F8A84", "FFF6E2", "E8603C" };
                for (int i = 0; i < 4; i++) kit.Use("paint").Tint(ring[i]).Extrude(V(0, 2.05f, 0.05f + 0.03f * i), Kit.Disc(0.84f - 0.22f * i, 52), 0.05f, default, 0.012f);
                kit.Use("wood").Tint("6B4A32").Ring(V(0, 2.05f, 0.1f), 0.86f, 0.06f, V(90, 0, 0), 56, 12);
                foreach (var (x, y) in new[] { (0.08f, 2.14f), (-0.34f, 1.82f), (0.48f, 2.42f), (-0.1f, 1.96f) }) kit.Use("bright#D8FF7A").Ball(V(x, y, 0.18f), 0.065f, 20, 13);
            });
            // 엇갈려 건 노와 구명 고리
            Around(kit, 180f, RoomR - 0.24f, () =>
            {
                foreach (int s in new[] { -1, 1 }) kit.Within(V(0, 2.1f, 0.12f + 0.06f * s), V(0, 0, 52f * s), Vector3.one, () => { kit.Use("wood").Tint("C79A68").Rod(V(0, -1.5f, 0), V(0, 1f, 0), 0.05f, 0.05f, 18).Use("paint").Tint(s < 0 ? "E8603C" : "3F8A84").Ball(V(0, 1.4f, 0), V(0.2f, 0.5f, 0.05f), default, 30, 20).Tint("FFF6E2").Ring(V(0, 1.02f, 0), 0.06f, 0.025f, default, 24, 8); });
                kit.Use("paint").Surface(72, 14, (u, v) => { float a = u * Mathf.PI * 2f, b = v * Mathf.PI * 2f, r = 0.5f + 0.13f * Mathf.Cos(b); return V(Mathf.Cos(a) * r, 2.1f + Mathf.Sin(a) * r, 0.36f + 0.13f * Mathf.Sin(b)); }, (u, v) => Kit.Hex(Mathf.Repeat(u * 4f + 0.12f, 1f) < 0.34f ? "E8603C" : "FFF6E2"), true, true);
            });
            // 말리는 그물과 찌
            Around(kit, 88f, RoomR - 0.25f, () =>
            {
                kit.Use("wood").Tint("7A5E42").Rod(V(-1.4f, 3.1f, 0.1f), V(1.4f, 3.1f, 0.1f), 0.06f, 0.06f, 16);
                Mesh_(kit, (u, v) => V(Mathf.Lerp(-1.3f, 1.3f, u) * (1f - 0.08f * v), 3.06f - v * 1.5f - 0.3f * Mathf.Sin(u * Mathf.PI * 2f + 0.6f) * v * 0.5f, 0.14f + 0.05f * Mathf.Sin(u * 9f + v * 4f)), 14, 8, "D8E0B4");
                for (int i = 0; i < 6; i++) kit.Use("paint").Tint(i % 2 == 0 ? "E8603C" : "FFF6E2").Ball(V(-1.1f + i * 0.44f, 1.52f - 0.15f * Mathf.Sin((i + 0.5f) / 6f * Mathf.PI * 2f + 0.6f), 0.2f), 0.115f, 22, 14);
            });
            // 반딧불 열매 궤짝과 밧줄
            kit.Within(V(4f, 0, 2.3f), -62f, () => { kit.Use("wood").Tint("A67C52").Box(V(0, 0.34f, 0), V(1.15f, 0.68f, 0.86f), default, 0.045f).Tint("7A5E42").Box(V(0, 0.64f, 0.42f), V(1.2f, 0.1f, 0.06f), default, 0.02f).Box(V(0, 0.2f, 0.42f), V(1.2f, 0.1f, 0.06f), default, 0.02f); for (int i = 0; i < 15; i++) kit.Use(i % 3 == 0 ? "bright#D8FF7A" : "bright#B6EE5A").Ball(V(-0.42f + i % 5 * 0.21f, 0.72f + 0.05f * (i % 2), -0.24f + i / 5 * 0.22f), 0.115f, 20, 13); });
            for (int i = 0; i < 5; i++) kit.Use("paint").Tint(i % 2 == 0 ? "DCC48E" : "C9AC70").Ring(V(3.3f, 0.07f + i * 0.1f, 3.9f), 0.42f - 0.02f * i, 0.06f, V(3f * (i % 2), 0, 2f), 48, 12);
            Barrel(kit, V(-3.3f, 0, 3.9f), 0.46f, 1f, "8D6A48"); HandNet(kit, V(-3.35f, 0.3f, 3.9f), V(-6, 20, 10), "3F8A84"); HandNet(kit, V(-3.2f, 0.3f, 3.85f), V(4, -40, -11), "E8603C");
        }, t =>
        {
            Guest(t, "Water", V(0.8f, 0.86f, -3.25f), 4f, 1.05f);
            Set(Rowboat("Boat Swamp A", "7C5B3C", "5E4630", false), t, V(-3.75f, 1.1f, -0.7f), 0.8f, 14f);
            var sling = Inside<BlueprintShop>(t, "뱃사공", V(0.9f, 0.2f, -1.1f));
            sling.weapon = Craft.Slingshot;
            sling.gold = 300;
            sling.words = "배도 태워 주고, 새총 설계도도 팔아요. 안개 속에서는 멀리서 쏘는 게 제일 안전하거든요.";
            sling.thanks = "반딧불 열매를 쏘면 바닥에서 두 번 튀어요. 어디 가려면 말만 해요.";
            // 배는 가게 화면의 "배 타기"로만 부른다. 그래서 다가가도 따로 뜨지 않게 거리를 0으로 둔다
            var boat = sling.ferry = Spot<CurrentStop>(Group("배", t), "뱃사공", V(0.9f, 0.2f, -1.1f), 0f, false);
            boat.words = "마을 사이를 다니는 배예요. 어디로 갈까요?";
            boat.goals = new[] { ToMeadow() };
            Show(t, SlingModel(), V(3.9f, 0, -0.9f), 1.15f, "6F7A70", "E9B949", 1.5f);
            Box(t, V(0.9f, 0.55f, -2.2f), V(3.9f, 1.15f, 1.2f)); Box(t, V(-3.75f, 0.8f, -0.7f), V(2f, 1.7f, 4.2f), 14f); Box(t, V(4f, 0.4f, 2.3f), V(1.3f, 0.9f, 1f), -62f);
            Box(t, V(3.3f, 0.3f, 3.9f), V(0.9f, 0.6f, 0.9f)); Box(t, V(-3.3f, 0.5f, 3.9f), V(0.95f, 1.1f, 0.95f));
            Lamp(t, V(1f, 2.1f, -2f), Big.Hex("FFC27A"), 6f, 5f); Lamp(t, V(3.7f, 1.2f, 2.2f), Big.Hex("C8FF7A"), 4f, 3f);
        }, kit => StiltShell(kit, "3F8A84"), "FFD08A"), "FFE3B4", 0.72f, "58604E", "524E42", "42392C");

        // ---------- 화덕마을의 집 안 ----------

        static GameObject SmithyRoom() => Mood(Room("Smithy", "C4552F", kit =>
        {
            Rug(kit, V(0, 0, 1.6f), 1.8f, "8E3A2A");
            kit.Within(V(0, 0, -4.75f), V(0, 0, 0), Vector3.one * 0.86f, () => Furnace(kit));
            kit.Within(V(-2f, 0, -4.3f), 112f, () => Bellows(kit));
            kit.Within(V(1.5f, 0, -2f), -14f, () => Anvil(kit));
            Barrel(kit, V(2.95f, 0, -2.9f), 0.48f, 0.92f, "7A5A48"); kit.Use("glow#5FC4EA").Drum(V(2.95f, 0.8f, -2.9f), 0.41f, 0.05f, 44, 0.01f);
            // 벽에 걸린 검과 방패
            foreach (float a in new[] { 91f, -91f }) Rack(kit, a, 1.95f, "5E4038", "C98A3C", 2, 1.05f, V(0, 0, 180f), 0.92f, () => kit.Within(V(0, -0.95f, 0), 0f, () => SwordShape(kit)));
            foreach (int s in new[] { -1, 1 }) Around(kit, 146f * s, RoomR - 0.24f, () => kit.Within(V(0, 2.25f, 0.1f), 0f, () =>
            {
                kit.Use("paint").Tint("C98A3C").Extrude(Vector3.zero, Kit.Disc(0.74f, 56), 0.1f, default, 0.03f).Tint(s < 0 ? "8E3A2A" : "3E5C74").Extrude(V(0, 0, 0.08f), Kit.Disc(0.62f, 52), 0.05f, default, 0.02f).Tint("C98A3C").Ball(V(0, 0, 0.13f), V(0.16f, 0.16f, 0.12f), default, 30, 18);
                kit.Within(V(0, 0, 0.15f), 0f, () => SpiralIcon(kit, "F2C14E", 0.5f, 2.2f));
                for (int i = 0; i < 8; i++) kit.Use("paint").Tint("F2C14E").Ball(V(Mathf.Cos(i * Mathf.PI / 4f) * 0.68f, Mathf.Sin(i * Mathf.PI / 4f) * 0.68f, 0.11f), 0.05f, 16, 10);
            }));
            // 설계도를 펼친 책상
            kit.Within(V(-3.5f, 0, 1.5f), 66f, () => { Desk(kit, Vector3.zero, 2.1f, 0.95f, 1f, "A8754E"); Plan_(kit, V(0, 1.03f, 0.05f), 5f, () => { Lines(kit, 0.014f, new Vector2(-0.34f, 0), new Vector2(-0.16f, 0)); Lines(kit, 0.014f, new Vector2(-0.16f, -0.13f), new Vector2(-0.16f, 0.13f)); Lines(kit, 0.012f, new Vector2(-0.16f, 0.06f), new Vector2(0.26f, 0.05f), new Vector2(0.38f, 0), new Vector2(0.26f, -0.05f), new Vector2(-0.16f, -0.06f)); }); kit.Use("paint").Tint("FFF6E2").Drum(V(0.82f, 1.02f, -0.2f), 0.06f, 0.2f, 24, 0.01f).Use("bright#FFC03A").Ball(V(0.82f, 1.3f, -0.2f), V(0.04f, 0.08f, 0.04f), default, 16, 12); });
            // 광석 수레와 숯더미
            kit.Within(V(3.7f, 0, 2.3f), -58f, () =>
            {
                kit.Use("wood").Tint("7A5A48").Box(V(0, 0.42f, 0), V(1.35f, 0.66f, 0.95f), default, 0.05f, 1.08f).Use("paint").Tint("4E4A5A"); foreach (float x in new[] { -0.52f, 0.52f }) kit.Box(V(x, 0.42f, 0), V(0.09f, 0.72f, 1.02f), default, 0.02f);
                for (int i = 0; i < 9; i++) kit.Use("stone").Rock(V(-0.44f + i % 3 * 0.44f, 0.82f + 0.06f * (i % 2), -0.26f + i / 3 * 0.27f), V(0.24f, 0.19f, 0.2f), "3A2F38", "7A6872", i + 31, V(0, i * 50f, 0), 0.14f, null, 22, 14);
                foreach (var (x, z) in new[] { (-0.2f, 0.1f), (0.3f, -0.12f), (0.1f, 0.3f) }) kit.Use("bright#FF7A2A").Ball(V(x, 0.98f, z), V(0.09f, 0.05f, 0.08f), default, 18, 10);
            });
            for (int i = 0; i < 14; i++) kit.Use("stone").Rock(V(-1.95f, 0.06f + 0.13f * (i / 8), -2.95f) + Quaternion.Euler(0, i * 47f, 0) * V(0, 0, i > 7 ? 0.16f : 0.4f), V(0.17f, 0.14f, 0.15f), "1E181E", "4A4048", i + 60, V(0, i * 70f, 0), 0.16f, null, 18, 12);
        }, t =>
        {
            Guest(t, "Fire", V(-0.25f, 0.02f, -2.35f), 8f, 1.15f);
            var shop = Inside<BlueprintShop>(t, "대장간", V(0, 0.2f, -0.5f));
            shop.weapon = Craft.LavaSword;
            shop.gold = 900;
            shop.words = "용암을 먹인 흑요석 검이야. 세 번째 휘두를 때 불길이 앞으로 뻗어 나가지. 설계도, 사 갈 텐가?";
            shop.thanks = "설계도는 넘겼으니 재료만 모아 오게. 모루는 언제든 비어 있어.";
            Show(t, SwordModel(), V(-3.1f, 0, -1.5f), 0.9f, "5E5059", "C98A3C", 1.45f);
            Box(t, V(0, 0.8f, -4.75f), V(2.7f, 1.7f, 2.2f)); Box(t, V(1.5f, 0.6f, -2f), V(1.2f, 1.2f, 0.9f), -14f); Box(t, V(2.95f, 0.5f, -2.9f), V(1f, 1f, 1f)); Box(t, V(-0.25f, 0.5f, -2.35f), V(0.9f, 1f, 0.9f));
            Box(t, V(-3.5f, 0.5f, 1.5f), V(2.2f, 1.05f, 1.1f), 66f); Box(t, V(3.7f, 0.5f, 2.3f), V(1.45f, 1f, 1.1f), -58f); Box(t, V(-2.1f, 0.5f, -3.6f), V(1.2f, 1f, 1.8f));
            Sparks(t, V(0, 1.4f, -4.3f), V(1.1f, 0.4f, 0.8f), Palette.Fire, 7f, 0.08f, 1.1f, 2f);
            Lamp(t, V(0, 1.6f, -3.6f), Big.Hex("FF8A2E"), 7f, 8f);
        }, HearthShell, "FFB46A"), "FFCFA0", 0.68f, "5A4648", "5C423E", "4E3028");

        static GameObject ForgeRoom() => Mood(Room("Great Forge", "D8481A", kit =>
        {
            Carpet(kit, -1.7f, 4.6f, 2f, 0.035f, "A8322A");
            // 꺼지지 않는 큰 불: 아치 아궁이와 겹겹의 불빛
            Around(kit, 180f, RoomR - 0.5f, () =>
            {
                kit.Use("stone").Tint("2E262D").Extrude(V(0, 0, -0.5f), Kit.ArchLine(4.6f, 4.3f, 28), 0.62f, default, 0.1f);
                kit.Use("bright#D8481A").Extrude(V(0, 0.3f, 0.12f), Kit.ArchLine(3.6f, 3.5f, 28), 0.06f, default, 0.02f).Use("bright#FF7A2A").Extrude(V(0, 0.3f, 0.18f), Kit.ArchLine(2.7f, 2.7f, 26), 0.05f, default, 0.02f).Use("bright#FFC857").Extrude(V(0, 0.3f, 0.23f), Kit.ArchLine(1.7f, 1.85f, 24), 0.04f, default, 0.02f);
                for (int i = 0; i <= 14; i++) { float a = i * Mathf.PI / 14f; kit.Use("stone").Tint(i == 7 ? "C77B45" : i % 2 == 0 ? "9C837E" : "766266").Box(V(Mathf.Cos(a) * 2.1f, 2.15f + Mathf.Sin(a) * 2.1f, 0.22f), V(0.66f, i == 7 ? 0.8f : 0.46f, 0.5f), V(0, 0, a * Mathf.Rad2Deg), 0.07f); }
                foreach (int s in new[] { -1, 1 }) for (int i = 0; i < 4; i++) kit.Tint(i % 2 == 0 ? "9C837E" : "766266").Box(V(2.12f * s, 0.27f + i * 0.5f, 0.22f), V(0.7f, 0.48f, 0.52f), default, 0.07f);
                kit.Tint("4B3F49").Box(V(0, 0.16f, 0.5f), V(4.4f, 0.32f, 0.9f), default, 0.07f);
                kit.Fire(V(0, 0.32f, 0.5f), 1.15f, 11); kit.Fire(V(-1.05f, 0.3f, 0.5f), 0.7f, 5); kit.Fire(V(1.05f, 0.3f, 0.5f), 0.7f, 8);
            });
            // 불 앞의 돌 의자
            kit.Within(V(0, 0, -3.1f), 0f, () =>
            {
                kit.Use("stone").Tint("5E5059").Drum(Vector3.zero, 1.3f, 0.26f, 60, 0.07f).Tint("77676F").Drum(V(0, 0.24f, 0), 1.02f, 0.46f, 56, 0.09f, 0.94f);
                kit.Use("paint").Tint("C77B45").Ring(V(0, 0.28f, 0), 1.12f, 0.05f, default, 60, 10).Tint("B83A2C").Ball(V(0, 0.74f, 0.04f), V(0.84f, 0.17f, 0.74f), default, 46, 18);
                foreach (int s in new[] { -1, 1 }) kit.Use("stone").Tint("4B3F49").Tube(new[] { V(0.86f * s, 0.3f, -0.45f), V(1.05f * s, 1.05f, -0.55f), V(0.9f * s, 1.75f, -0.5f) }, q => 0.17f - 0.06f * q, 20).Use("bright#FFB54A").Ball(V(0.88f * s, 1.9f, -0.5f), 0.14f, 24, 16);
            });
            Around(kit, 180f, RoomR - 0.5f, () => Crown(kit, V(0, 4.42f, 0.62f), 0.42f, 0.5f));
            // 장작, 화로, 마을 모형 탁자
            foreach (int s in new[] { -1, 1 })
            {
                Around(kit, 143f * s, RoomR - 0.85f, () => { for (int i = 0; i < 10; i++) { int row = i < 4 ? 0 : i < 7 ? 1 : i < 9 ? 2 : 3; int first = row == 0 ? 0 : row == 1 ? 4 : row == 2 ? 7 : 9; var c = V((i - first - (3 - row) / 2f) * 0.44f, 0.23f + row * 0.38f, 0); kit.Use("wood").Tint(i % 2 == 0 ? "7A5238" : "6B452E").Rod(c + V(0, 0, -0.55f), c + V(0, 0, 0.55f), 0.215f, 0.215f, 24).Tint("D9B07A").Rod(c + V(0, 0, 0.54f), c + V(0, 0, 0.57f), 0.18f, 0.17f, 24).Tint("B98A5A").Ring(c + V(0, 0, 0.575f), 0.1f, 0.01f, V(90, 0, 0), 24, 6); } });
                Brazier(kit, V(2.6f * s, 0.05f, -2f), 0.95f);
            }
            Around(kit, 90f, RoomR - 1.1f, () =>
            {
                RoundTable(kit, Vector3.zero, 1.2f, 0.95f);
                kit.Use("stone").Tint("5E5059").Drum(V(0, 1f, 0), 1.04f, 0.07f, 52, 0.025f).Use("bright#FF7A2A").Ring(V(0, 1.075f, 0), 0.42f, 0.035f, default, 48, 8, 0.4f).Use("stone").Tint("77676F").Drum(V(0, 1.05f, 0), 0.34f, 0.08f, 44, 0.02f);
                kit.Tint("6A5B63").Box(V(0, 1.24f, -0.72f), V(0.5f, 0.34f, 0.28f), default, 0.03f).Use("bright#FFB54A").Extrude(V(0, 1.08f, -0.58f), Kit.ArchLine(0.2f, 0.2f, 14), 0.02f, default, 0.004f); foreach (int s in new[] { -1, 1 }) kit.Use("stone").Tint("4B3F49").Rod(V(0.16f * s, 1.4f, -0.78f), V(0.16f * s, 1.74f, -0.78f), 0.045f, 0.035f, 16);
                for (int i = 0; i < 9; i++) kit.Within(Quaternion.Euler(0, 40f + i * 35f, 0) * V(0, 1.07f, 0.78f), 40f + i * 35f + 180f, () => { kit.Use("paint").Tint(i % 2 == 0 ? "D9B48A" : "C9A98A").Box(V(0, 0.07f, 0), V(0.17f, 0.14f, 0.15f), default, 0.015f).Tint(new[] { "B5562F", "D98636", "A23C58", "4A5570" }[i % 4]).Extrude(V(0, 0.13f, -0.1f), new[] { new Vector2(-0.12f, 0), new Vector2(0.12f, 0), new Vector2(0, 0.13f) }, 0.2f, default, 0.01f, true); });
            });
            Shelf(kit, -90f, 2.4f, 2.5f, 3, (r, c, at) => { if ((r + c) % 3 == 0) kit.Use("paint").Tint("C77B45").Lathe(at, 32, new[] { Kit.P(0, 0), Kit.P(0.13f, 0), Kit.P(0.19f, 0.12f), Kit.P(0.17f, 0.28f), Kit.P(0.1f, 0.34f), Kit.P(0.13f, 0.4f), Kit.P(0, 0.38f) }); else if ((r + c) % 3 == 1) Jar(kit, at, 1.2f, new[] { "B5562F", "E0A23A", "5FA394" }[(r * 2 + c) % 3]); else Books(kit, r + 20, c, at, 0.4f); }, 5);
            foreach (float a in new[] { 40f, -40f }) Around(kit, a, RoomR - 0.3f, () => Banner(kit, V(0, 3.25f, 0.12f), 0f, 1.2f, 2f, "A8322A", "F2B731"));
        }, t =>
        {
            Guest(t, "Volcano", V(0, 0.86f, -2.95f), 0f, 1.15f);
            var elder = Inside<VillageChief>(t, "큰 화덕", V(0, 0.2f, -0.6f), 3.1f);
            elder.village = "화덕마을";
            elder.hello = new[]
            {
                "어서 와요! 나는 큰 화덕의 불을 지키는 촌장이에요.", "이 화덕이 꺼지면 온 마을이 식어 버리죠. 그래서 늘 땔감과 돌이 모자란답니다.",
                "대장간에 가면 용암 이빨 검의 설계도를 볼 수 있어요. 지친 몸은 서쪽 온천에서 녹이고요.", "괜찮다면 마을 일을 조금 도와줄래요?"
            };
            Box(t, V(0, 0.6f, -3.1f), V(2.2f, 1.2f, 2f)); Box(t, V(0, 1f, -5.6f), V(4.6f, 2f, 1.4f)); Solid(t, 90f, RoomR - 1.1f, 1.9f, 1.05f, 1.9f); Solid(t, -90f, RoomR - 0.5f, 2.5f, 2.5f, 0.7f);
            foreach (int s in new[] { -1, 1 }) { Solid(t, 143f * s, RoomR - 0.85f, 1.8f, 1.6f, 1.2f); Box(t, V(2.6f * s, 0.6f, -2f), V(0.8f, 1.3f, 0.8f)); }
            Sparks(t, V(0, 0.9f, -5.2f), V(3f, 0.4f, 0.4f), Palette.Fire, 12f, 0.09f, 1.3f, 2.4f);
            Lamp(t, V(0, 1.9f, -4f), Big.Hex("FF7A2A"), 9f, 9f);
            Lamp(t, V(0, 2.4f, -0.9f), Big.Hex("FFC08A"), 5.5f, 4f);
        }, HearthShell, "FFB46A"), "FFC996", 0.66f, "5C4444", "60403A", "562E24");

        // 큰 화덕 오른쪽 탑에 낸 문
        static GameObject ForgeDoor() => Kit.Model("Forge Door", kit =>
        {
            kit.Use("stone").Tint("4B3F49").Box(V(0, 0.02f, 0.9f), V(2.9f, 0.5f, 1.5f), default, 0.08f).Tint("5E5059").Box(V(0, -0.14f, 1.75f), V(2.5f, 0.4f, 0.8f), default, 0.08f);
            kit.Within(V(0, 0.26f, 0), 0f, () =>
            {
                kit.Use("stone").Tint("3B313A").Extrude(V(0, 0, -0.5f), Kit.ArchLine(2.5f, 3.5f, 24), 0.72f, default, 0.08f);
                for (int i = 0; i <= 8; i++) { float a = i * Mathf.PI / 8f; kit.Tint(i == 4 ? "C77B45" : i % 2 == 0 ? "86757C" : "6A5B63").Box(V(Mathf.Cos(a) * 1.16f, 2.25f + Mathf.Sin(a) * 1.16f, 0.24f), V(0.4f, i == 4 ? 0.56f : 0.42f, 0.3f), V(0, 0, a * Mathf.Rad2Deg), 0.05f); }
                kit.Within(V(0, 0, 0.12f), 0f, () => Door(kit, Vector3.zero, 1.7f, 2.95f, "7A3E2C", "2E262D"));
                foreach (int s in new[] { -1, 1 }) { kit.Use("paint").Tint("3A2C34").Tube(new[] { V(1.42f * s, 2.3f, 0.1f), V(1.5f * s, 2.35f, 0.45f), V(1.5f * s, 2.5f, 0.6f) }, q => 0.05f, 14).Tint("C77B45").Lathe(V(1.5f * s, 2.5f, 0.6f), 28, new[] { Kit.P(0, 0), Kit.P(0.1f, 0.01f), Kit.P(0.2f, 0.1f), Kit.P(0.22f, 0.18f), Kit.P(0.17f, 0.18f), Kit.P(0, 0.1f) }); kit.Fire(V(1.5f * s, 2.62f, 0.6f), 0.28f, 4 + s); }
            });
        }, true, t => Lamp(t, V(0, 3f, 1.6f), Big.Hex("FFA24A"), 8f, 5f));
    }
}
