using System.Collections.Generic;
using TinyWorld;
using UnityEngine;

namespace BasePlus
{
    /// 뼈대로 움직이는 플레이어 모델. 기존 게임이 몸 전체를 띄우고 기울이는 동안
    /// 골반에서 손끝, 머리카락까지의 움직임과 표정, 무기를 쥔 손을 맡는다.
    [DefaultExecutionOrder(200)]
    public class HeroRig : MonoBehaviour
    {
        const float BlinkSeconds = 0.13f, StrideSpeed = 11f, UsualHips = 0.84f, FlickerSeconds = 0.12f;
        const float GripUp = 0.2f, GunRaise = 0.4f;
        static readonly int FlashId = Shader.PropertyToID("_Flash");

        struct Bone
        {
            public Transform at;
            public Quaternion rest;

            public void Turn(Quaternion root, Quaternion turn)
            {
                if (at != null) at.rotation = root * turn * rest;
            }
        }

        /// 손바닥 쪽으로 굽는 손가락 마디 하나.
        struct Knuckle
        {
            public Transform at;
            public Quaternion rest;
            public Vector3 axis;
            public float grip, loose;

            public void Curl(float angle) => at.localRotation = rest * Quaternion.AngleAxis(angle, axis);
        }

        /// 머리를 따라 늦게 흔들리는 머리카락과 모자 매듭.
        class Strand
        {
            public Transform at;
            public Quaternion rest;
            public Vector3 along, tail, speed;
            public float length, limit;
        }

        [Tooltip("등에 메는 테라리움 자리")] public Vector3 back = new Vector3(0f, 0.58f, -0.45f);

        PlayerController player;
        Transform net, model, offset, pack;
        Vector3 offsetHome, hipHome;
        SkinnedMeshRenderer[] skins;
        readonly List<(SkinnedMeshRenderer skin, int shape)> lids = new List<(SkinnedMeshRenderer, int)>();
        readonly List<Knuckle> right = new List<Knuckle>(), left = new List<Knuckle>();
        readonly List<Strand> strands = new List<Strand>();
        MaterialPropertyBlock block;
        Bone hips, spine, chest, neck, head;
        Bone thighL, thighR, shinL, shinR, footL, footR, toeL, toeR;
        Bone clavL, clavR, armL, armR, foreL, foreR, handL, handR;
        Transform twistR;
        Quaternion twistRest, gripFrame;
        Vector3 gripSpot;
        bool grips;
        float sit, air, swim, gait, offGround, tall, size, blinkLeft = 2f, flash, hp;

        // 몸이 겪는 움직임: 속도, 가속, 방향 전환, 착지
        Vector3 lastSpot, velocity, tilt, tiltSpeed;
        float lastYaw, turning, dip, dipSpeed;
        bool started, wasOff;

        void Awake()
        {
            player = GetComponentInParent<PlayerController>();
            net = transform.Find("Net");
            pack = transform.parent != null ? transform.parent.Find("Back") : null;
            if (pack != null) pack.localPosition = back;
            foreach (var animator in GetComponentsInChildren<Animator>()) animator.enabled = false;
            offset = transform.parent;
            if (player != null && offset != null && offset.parent == player.model) { model = player.model; offsetHome = offset.localPosition; }
            skins = GetComponentsInChildren<SkinnedMeshRenderer>();
            block = new MaterialPropertyBlock();
            foreach (var skin in skins)
            {
                skin.updateWhenOffscreen = true;
                for (int i = 0; skin.sharedMesh != null && i < skin.sharedMesh.blendShapeCount; i++)
                {
                    string shape = skin.sharedMesh.GetBlendShapeName(i);
                    if (shape == "EYE_tozi" || shape.Contains("_biyan_")) lids.Add((skin, i));
                }
            }
            hips = Get("Bip001 Pelvis", "Hips"); spine = Get("Bip001 Spine", "Spine"); head = Get("Bip001 Head", "Head");
            chest = Get("Bip001 Spine1", "Chest"); neck = Get("Bip001 Neck", "Neck");
            thighL = Get("Bip001 L Thigh", "UpperLeg_L"); shinL = Get("Bip001 L Calf", "LowerLeg_L"); footL = Get("Bip001 L Foot", "Foot_L"); toeL = Get("Bip001 L Toe0");
            thighR = Get("Bip001 R Thigh", "UpperLeg_R"); shinR = Get("Bip001 R Calf", "LowerLeg_R"); footR = Get("Bip001 R Foot", "Foot_R"); toeR = Get("Bip001 R Toe0");
            clavL = Get("Bip001 L Clavicle", "Shoulder_L"); armL = Get("Bip001 L UpperArm", "UpperArm_L"); foreL = Get("Bip001 L Forearm", "LowerArm_L"); handL = Get("Bip001 L Hand", "Hand_L");
            clavR = Get("Bip001 R Clavicle", "Shoulder_R"); armR = Get("Bip001 R UpperArm", "UpperArm_R"); foreR = Get("Bip001 R Forearm", "LowerArm_R"); handR = Get("Bip001 R Hand", "Hand_R");
            if (hips.at == null || head.at == null || armR.at == null || handR.at == null || footL.at == null || footR.at == null)
            {
                Debug.LogWarning("HeroRig: 모델에서 필요한 뼈를 찾지 못했습니다", this);
                enabled = false;
                return;
            }
            hipHome = transform.InverseTransformPoint(hips.at.position);
            tall = Mathf.Max(0f, hipHome.y - UsualHips);
            size = hipHome.y / UsualHips;
            grips = Fingers("R", handR.at, right, true);
            Fingers("L", handL.at, left, false);
            twistR = Find("twist_forearm_R");
            if (twistR != null) twistRest = twistR.localRotation;
            Spread(ref armL, foreL.at, Vector3.left, handL.at, ref foreL, ref handL);
            Spread(ref armR, foreR.at, Vector3.right, handR.at, ref foreR, ref handR);
            Loose();
        }

        Transform Find(string name)
        {
            foreach (var t in GetComponentsInChildren<Transform>(true))
                if (t.name == name) return t;
            return null;
        }

        Bone Get(params string[] names)
        {
            // 같은 이름의 메시가 섞여 있는 모델이 있어 앞에 적은 이름부터 찾는다.
            foreach (var name in names)
            {
                var t = Find(name);
                if (t != null) return new Bone { at = t, rest = Quaternion.Inverse(transform.rotation) * t.rotation };
            }
            return default;
        }

        /// 팔을 내린 채 만든 모델도 팔을 옆으로 벌린 자세를 기준으로 삼는다.
        void Spread(ref Bone arm, Transform elbow, Vector3 side, Transform wrist, ref Bone fore, ref Bone hand)
        {
            var root = Quaternion.Inverse(transform.rotation);
            var lower = Quaternion.FromToRotation(root * (wrist.position - elbow.position), side);
            arm.rest = Quaternion.FromToRotation(root * (elbow.position - arm.at.position), side) * arm.rest;
            fore.rest = lower * fore.rest;
            hand.rest = lower * hand.rest;
        }

        /// 손가락 마디를 모으고, 손바닥의 어느 자리에 무엇을 어떤 방향으로 쥐는지 잰다.
        bool Fingers(string side, Transform hand, List<Knuckle> list, bool measure)
        {
            Transform index = Find($"Bip001 {side} Finger11"), middle = Find($"Bip001 {side} Finger21"), little = Find($"Bip001 {side} Finger41"), tip = Find($"Bip001 {side} Finger23");
            if (index == null || middle == null || little == null || tip == null) return false;
            var across = (index.position - little.position).normalized;
            var along = Vector3.ProjectOnPlane(middle.position - hand.position, across);
            float length = along.magnitude;
            along /= length;
            var palm = Vector3.Cross(along, across);
            if (Vector3.Dot(palm, tip.position - middle.position) < 0f) palm = -palm;
            var axis = Vector3.Cross(along, palm);
            void Add(string name, float grip, float loose)
            {
                var t = Find($"Bip001 {side} Finger{name}");
                if (t != null) list.Add(new Knuckle { at = t, rest = t.localRotation, axis = Quaternion.Inverse(t.rotation) * axis, grip = grip, loose = loose });
            }
            for (int i = 1; i <= 4; i++)
            {
                Add(i + "1", 42f, 16f + i * 3f);
                Add(i + "2", 62f, 18f + i * 3f);
                Add(i + "3", 48f, 10f);
            }
            Add("0", 48f, 6f); Add("01", -22f, 8f); Add("02", -38f, 8f);
            if (!measure) return true;
            var inverse = Quaternion.Inverse(hand.rotation);
            gripFrame = Quaternion.Inverse(Quaternion.LookRotation(inverse * along, inverse * across));
            gripSpot = inverse * (along * (length * 0.8f) + palm * (length * 0.5f));
            return true;
        }

        void Loose()
        {
            foreach (var t in GetComponentsInChildren<Transform>(true))
            {
                if (!t.name.StartsWith("Hair") && !t.name.StartsWith("HatC")) continue;
                if (t.GetComponent<Renderer>() != null || t.parent == null) continue;
                var end = t.childCount > 0 ? t.GetChild(0).position - t.position : t.position - t.parent.position;
                if (t.name == "HatC_A001" || end.sqrMagnitude < 1e-6f) end = Vector3.down * (0.05f * hipHome.y);
                strands.Add(new Strand { at = t, rest = t.localRotation, along = Quaternion.Inverse(t.rotation) * end.normalized, length = end.magnitude, tail = t.position + end, limit = (t.name.StartsWith("HatC") ? 11f : t.name.StartsWith("HairF") ? 3.5f : 5f) * Mathf.Deg2Rad });
            }
        }

        void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (dt > 0f && player != null)
                Step(Time.time, Mathf.Min(dt, 0.05f), player.RunBlend, player.Mount != null, player.Swimming, player.Grounded);
            Blink(dt);
            Flash(dt);
        }

        void Step(float time, float dt, float run, bool riding, bool swims, bool grounded)
        {
            swims &= !riding;
            // 내리막에서는 땅에 닿은 판정이 한두 프레임씩 끊긴다. 그때마다 점프 자세가 섞이지 않게 잠깐 기다린다.
            offGround = riding || swims || grounded ? 0f : offGround + dt;
            bool off = offGround > FlickerSeconds;
            bool surfing = riding && player.Surfing;
            sit = Mathf.MoveTowards(sit, riding && !surfing ? 1f : 0f, 6f * dt);
            air = Mathf.Lerp(air, off ? 1f : 0f, 1f - Mathf.Exp(-12f * dt));
            swim = Mathf.MoveTowards(swim, swims ? Mathf.Clamp01(run * 2f) : 0f, 4f * dt);
            gait = Mathf.Lerp(gait, run, 1f - Mathf.Exp(-14f * dt));
            Feel(dt, off);
            float walk = gait * (1f - sit) * (1f - air) * (1f - swim);
            Carry(time, walk, run, riding);
            Pose(time, surfing ? 0f : walk, surfing);
            Sway(dt);
        }

        /// 달리기 시작하고 멈추고 방향을 트는 힘이 몸을 기울이고, 착지가 무릎을 굽힌다.
        void Feel(float dt, bool off)
        {
            var body = player.transform;
            var moved = body.position - lastSpot;
            float yaw = body.eulerAngles.y;
            if (!started || moved.sqrMagnitude > 9f) { started = true; moved = Vector3.zero; velocity = Vector3.zero; lastYaw = yaw; }
            lastSpot = body.position;
            var before = velocity;
            velocity = Vector3.Lerp(velocity, moved / dt, 1f - Mathf.Exp(-18f * dt));
            var push = Quaternion.Inverse(body.rotation) * (velocity - before) / dt;
            push.y = 0f;
            Spring(ref tilt, ref tiltSpeed, Vector3.ClampMagnitude(push * 0.28f, 14f), 130f, 14f, dt);
            turning = Mathf.Lerp(turning, Mathf.Clamp(Mathf.DeltaAngle(lastYaw, yaw) / dt, -400f, 400f), 1f - Mathf.Exp(-9f * dt));
            lastYaw = yaw;
            if (wasOff && !off) dipSpeed += Mathf.Clamp(-before.y, 2f, 14f) * 0.16f;
            wasOff = off;
            dipSpeed += (-190f * dip - 17f * dipSpeed) * dt;
            dip = Mathf.Clamp(dip + dipSpeed * dt, -0.03f, 0.16f);
        }

        static void Spring(ref Vector3 value, ref Vector3 speed, Vector3 target, float pull, float drag, float dt)
        {
            speed += ((target - value) * pull - speed * drag) * dt;
            value += speed * dt;
        }

        /// 기존 게임이 주는 몸 전체의 움직임을 이 모델의 키와 걸음에 맞춘다. 등짐도 함께 움직인다.
        void Carry(float time, float walk, float run, bool riding)
        {
            if (model == null) return;
            float wave = Mathf.Sin(time * StrideSpeed);
            // 바닥에서 꺾이던 통통거림을 없애고, 다리가 벌어질 때 몸이 내려가게 한다.
            float bob = -Mathf.Abs(wave) * (riding ? 0.07f : 0.13f) * run;
            bob += riding ? wave * wave * 0.07f * run : (0.05f - 0.12f * wave * wave) * tall * walk;
            var up = Vector3.up;
            var shift = up * (bob - tall * (1.2f * swim + 0.95f * sit * (1f - swim)));
            // 좌우로 통째로 기우뚱하는 대신 골반과 어깨가 따로 기운다.
            var roll = Quaternion.Euler(0f, 0f, wave * -4f * run);
            var lean = model.localRotation * roll;
            // 구르거나 헤엄칠 때 키 큰 몸은 더 높은 허리를 중심으로 돈다.
            shift += (up - lean * up) * tall;
            offset.localRotation = roll;
            offset.localPosition = Quaternion.Inverse(model.localRotation) * (lean * offsetHome + shift);
        }

        void Pose(float time, float walk, bool surfing)
        {
            var root = transform.rotation;
            float phase = time * StrideSpeed, wave = Mathf.Sin(phase), step = Mathf.Cos(phase), kick = Mathf.Sin(time * 9f) * 12f * swim;
            float late = Mathf.Sin(phase - 0.35f), beat = Mathf.Cos(phase * 2f), beatLate = Mathf.Cos(phase * 2f - 0.9f);
            float still = (1f - walk) * (1f - swim) * (1f - air), stand = still * (1f - sit);
            float breath = Mathf.Sin(time * 2.4f), shift = Mathf.Sin(time * 0.95f) * stand;
            float bank = Mathf.Clamp(turning * -0.035f, -11f, 11f) * (1f - swim);
            float fall = Mathf.Clamp(-velocity.y / 12f, -0.6f, 1f) * air;
            var swing = Swing(out float strike);
            float surf = surfing ? 1f : 0f;

            // 골반: 디딘 다리 쪽으로 무게를 옮기며, 드는 다리 쪽이 내려간다. 서 있을 때는 짝다리로 천천히 무게를 바꾼다.
            var hipTurn = Quaternion.Euler(walk * (2f + beat * -2f) + tilt.z * 0.35f, wave * -9f * walk + swing.y * 0.3f, step * -5f * walk + shift * -3.5f + bank * 0.4f);
            var hipMove = new Vector3(step * -0.045f * walk + shift * 0.05f, -0.012f * stand * (1f + breath * 0.5f) - Mathf.Abs(shift) * 0.008f - dip - strike * 0.03f - surf * 0.052f, strike * 0.03f) * size;
            // 허리와 가슴은 골반과 반대로 비틀리고, 위로 갈수록 조금씩 늦게 따라온다.
            var low = Quaternion.Euler(breath * still + walk * (3f + beat * 1.5f) + tilt.z * 0.7f + swing.x * 0.4f + sit * 4f - fall * 6f, wave * 2f * walk + swing.y * 0.6f, step * 1.5f * walk + shift * 2f + bank * 0.7f - tilt.x * 0.5f);
            var high = Quaternion.Euler(breath * 2.4f * still + walk * (6f + beatLate * 3f) + tilt.z + swing.x + sit * 3f - fall * 8f, late * 13f * walk + shift * 2f + swing.y, step * 4f * walk + shift * 3.5f + bank - tilt.x * 0.8f);
            // 머리는 앞을 보며 걸음마다 살짝 끄덕이고, 도는 쪽을 먼저 바라본다. 서 있을 때는 주위를 둘러본다.
            float gazeX = (Mathf.PerlinNoise(time * 0.37f, 3.7f) - 0.5f) * 44f * still, gazeY = (Mathf.PerlinNoise(8.1f, time * 0.31f) - 0.5f) * 14f * still;
            var gaze = Quaternion.Euler(gazeY - walk * (7f - beatLate * 3f) - swim * 52f + fall * 12f - breath * still + tilt.z * -0.3f + strike * 4f, gazeX + late * -3f * walk + Mathf.Clamp(turning * 0.07f, -24f, 24f) + swing.y * 0.4f, step * -2.5f * walk + shift * -2f + bank * 0.35f);

            hips.Turn(root, Quaternion.identity);
            hips.at.position = transform.TransformPoint(hipHome);
            float tuck = Mathf.Clamp(velocity.y / 9f, 0f, 1f) * air;
            Leg(root, thighL, shinL, footL, toeL, hipTurn, hipMove, -1f, Thigh(wave, walk) - air * 20f - tuck * 22f + kick, Knee(phase, walk) + tuck * 26f);
            Leg(root, thighR, shinR, footR, toeR, hipTurn, hipMove, 1f, Thigh(-wave, walk) + air * 10f - kick, Knee(phase + Mathf.PI, walk) + tuck * 12f);

            if (surfing)
            {
                low *= Quaternion.Euler(5f, -20f, 0f);
                high *= Quaternion.Euler(7f, -30f, 0f);
                gaze *= Quaternion.Euler(-5f, -52f, 0f);
            }
            spine.Turn(root, low);
            chest.Turn(root, high);
            neck.Turn(root, Quaternion.Slerp(high, gaze, 0.45f));
            head.Turn(root, gaze);
            if (pack != null) Wear(low, high);

            // 어깨는 숨과 걸음에 맞춰 오르내리고 팔이 나가는 쪽으로 밀린다.
            float shrug = breath * 2.5f * still + walk * beatLate * 4f + air * 8f + fall * 6f;
            clavL.Turn(root, high * Quaternion.Euler(0f, late * 9f * walk, -shrug));
            clavR.Turn(root, high * Quaternion.Euler(0f, late * 9f * walk, shrug));
            float drift = Mathf.Sin(time * 2.4f - 0.8f) * 2.5f * still, flick = Mathf.Sin(phase - 1.1f) * walk;
            Arm(root, high, armL, foreL, handL, -1f, late * -36f * walk - sit * 40f + drift + strike * 26f + tilt.z * 1.4f - swim * (140f + Mathf.Sin(time * 4.5f) * 30f),
                68f - surf * 48f - walk * 4f - air * 34f - fall * 26f + drift - Mathf.Abs(bank) - strike * 14f, 16f + walk * (50f - late * 18f) + air * 10f, 6f + flick * 16f);
            Arm(root, high, armR, foreR, handR, 1f, late * 30f * walk - sit * 40f, 68f - surf * 48f - air * 20f, 16f + walk * 46f, 0f);
            foreach (var k in left) k.Curl(k.loose * (1f + walk * 0.9f + sit * 0.6f - swim * 0.8f - air * 0.5f) + drift);
            Hold(root, high, late * walk, strike);
        }

        /// 잠자리채를 휘두르는 만큼 허리와 어깨가 함께 돌아간다.
        Vector3 Swing(out float strike)
        {
            strike = 0f;
            if (net == null || !net.gameObject.activeInHierarchy) return Vector3.zero;
            var tip = net.localRotation * Vector3.up;
            strike = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.85f, 0.25f, tip.y));
            float side = Mathf.Atan2(tip.x, Mathf.Max(0.2f, tip.z)) * Mathf.Rad2Deg;
            return new Vector3(9f, Mathf.Clamp(side * 0.35f, -26f, 26f), 0f) * strike;
        }

        /// 등에 멘 테라리움이 어깨를 따라 돈다.
        void Wear(Quaternion low, Quaternion high)
        {
            var turn = Quaternion.Slerp(low, high, 0.6f);
            var waist = Quaternion.Inverse(transform.rotation) * (spine.at.position - transform.position);
            pack.localRotation = turn;
            pack.localPosition = waist + turn * (back - new Vector3(0f, hipHome.y * 1.09f, 0f));
        }

        /// 양수가 뒤쪽이다. 달릴 때 다리는 뒤보다 앞으로 조금 더 나간다.
        static float Thigh(float wave, float walk) => (wave * 30f - 12f) * walk;

        /// 다리를 앞으로 옮기는 동안 무릎이 굽었다가 끊김 없이 펴진다.
        static float Knee(float phase, float walk)
        {
            float lift = 0.5f - 0.5f * Mathf.Cos(phase);
            return (14f + lift * lift * 66f) * walk;
        }

        /// 골반이 흔들려도 발은 제자리를 디딘다. 골반이 바로 선 자세로 발 자리를 정한 뒤 다리를 다시 맞춘다.
        void Leg(Quaternion root, Bone thigh, Bone shin, Bone foot, Bone toe, Quaternion hipTurn, Vector3 hipMove, float side, float pitch, float knee)
        {
            float bend = knee + sit * 54f + air * 34f + swim * 12f, raise = pitch - sit * 50f;
            bool surfing = player != null && player.Surfing;
            if (surfing) { raise = -14f; bend = 28f; }
            var upper = Quaternion.Euler(raise, 0f, side * (surfing ? 12f : 5f * sit));
            hips.at.position = transform.TransformPoint(hipHome);
            hips.Turn(root, Quaternion.identity);
            thigh.Turn(root, upper);
            shin.Turn(root, upper * Quaternion.Euler(bend, 0f, 0f));
            var spot = foot.at.position;
            hips.at.position = transform.TransformPoint(hipHome + hipMove);
            hips.Turn(root, hipTurn);
            thigh.Turn(root, upper);
            shin.Turn(root, upper * Quaternion.Euler(bend, 0f, 0f));
            Bend(thigh.at, shin.at, foot.at, spot, root * upper * Vector3.forward);
            // 발은 정강이를 절반만 따라가 디딜 때 바닥과 나란해지고, 밀어낼 때 발끝이 꺾인다.
            float tread = (raise + bend) * Mathf.Lerp(0.55f, 1f, swim);
            foot.Turn(root, Quaternion.Euler(tread, 0f, 0f));
            if (toe.at != null) toe.Turn(root, Quaternion.Euler(tread - Mathf.Clamp(tread, 0f, 28f) * (1f - swim), 0f, 0f));
        }

        static void Arm(Quaternion root, Quaternion body, Bone arm, Bone fore, Bone hand, float side, float pitch, float down, float elbow, float wrist)
        {
            var upper = body * Quaternion.Euler(pitch, 0f, -side * down);
            arm.Turn(root, upper);
            fore.Turn(root, upper * Quaternion.Euler(0f, -side * elbow, 0f));
            hand.Turn(root, upper * Quaternion.Euler(0f, -side * (elbow + wrist), 0f));
        }

        /// 두 마디를 굽혀 끝을 목표에 댄다. toward는 관절이 튀어나올 방향이다.
        static void Bend(Transform upper, Transform lower, Transform end, Vector3 target, Vector3 toward)
        {
            Vector3 from = upper.position, joint = lower.position;
            float a = Vector3.Distance(from, joint), b = Vector3.Distance(joint, end.position);
            var way = target - from;
            float far = Mathf.Clamp(way.magnitude, Mathf.Abs(a - b) + 0.01f, (a + b) * 0.999f);
            way.Normalize();
            float along = (a * a + far * far - b * b) / (2f * far);
            var side = Vector3.ProjectOnPlane(toward, way).normalized;
            var bent = from + way * along + side * Mathf.Sqrt(Mathf.Max(0f, a * a - along * along));
            upper.rotation = Quaternion.FromToRotation(joint - from, bent - from) * upper.rotation;
            lower.rotation = Quaternion.FromToRotation(end.position - lower.position, from + way * far - lower.position) * lower.rotation;
        }

        /// 오른손이 손잡이를 감싸 쥔다. 손목이 손잡이에 맞춰 돌고 손가락이 그 둘레로 굽는다.
        void Hold(Quaternion root, Quaternion body, float pump, float strike)
        {
            bool holding = net != null && net.gameObject.activeInHierarchy;
            foreach (var k in right) k.Curl(holding ? k.grip : k.loose);
            if (!holding) return;
            // 무기도 팔과 함께 앞뒤로 흔들린다. 기존 코드가 매 프레임 제자리로 돌려놓은 뒤에 더한다.
            var stock = net.childCount > 0 ? net.GetChild(net.childCount - 1).Find("Grip") : null;
            var waist = Quaternion.Inverse(root) * (spine.at.position - transform.position);
            float free = 1f - strike;
            var home = net.localPosition + (stock != null ? Vector3.up * GunRaise : Vector3.zero);
            net.localPosition = waist + body * (home - new Vector3(0f, hipHome.y * 1.09f, 0f)) + new Vector3(0f, Mathf.Abs(pump) * 0.05f, pump * -0.12f * size * 0.5f) * free;
            net.localRotation = Quaternion.Slerp(Quaternion.identity, body, 0.6f) * Quaternion.Euler(pump * 7f * free, 0f, 0f) * net.localRotation;
            var spot = stock != null ? stock.position : net.TransformPoint(0f, GripUp, 0f);
            var handle = stock != null ? stock.up : net.up;
            var toward = root * body * new Vector3(0.55f, -1f, -0.55f);
            if (!grips)
            {
                Bend(armR.at, foreR.at, handR.at, spot, toward);
                return;
            }
            var hand = handR.at;
            var reach = spot - armR.at.position;
            var turn = hand.rotation;
            for (int i = 0; i < 3; i++)
            {
                var fingers = Vector3.ProjectOnPlane(reach.normalized + root * new Vector3(-0.15f, -0.45f, 0.55f), handle);
                turn = Quaternion.LookRotation(fingers, handle) * gripFrame;
                Bend(armR.at, foreR.at, hand, spot - turn * gripSpot, toward);
                reach = hand.position - foreR.at.position;
            }
            // 손목만 비틀리지 않게 아래팔이 함께 돈다.
            var line = reach.normalized;
            var rolled = turn * Quaternion.Inverse(hand.rotation);
            float twist = Vector3.SignedAngle(Vector3.ProjectOnPlane(hand.forward, line), Vector3.ProjectOnPlane(rolled * hand.forward, line), line);
            foreR.at.rotation = Quaternion.AngleAxis(twist * 0.7f, line) * foreR.at.rotation;
            if (twistR != null)
            {
                twistR.localRotation = twistRest;
                twistR.rotation = Quaternion.AngleAxis(twist * -0.35f, line) * twistR.rotation;
            }
            hand.rotation = turn;
            // 팔이 닿지 않는 자세에서도 무기가 손에서 떨어지지 않는다.
            net.position += hand.position + turn * gripSpot - spot;
        }

        /// 머리카락과 모자 매듭이 몸보다 늦게 따라온다.
        void Sway(float dt)
        {
            var moved = velocity * dt;
            foreach (var s in strands)
            {
                s.at.localRotation = s.rest;
                var from = s.at.position;
                var way = s.at.rotation * s.along;
                var goal = from + way * s.length;
                if ((s.tail - goal).sqrMagnitude > s.length * s.length * 16f) { s.tail = goal; s.speed = Vector3.zero; }
                // 달리는 속도는 거의 덜어 내고 마디마다 꺾이는 폭도 좁혀, 앞머리가 얼굴을 덮지 않게 한다.
                var before = s.tail + moved * 0.97f;
                s.speed += ((goal - before) * 190f - s.speed * 13f) * dt;
                var tail = before + s.speed * dt;
                way = Vector3.RotateTowards(way, tail - from, s.limit, 0f);
                s.tail = from + way.normalized * s.length;
                s.speed = Vector3.ClampMagnitude((s.tail - before) / dt, 6f);
                s.at.rotation = Quaternion.FromToRotation(s.at.rotation * s.along, way) * s.at.rotation;
            }
        }

        void Blink(float dt)
        {
            blinkLeft -= dt;
            if (blinkLeft <= -BlinkSeconds) blinkLeft = Random.Range(2f, 5f);
            foreach (var (skin, shape) in lids) skin.SetBlendShapeWeight(shape, blinkLeft < 0f ? 100f : 0f);
        }

        /// 기존 피격 반짝임은 뼈대 모델을 모르므로 여기서 같은 세기로 켠다.
        void Flash(float dt)
        {
            if (player == null) return;
            if (player.Hp < hp - 0.5f) flash = 1f;
            hp = player.Hp;
            if (flash <= 0f) return;
            flash = Mathf.Max(0f, flash - Time.unscaledDeltaTime * 7f);
            block.SetFloat(FlashId, flash * 0.5f);
            foreach (var skin in skins) skin.SetPropertyBlock(flash > 0f ? block : null);
        }
    }
}
