using UnityEngine;

namespace BasePlus
{
    /// 다리가 풀려 엎어지고, 손으로 땅을 짚고 무릎을 세워 일어나는 동작. 손발이 디딘 자리를 정해 두고 팔다리를 거기에 맞춘다.
    public partial class HeroRig
    {
        /// 누운 골반이 선 자리에서 떨어진 거리. 일어날 때는 짚은 무릎과 디딘 발이 선 자리에 오도록 조금 뒤에 눕는다.
        const float LieAhead = 0.34f, WakeBehind = -0.04f;

        /// 한 순간의 자세. 자리는 몸 크기를 1로 보고 선 자리에서 잰다(x는 바깥쪽, y는 위, z는 앞). 각도는 앞으로 숙인 정도다.
        struct Still
        {
            public float at, pelvis, waist, chest, head;
            public Vector3 hip, handL, handR, footL, footR;
            /// 뒤꿈치가 들린 각도와, 손바닥을 바닥에 댄 정도
            public float soleL, soleR, palmL, palmR;

            public Still(float at, Vector3 hip, float pelvis, float waist, float chest, float head, Vector3 handL, Vector3 handR, float palmL, float palmR, Vector3 footL, Vector3 footR, float soleL, float soleR)
            {
                (this.at, this.hip, this.pelvis, this.waist, this.chest, this.head) = (at, hip, pelvis, waist, chest, head);
                (this.handL, this.handR, this.palmL, this.palmR) = (handL, handR, palmL, palmR);
                (this.footL, this.footR, this.soleL, this.soleR) = (footL, footR, soleL, soleR);
            }
        }

        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        static readonly Still[] Falling =
        {
            // 맞은 듯 뒤로 휘청하고
            new Still(0f, V(0f, 0.84f, 0f), 0f, 0f, 0f, 0f, V(0.27f, 0.72f, 0.05f), V(0.27f, 0.72f, 0.05f), 0f, 0f, V(0.09f, 0.09f, 0f), V(0.09f, 0.09f, 0f), 0f, 0f),
            new Still(0.2f, V(0f, 0.79f, -0.04f), -4f, -6f, -10f, -14f, V(0.36f, 0.8f, 0.1f), V(0.36f, 0.76f, 0.06f), 0f, 0f, V(0.09f, 0.09f, 0f), V(0.09f, 0.09f, 0f), 0f, 0f),
            // 다리가 풀려 팔을 늘어뜨린 채 앞으로 쏟아진다
            new Still(0.44f, V(0f, 0.58f, 0.06f), 18f, 26f, 34f, 46f, V(0.3f, 0.44f, 0.2f), V(0.3f, 0.4f, 0.16f), 0f, 0f, V(0.09f, 0.1f, -0.05f), V(0.09f, 0.1f, -0.03f), 28f, 24f),
            new Still(0.6f, V(0f, 0.3f, 0.2f), 54f, 60f, 66f, 58f, V(0.34f, 0.24f, 0.56f), V(0.33f, 0.22f, 0.5f), 0f, 0f, V(0.1f, 0.11f, -0.3f), V(0.1f, 0.11f, -0.27f), 60f, 58f),
            // 철푸덕 엎어져 살짝 튀었다가 가라앉는다
            new Still(0.72f, V(0f, 0.08f, 0.34f), 87f, 90f, 91f, 82f, V(0.4f, 0.05f, 0.76f), V(0.4f, 0.05f, 0.72f), 1f, 1f, V(0.13f, 0.08f, -0.38f), V(0.14f, 0.08f, -0.37f), 78f, 78f),
            new Still(0.8f, V(0f, 0.115f, 0.34f), 86f, 86f, 85f, 78f, V(0.4f, 0.06f, 0.76f), V(0.4f, 0.06f, 0.72f), 1f, 1f, V(0.13f, 0.08f, -0.38f), V(0.14f, 0.08f, -0.37f), 78f, 78f),
            new Still(0.88f, V(0f, 0.08f, 0.34f), 86f, 89f, 90f, 86f, V(0.4f, 0.04f, 0.76f), V(0.4f, 0.04f, 0.72f), 1f, 1f, V(0.14f, 0.07f, -0.39f), V(0.16f, 0.07f, -0.37f), 78f, 78f),
            new Still(1f, V(0f, 0.08f, 0.34f), 86f, 89f, 90f, 86f, V(0.4f, 0.04f, 0.76f), V(0.4f, 0.04f, 0.72f), 1f, 1f, V(0.14f, 0.07f, -0.39f), V(0.16f, 0.07f, -0.37f), 78f, 78f),
        };

        static readonly Still[] Rising =
        {
            // 두 손을 가슴 옆에 짚고 고개를 든다
            new Still(0f, V(0f, 0.08f, -0.04f), 86f, 89f, 90f, 84f, V(0.27f, 0.04f, 0.22f), V(0.27f, 0.04f, 0.22f), 1f, 1f, V(0.12f, 0.07f, -0.76f), V(0.12f, 0.07f, -0.76f), 78f, 78f),
            new Still(0.16f, V(0f, 0.1f, -0.06f), 82f, 76f, 68f, 46f, V(0.24f, 0.04f, 0.22f), V(0.24f, 0.04f, 0.22f), 1f, 1f, V(0.11f, 0.08f, -0.74f), V(0.11f, 0.08f, -0.74f), 74f, 74f),
            // 팔로 밀며 무릎을 배 밑으로 끌어와 엎드린다
            new Still(0.34f, V(0f, 0.35f, -0.16f), 70f, 72f, 74f, 58f, V(0.22f, 0.04f, 0.22f), V(0.22f, 0.04f, 0.22f), 1f, 1f, V(0.1f, 0.11f, -0.58f), V(0.1f, 0.11f, -0.58f), 62f, 62f),
            new Still(0.43f, V(0f, 0.36f, -0.19f), 66f, 69f, 70f, 56f, V(0.22f, 0.04f, 0.22f), V(0.22f, 0.04f, 0.22f), 1f, 1f, V(0.1f, 0.11f, -0.58f), V(0.1f, 0.11f, -0.58f), 62f, 62f),
            // 왼발을 앞에 딛고 무릎에 손을 얹는다. 오른손은 아직 땅을 짚는다
            new Still(0.58f, V(0.02f, 0.37f, -0.2f), 50f, 60f, 66f, 44f, V(0.15f, 0.56f, 0.07f), V(0.2f, 0.04f, 0.2f), 0.5f, 1f, V(0.12f, 0.09f, 0.04f), V(0.1f, 0.11f, -0.59f), 0f, 62f),
            // 한쪽 무릎을 꿇은 채 윗몸을 세운다
            new Still(0.7f, V(0.01f, 0.38f, -0.18f), 20f, 32f, 38f, 20f, V(0.15f, 0.57f, 0.08f), V(0.2f, 0.36f, 0.06f), 0.5f, 0f, V(0.12f, 0.09f, 0.04f), V(0.1f, 0.11f, -0.59f), 0f, 62f),
            // 무릎을 누르며 일어선다
            new Still(0.83f, V(0f, 0.61f, -0.08f), 22f, 32f, 38f, 18f, V(0.15f, 0.54f, 0.2f), V(0.24f, 0.46f, 0.12f), 0.5f, 0f, V(0.11f, 0.09f, 0.03f), V(0.1f, 0.12f, -0.3f), 0f, 44f),
            new Still(0.93f, V(0f, 0.78f, -0.02f), 8f, 12f, 14f, 6f, V(0.25f, 0.68f, 0.12f), V(0.26f, 0.68f, 0.08f), 0f, 0f, V(0.1f, 0.09f, 0.01f), V(0.1f, 0.09f, 0f), 0f, 2f),
            new Still(1f, V(0f, 0.84f, 0f), 0f, 2f, 2f, 0f, V(0.27f, 0.72f, 0.05f), V(0.27f, 0.72f, 0.05f), 0f, 0f, V(0.09f, 0.09f, 0f), V(0.09f, 0.09f, 0f), 0f, 0f),
        };

        Bone[] body;
        Quaternion[] was;

        /// 잠자리채는 쓰러지면서 사라지고, 다 일어날 때쯤 다시 손에 쥔다.
        float Armed => faint.rising ? Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.88f, 1f, faint.act)) : 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, 0.2f, faint.act));

        /// 앞뒤 자세 사이를 끊기지 않게 잇는다. 몸통은 네 자세를 지나는 곡선으로, 손발은 디딘 자리에서 미끄러지지 않게 둘 사이만 잇는다.
        static Still Between(Still[] keys, float t)
        {
            int i = 0;
            while (i < keys.Length - 2 && t > keys[i + 1].at) i++;
            Still z = keys[Mathf.Max(0, i - 1)], a = keys[i], b = keys[i + 1], c = keys[Mathf.Min(keys.Length - 1, i + 2)];
            float gap = b.at - a.at, u = Mathf.Clamp01((t - a.at) / gap), u2 = u * u, u3 = u2 * u, step = Mathf.SmoothStep(0f, 1f, u);
            float into = (b.at - z.at) > 0f ? gap / (b.at - z.at) : 0f, outof = (c.at - a.at) > 0f ? gap / (c.at - a.at) : 0f;
            float Curve(float o, float p, float q, float r) => (2f * u3 - 3f * u2 + 1f) * p + (u3 - 2f * u2 + u) * (q - o) * into + (3f * u2 - 2f * u3) * q + (u3 - u2) * (r - p) * outof;
            Vector3 Tread(Vector3 from, Vector3 to)
            {
                // 옮겨 디딜 때는 바닥을 끌지 않고 살짝 든다.
                float far = new Vector2(to.x - from.x, to.z - from.z).magnitude;
                return Vector3.Lerp(from, to, step) + Vector3.up * (Mathf.Sin(u * Mathf.PI) * Mathf.Min(0.07f, Mathf.Max(0f, far - 0.06f) * 0.3f));
            }
            var hip = new Vector3(Curve(z.hip.x, a.hip.x, b.hip.x, c.hip.x), Mathf.Max(0.07f, Curve(z.hip.y, a.hip.y, b.hip.y, c.hip.y)), Curve(z.hip.z, a.hip.z, b.hip.z, c.hip.z));
            return new Still(t, hip, Curve(z.pelvis, a.pelvis, b.pelvis, c.pelvis), Curve(z.waist, a.waist, b.waist, c.waist), Curve(z.chest, a.chest, b.chest, c.chest), Curve(z.head, a.head, b.head, c.head),
                Tread(a.handL, b.handL), Tread(a.handR, b.handR), Mathf.Lerp(a.palmL, b.palmL, step), Mathf.Lerp(a.palmR, b.palmR, step),
                Tread(a.footL, b.footL), Tread(a.footR, b.footR), Mathf.Lerp(a.soleL, b.soleL, step), Mathf.Lerp(a.soleR, b.soleR, step));
        }

        void Act(float time)
        {
            float t = faint.act;
            // 머리카락이 늘어지는 정도와 그림자는 누운 만큼 따라간다.
            faint.weight = faint.rising ? 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.1f, 0.5f, t)) : Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.5f, 0.9f, t));
            // 한쪽 끝은 서 있는 자세, 다른 쪽 끝은 누운 자세에 이어진다. 가운데에서는 모두 가려져 있어 바꿔도 보이지 않는다.
            if (faint.rising == t < 0.5f) Lie(time, 1f);
            else if (model != null) model.localScale = Vector3.one;
            float full = faint.rising ? Mathf.SmoothStep(0f, 1f, t / 0.14f) * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.86f, 1f, t)))
                : Mathf.SmoothStep(0f, 1f, t / 0.14f) * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.74f, 0.98f, t)));
            if (full <= 0f) return;

            body ??= new[] { hips, waist, spine, chest, neck, head, clavL, clavR, armL, foreL, handL, armR, foreR, handR, thighL, shinL, footL, toeL, thighR, shinR, footR, toeR };
            was ??= new Quaternion[body.Length];
            for (int i = 0; i < body.Length; i++) if (body[i].at != null) was[i] = body[i].at.rotation;
            var hipWas = hips.at.position;

            var pose = Between(faint.rising ? Rising : Falling, t);
            var root = Quaternion.LookRotation(faint.heading);
            var ground = player.transform.position + Vector3.up * (faint.height - 0.06f);
            Vector3 Spot(Vector3 at, float side) => ground + root * new Vector3(at.x * side, at.y, at.z) * wide;
            var low = Quaternion.Euler(pose.waist, 0f, 0f);
            var high = Quaternion.Euler(pose.chest, 0f, 0f);
            var face = Quaternion.Euler(pose.head, 0f, 0f);
            hips.at.position = Spot(pose.hip, 1f);
            hips.Turn(root, Quaternion.Euler(pose.pelvis, 0f, 0f));
            waist.Turn(root, Quaternion.Euler(pose.pelvis, 0f, 0f));
            spine.Turn(root, low); chest.Turn(root, high);
            neck.Turn(root, Quaternion.Slerp(high, face, 0.5f)); head.Turn(root, face);
            clavL.Turn(root, high); clavR.Turn(root, high);

            void Limb(Bone arm, Bone fore, Bone hand, float side, Vector3 at, float palm)
            {
                Arm(root, high, arm, fore, hand, side, 0f, 70f, 14f, 0f);
                Bend(arm.at, fore.at, hand.at, Spot(at, side), root * new Vector3(side * 0.8f, 0.1f, -0.7f));
                var loose = fore.at.rotation * Quaternion.Inverse(fore.rest) * hand.rest;
                var flat = root * Quaternion.Euler(0f, side * -76f, 0f) * hand.rest;
                hand.at.rotation = Quaternion.Slerp(loose, flat, palm);
            }
            Limb(armL, foreL, handL, -1f, pose.handL, pose.palmL);
            Limb(armR, foreR, handR, 1f, pose.handR, pose.palmR);

            void Support(Bone thigh, Bone shin, Bone foot, Bone toe, float side, Vector3 at, float sole)
            {
                thigh.Turn(root, Quaternion.Euler(-20f, 0f, 0f)); shin.Turn(root, Quaternion.Euler(20f, 0f, 0f));
                Bend(thigh.at, shin.at, foot.at, Spot(at, side), root * new Vector3(side * 0.12f, -0.2f, 1f));
                foot.Turn(root, Quaternion.Euler(sole, side * 6f, 0f));
                // 무릎을 꿇으면 발끝은 꺾여서 땅을 딛는다.
                if (toe.at != null) toe.Turn(root, Quaternion.Euler(sole > 68f ? sole : sole * 0.3f, side * 6f, 0f));
            }
            Support(thighL, shinL, footL, toeL, -1f, pose.footL, pose.soleL);
            Support(thighR, shinR, footR, toeR, 1f, pose.footR, pose.soleR);
            foreach (var k in left) k.Curl(k.loose * (1f - 0.8f * pose.palmL * full));
            foreach (var k in right) k.Curl(Mathf.Lerp(k.loose, k.grip, Armed) * (1f - 0.8f * pose.palmR * full));

            if (full < 1f)
            {
                hips.at.position = Vector3.Lerp(hipWas, hips.at.position, full);
                for (int i = 0; i < body.Length; i++) if (body[i].at != null) was[i] = Quaternion.Slerp(was[i], body[i].at.rotation, full);
                for (int i = 0; i < body.Length; i++) if (body[i].at != null) body[i].at.rotation = was[i];
            }
            if (waist.at != null) waist.at.position = hips.at.position;
            if (pack == null) return;
            var trunk = chest.at.rotation * Quaternion.Inverse(chest.rest);
            pack.rotation = trunk;
            pack.position = chest.at.position + trunk * ((back - chestHome) * bodyScale);
        }
    }
}
