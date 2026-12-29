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
        const float BlinkSeconds = 0.13f, StrideSpeed = 11f, Cadence = StrideSpeed * 1.08f, UsualHips = 0.84f, FlickerSeconds = 0.12f;
        const float GripUp = 0.2f, GunRaise = 0.4f, Rump = 0.1f, SkimHeight = 0.38f;
        // 물에 뜬 몸이 원래 높이보다 잠기는 깊이. 제자리에서는 어깨까지, 헤엄칠 때는 등까지 잠긴다.
        const float TreadDepth = 0.75f, SwimDepth = 0.44f, StrokeSeconds = 1.15f, SwimFlat = 12f, RollSeconds = 0.44f;
        // 평영에서 손이 어깨를 중심으로 지나는 자리. x는 바깥쪽, y는 머리 쪽, z는 배 쪽이다.
        static readonly Vector3[] Breast =
        {
            new Vector3(0.12f, 0.88f, 0.1f), new Vector3(0.12f, 0.89f, 0.08f), new Vector3(0.18f, 0.87f, 0.08f), new Vector3(0.4f, 0.75f, 0.12f),
            new Vector3(0.62f, 0.4f, 0.2f), new Vector3(0.44f, 0.02f, 0.36f), new Vector3(0f, 0.14f, 0.38f), new Vector3(0.06f, 0.56f, 0.24f),
        };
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

        /// 발 하나가 디딘 바닥.
        class Step
        {
            public float lift, floor;
            public Vector3 normal = Vector3.up, spot;
        }

        [Tooltip("등에 메는 테라리움 자리")] public Vector3 back = new Vector3(0f, 0.58f, -0.45f);
        [Tooltip("등에 멘 테라리움의 크기")] public float packScale = 1f;

        [Tooltip("플레이어의 크기. 충돌 범위와 등짐도 함께 바뀐다")] public float bodyScale = 0.8f;

        PlayerController player;
        // wide는 세계에서 잰 몸의 크기, showcase는 시작 화면에서 등짐을 원래 크기로 보여 주는 정도
        float wide, showcase = 1f;
        Transform net, model, offset, pack;
        Vector3 offsetHome, hipHome, chestHome;
        readonly Step stepL = new Step(), stepR = new Step();
        static readonly RaycastHit[] hits = new RaycastHit[8];
        HeroShadow shadow;
        SkinnedMeshRenderer[] skins;
        readonly List<(SkinnedMeshRenderer skin, int shape)> lids = new List<(SkinnedMeshRenderer, int)>();
        readonly List<Knuckle> right = new List<Knuckle>(), left = new List<Knuckle>();
        readonly List<Strand> strands = new List<Strand>();
        MaterialPropertyBlock block;
        Bone hips, waist, spine, chest, neck, head;
        Bone thighL, thighR, shinL, shinR, footL, footR, toeL, toeR;
        Bone clavL, clavR, armL, armR, foreL, foreR, handL, handR;
        Transform twistR;
        Quaternion twistRest, gripFrame;
        Vector3 gripSpot;
        bool grips;
        float sit, air, swim, afloat, sunk, stroke, deep, nose, straight, surge = 1f, paceHome, gait, offGround, seat = 1.5f, saddle = 1f, tall, size, point, blinkLeft = 2f, flash, hp;

        // 몸이 겪는 움직임: 속도, 가속, 방향 전환, 착지
        PlayerMovement pace;
        Creature tidied;
        Vector3 lastSpot, velocity, tilt, tiltSpeed;
        float lastYaw, turning, dip, dipSpeed;
        bool started, wasOff, diving, wasDodging;
        // 구르기: rolled는 지난 정도(0~1, 구르지 않으면 음수), ball은 몸을 만 정도
        float rolled = -1f, ball;
        // 점프: 솟는 정도, 꼭대기에 머무는 정도, 떨어지는 정도, 착지한 여운. lead는 달리다 뛸 때 앞으로 내미는 다리(왼쪽 -1, 오른쪽 1)
        float launch, crest, plunge, landed, lead = -1f;

        void Awake()
        {
            player = GetComponentInParent<PlayerController>();
            if (player != null) player.transform.localScale = Vector3.one * bodyScale;
            // 이동 속도는 밖에서 바꿀 수 없게 되어 있어, 실행 중에만 직접 찾아 쓴다. 찾지 못하면 속도는 그대로 둔다.
            if (player != null) pace = typeof(PlayerController).GetField("movement", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)?.GetValue(player) as PlayerMovement;
            if (pace != null) paceHome = pace.moveSpeed;
            net = transform.Find("Net");
            pack = transform.parent != null ? transform.parent.Find("Back") : null;
            if (pack != null)
            {
                pack.localPosition = back;
                pack.localScale = Vector3.one * packScale;
            }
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
            waist = Get("PelvisTwist_CF_A01"); chest = Get("Bip001 Spine1", "Chest"); neck = Get("Bip001 Neck", "Neck");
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
            if (chest.at == null) chest = spine;
            Straighten();
            hipHome = transform.InverseTransformPoint(hips.at.position);
            tall = Mathf.Max(0f, hipHome.y - UsualHips);
            size = hipHome.y / UsualHips;
            wide = size * bodyScale;
            grips = Fingers("R", handR.at, right, true);
            Fingers("L", handL.at, left, false);
            twistR = Find("twist_forearm_R");
            if (twistR != null) twistRest = twistR.localRotation;
            Spread(ref armL, foreL.at, Vector3.left, handL.at, ref foreL, ref handL);
            Spread(ref armR, foreR.at, Vector3.right, handR.at, ref foreR, ref handR);
            Loose();
            chestHome = transform.InverseTransformPoint(chest.at.position);
            var sling = transform.Find("Sling");
            if (sling != null && pack != null) sling.SetParent(pack, false);
            shadow = GetComponent<HeroShadow>();
        }

        /// 이 모델은 상체와 머리가 하체보다 10도쯤 돌아간 자세로 만들어졌다. 모두 정면을 보는 자세를 기준으로 삼는다.
        void Straighten()
        {
            if (!chest.at.name.StartsWith("Bip001")) return;
            void Face(ref Bone bone, float yaw) => bone.rest = Quaternion.AngleAxis(-yaw, Vector3.up) * bone.rest;
            // 이 뼈대는 뼈의 x축이 앞을 본다.
            float Yaw(Bone bone) { var ahead = bone.rest * Vector3.right; return Mathf.Atan2(ahead.x, ahead.z) * Mathf.Rad2Deg; }
            float turned = Yaw(chest);
            Face(ref spine, Yaw(spine)); Face(ref neck, Yaw(neck)); Face(ref head, Yaw(head)); Face(ref chest, turned);
            Face(ref clavL, turned); Face(ref clavR, turned);
            Face(ref armL, turned); Face(ref foreL, turned); Face(ref handL, turned);
            Face(ref armR, turned); Face(ref foreR, turned); Face(ref handR, turned);
            // 위팔과 손의 자리를 다시 재기 전에 몸을 바로 세운다.
            var root = transform.rotation;
            foreach (var bone in new[] { spine, chest, neck, head, clavL, clavR, armL, armR, foreL, foreR, handL, handR }) bone.Turn(root, Quaternion.identity);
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
                Advance(Time.time, Mathf.Min(dt, 0.05f), player.RunBlend, player.Mount != null, player.Swimming, player.Grounded);
            Blink(dt);
            Flash(dt);
        }

        void Advance(float time, float dt, float run, bool riding, bool swims, bool grounded)
        {
            swims &= !riding;
            // 내리막에서는 땅에 닿은 판정이 한두 프레임씩 끊긴다. 그때마다 점프 자세가 섞이지 않게 잠깐 기다린다.
            Tumble(riding || swims, dt);
            offGround = riding || swims || grounded || rolled >= 0f || Skims() ? 0f : offGround + dt;
            // 힘껏 뛰어오를 때는 기다릴 것 없이 바로 뜬 것으로 본다.
            bool off = offGround > FlickerSeconds || offGround > 0f && ((IMotor)player).FallSpeed > 3f;
            bool surfing = riding && player.Surfing;
            sit = Mathf.MoveTowards(sit, riding && !surfing ? 1f : 0f, 6f * dt);
            air = Mathf.Lerp(air, off ? 1f : 0f, 1f - Mathf.Exp(-(off ? 22f : 15f) * dt));
            bool under = swims && (diving || player.Submerged);
            float going = under ? Mathf.Clamp01(velocity.magnitude / 2.5f) : 0f;
            swim = Mathf.MoveTowards(swim, swims ? Mathf.Max(Mathf.Clamp01(run * 2f), going) : 0f, 4f * dt);
            afloat = Mathf.MoveTowards(afloat, swims ? 1f : 0f, 3f * dt);
            stroke = Mathf.Repeat(stroke + dt * Beat(stroke) / (StrokeSeconds * (1f + deep * 0.2f)), 1f);
            Sink(swims, dt);
            gait = Mathf.Lerp(gait, run, 1f - Mathf.Exp(-14f * dt));
            Feel(dt, off);
            Leap(time, off, dt);
            Plunge(under, going, dt);
            Surge(swims && run > 0.05f);
            float walk = gait * (1f - sit) * (1f - air) * (1f - swim) * (1f - ball);
            Carry(time, walk, run, riding);
            Pose(time, surfing ? 0f : walk, dt, surfing);
            Touch();
            Sway(dt);
            if (shadow != null) shadow.Cast(stepL.spot, stepR.spot, stepL.floor, stepR.floor, (1f - air) * (1f - afloat) * (1f - sit));
        }

        /// 구르기가 시작되면 몸을 말고 앞으로 한 바퀴 돈 뒤, 무릎을 굽힌 채 일어난다.
        void Tumble(bool wet, float dt)
        {
            bool dodging = pace != null && pace.Dodging;
            if (dodging && !wasDodging && !wet) rolled = 0f;
            wasDodging = dodging;
            if (rolled >= 0f && (rolled += dt / RollSeconds) >= 1f) { rolled = -1f; dipSpeed += 0.9f; }
            if (wet) rolled = -1f;
            ball = rolled < 0f ? 0f : Mathf.SmoothStep(0f, 1f, rolled / 0.2f) * (1f - Mathf.SmoothStep(0f, 1f, (rolled - 0.72f) / 0.28f));
        }

        /// 내리막을 달리면 몸이 땅에 붙지 못하고 스치듯 내려간다. 바로 아래가 땅이면 떠 있는 것으로 치지 않는다.
        bool Skims()
        {
            if (((IMotor)player).FallSpeed > 0f) return false;
            int count = Physics.RaycastNonAlloc(player.transform.position + Vector3.up * 0.5f, Vector3.down, hits, 0.5f + SkimHeight, WorldLayout.Solid, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
                if (hits[i].collider.GetComponentInParent<Combatant>() == null) return true;
            return false;
        }

        /// 오르내리는 빠르기로 점프의 어느 대목인지 정한다. 낮게 뛰든 높은 곳에서 떨어지든 자세가 끊기지 않는다.
        void Leap(float time, bool off, float dt)
        {
            if (off && air < 0.3f) lead = Mathf.Sin(time * Cadence) < 0f ? -1f : 1f;
            float ease = 1f - Mathf.Exp(-20f * dt);
            launch = Mathf.Lerp(launch, off ? Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(2.5f, 7f, velocity.y)) : 0f, ease);
            plunge = Mathf.Lerp(plunge, off ? Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-2f, -7f, velocity.y)) : 0f, ease);
            crest = Mathf.Max(0f, 1f - launch - plunge);
            landed = Mathf.MoveTowards(landed, 0f, dt / 0.38f);
        }

        /// 점프의 세 대목(도약, 꼭대기, 낙하)에 맞춘 값을 섞는다.
        float Phase(float rise, float top, float fall) => rise * launch + top * crest + fall * plunge;

        float RollAngle()
        {
            float t = Mathf.Clamp01((rolled - 0.05f) / 0.83f);
            return 360f * Mathf.Lerp(t, Mathf.SmoothStep(0f, 1f, t), 0.5f);
        }

        /// 구르는 동안 몸의 가장 낮은 곳이 늘 바닥에 닿아 있게 한다.
        void Touch()
        {
            if (ball <= 0f || offset == null) return;
            float low = float.MaxValue;
            void Low(Vector3 at, float radius) => low = Mathf.Min(low, at.y - radius * wide);
            Low(head.at.position + head.at.rotation * Quaternion.Inverse(head.rest) * Vector3.up * (0.2f * wide), 0.27f);
            Low(chest.at.position, 0.2f); Low(hips.at.position, 0.2f);
            Low(shinL.at.position, 0.1f); Low(shinR.at.position, 0.1f);
            Low(footL.at.position, 0.09f); Low(footR.at.position, 0.09f);
            if (pack != null)
                for (int i = 0; i < 4; i++) Low(pack.TransformPoint((i & 1) * 0.8f - 0.4f, (i >> 1) * 0.45f, -0.85f), 0.02f);
            offset.position += Vector3.up * ((player.transform.position.y - 0.08f - low) * ball);
        }

        void OnEnable()
        {
            if (player != null && player.input != null) player.input.DiveHeld += Dive;
        }

        void OnDisable()
        {
            if (player != null && player.input != null) player.input.DiveHeld -= Dive;
            diving = false;
            if (pace != null) pace.moveSpeed = paceHome;
        }

        void Dive(bool held) => diving = held;

        /// 두 팔을 앞으로 뻗으며 발을 차는 순간의 힘(0~1). 물에서 빠르게 붙고 천천히 풀린다.
        static float Thrust(float stroke)
        {
            float t = Mathf.Repeat(stroke - 0.8f, 1f);
            return Mathf.SmoothStep(0f, 1f, t / 0.12f) * (1f - Mathf.SmoothStep(0f, 1f, (t - 0.16f) / 0.42f));
        }

        /// 팔은 힘껏 뻗고, 뻗은 채로 잠깐 미끄러진 다음 다시 젓는다.
        static float Beat(float stroke)
        {
            float t = Mathf.Repeat(stroke - 0.76f, 1f);
            return t < 0.22f ? 1f + 1.6f * Mathf.Sin(Mathf.PI * t / 0.22f) : t < 0.44f ? 1f - 0.45f * Mathf.Sin(Mathf.PI * (t - 0.22f) / 0.22f) : 1f;
        }

        /// 팔을 뻗을 때마다 앞으로 한 번 쭉 나간다. 평균 속도는 그대로다.
        void Surge(bool active)
        {
            surge = Mathf.Lerp(1f, 0.74f + 0.86f * Thrust(stroke), active ? swim * (1f - straight) : 0f);
            if (pace == null) return;
            pace.moveSpeed = paceHome * surge;
        }

        /// 물속에서는 나아가는 쪽으로 머리를 향한다. 내려갈 때는 거꾸로 서고, 멈추면 몸을 비스듬히 세운다.
        void Plunge(bool under, float going, float dt)
        {
            deep = Mathf.MoveTowards(deep, under ? 1f : 0f, 4f * dt);
            if (deep <= 0f) nose = Mathf.Lerp(20f, 85f, swim);
            var at = player.transform.position;
            // 팔을 뻗을 때 빨라지는 만큼은 빼고, 오르내리는 기울기는 눈에 띄게 키운다.
            float level = new Vector2(velocity.x, velocity.z).magnitude / surge;
            float down = -Mathf.Atan2(velocity.y * 1.9f, Mathf.Max(level, 0.5f)) * Mathf.Rad2Deg;
            // 바닥이 가까우면 머리를 박지 않게 몸을 다시 눕힌다.
            down = Mathf.Clamp(down, -60f, 70f * Mathf.Clamp01((at.y - WorldLayout.Height(at.x, at.z) - 0.1f) / 0.6f));
            nose = Mathf.Lerp(nose, Mathf.Lerp(28f, 85f + down, going), 1f - Mathf.Exp(-9f * dt));
            straight = deep * Mathf.InverseLerp(105f, 130f, nose);
        }

        /// 손이 물을 젓는 자리. 깊이 내려갈 때는 두 팔을 앞으로 모은다.
        Vector3 Reach() => Vector3.Lerp(Along(Breast, stroke), Breast[0], straight);

        /// 물이 얕으면 발이 바닥을 뚫지 않는 만큼만 잠긴다.
        void Sink(bool swims, float dt)
        {
            float goal = 0f;
            if (swims)
            {
                var at = player.transform.position;
                float room = Mathf.Max(0f, at.y - WorldLayout.Height(at.x, at.z)) / bodyScale;
                goal = Mathf.Min(Mathf.Lerp(TreadDepth, SwimDepth, swim), room);
            }
            sunk = Mathf.Lerp(sunk, goal, 1f - Mathf.Exp(-6f * dt));
        }

        /// 다리를 접는 정도. 손을 모을 때 접었다가 앞으로 뻗으며 찬다.
        static float Fold(float stroke) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.48f, 0.76f, stroke)) * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.8f, 0.97f, stroke)));

        /// 물을 당겨 가슴이 올라오는 정도
        static float Pull(float stroke) => Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.InverseLerp(0.35f, 0.95f, stroke)), 2f);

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
            Spring(ref tilt, ref tiltSpeed, Vector3.ClampMagnitude(new Vector3(push.x * 0.06f, 0f, push.z * 0.16f), 8f), 130f, 14f, dt);
            turning = Mathf.Lerp(turning, Mathf.Clamp(Mathf.DeltaAngle(lastYaw, yaw) / dt, -400f, 400f), 1f - Mathf.Exp(-9f * dt));
            lastYaw = yaw;
            if (wasOff && !off)
            {
                dipSpeed += Mathf.Clamp(-before.y, 2f, 14f) * 0.3f;
                landed = Mathf.InverseLerp(1f, 8f, -before.y);
            }
            wasOff = off;
            dipSpeed += (-190f * dip - 17f * dipSpeed) * dt;
            dip = Mathf.Clamp(dip + dipSpeed * dt, -0.03f, 0.27f);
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
            float wave = Mathf.Sin(time * StrideSpeed), stride = Mathf.Sin(time * Cadence);
            // 바닥에서 꺾이던 통통거림을 없애고, 발로 딛을 때 낮아졌다가 다리가 벌어질 때 가볍게 떠오르게 한다.
            float bob = -Mathf.Abs(wave) * (riding ? 0.07f : 0.13f) * run;
            bob += riding ? wave * wave * 0.07f * run : (0.14f * stride * stride - 0.015f) * tall * walk;
            var up = Vector3.up;
            var shift = up * (bob - tall * (1.2f * swim + 0.95f * sit * (1f - swim)) - sunk + Pull(stroke) * 0.1f * swim + Mathf.Sin(time * 2.1f) * 0.05f * afloat * (1f - swim));
            // 좌우로 통째로 기우뚱하는 대신 골반과 어깨가 따로 기운다.
            // 헤엄칠 때는 몸을 수면과 나란하게 마저 눕힌다.
            var roll = Quaternion.Euler(SwimFlat * swim * (1f - sit), 0f, wave * -4f * run);
            // 기존 게임은 선 채로 몸을 통째로 돌린다. 구르는 동안에는 그 회전 대신 우리 박자로 돈다.
            var lean = rolled >= 0f ? Quaternion.Euler(run * 11f + RollAngle(), 0f, 0f) : model.localRotation * roll;
            // 구르거나 헤엄칠 때 키 큰 몸은 더 높은 허리를 중심으로 돈다.
            shift += (up - lean * up) * tall;
            var spot = model.localPosition + lean * offsetHome + shift;
            if (ball > 0f) spot = Vector3.Lerp(spot, up * (0.6f * size) - lean * new Vector3(0f, hipHome.y + 0.18f * size, 0.12f * size), ball);
            if (deep > 0f)
            {
                // 물속에서는 허리를 중심으로 돌고, 바닥에 닿을 만큼 낮으면 그만큼 떠오른다.
                float turned = Mathf.SmoothStep(0f, 1f, deep);
                // 도는 쪽으로 몸을 기울인다.
                var aim = Quaternion.Euler(0f, 0f, Mathf.Clamp(turning * -0.16f, -38f, 38f) * swim) * Quaternion.Euler(nose, 0f, 0f);
                var at = player.transform.position;
                float low = 0.95f * size * Mathf.Abs(Mathf.Cos(nose * Mathf.Deg2Rad)) + 0.2f, room = (at.y - WorldLayout.Height(at.x, at.z)) / bodyScale + model.parent.localPosition.y;
                spot = Vector3.Lerp(spot, aim * up * (hipHome.y * -1.1f) + up * (Mathf.Max(0f, low - room) + Mathf.Sin(time * 1.7f) * 0.06f), turned);
                lean = Quaternion.Slerp(lean, aim, turned);
            }
            var undo = Quaternion.Inverse(model.localRotation);
            offset.localRotation = undo * lean;
            offset.localPosition = undo * (spot - model.localPosition);
            Sit(time, run, riding);
        }

        /// 엉덩이를 안장 한가운데에 얹는다. 달팽이마다 등 높이와 크기가 달라 안장에서부터 잰다.
        void Sit(float time, float run, bool riding)
        {
            if (riding && player.Mount != null)
            {
                if (tidied != player.Mount) Tidy(player.Mount);
                seat = player.Mount.SaddleHeight;
                saddle = player.Mount.transform.localScale.y;
            }
            if (sit <= 0f) return;
            // 달팽이가 꿈틀거리며 나아가는 박자에 맞춰 몸이 눌렸다 뜬다.
            float bounce = Mathf.Sin(time * 13f) * run * -0.045f;
            var hip = Mounted(0f, seat + Rump * wide + bounce, -0.02f * saddle);
            offset.position = Vector3.Lerp(offset.position, offset.position + hip - transform.TransformPoint(hipHome), Mathf.SmoothStep(0f, 1f, sit));
        }

        /// 안장에서 튀어나온 손잡이와 고리, 등받이를 숨기고 천과 방석만 남긴다.
        void Tidy(Creature mount)
        {
            tidied = mount;
            var gear = mount.transform.Find("Saddle");
            if (gear == null) return;
            foreach (var part in gear.GetComponentsInChildren<MeshRenderer>(true))
                if (part.sharedMaterial != null && (part.sharedMaterial.name == "Gold" || part.sharedMaterial.name == "WoodDark")) part.enabled = false;
        }

        Vector3 Mounted(float x, float y, float z) => player.transform.position + player.transform.rotation * new Vector3(x, y, z);

        void Pose(float time, float walk, float dt, bool surfing)
        {
            var root = transform.rotation;
            float phase = time * Cadence, wave = Mathf.Sin(phase), step = Mathf.Cos(phase);
            float beatWater = time * 10f, wet = deep * swim;
            float fold = Fold(stroke) * swim * (1f - deep), pull = Pull(stroke) * swim * (1f - straight), tread = afloat * (1f - swim) * (1f - sit), paddle = time * 4.2f;
            float late = Mathf.Sin(phase - 0.35f), beat = Mathf.Cos(phase * 2f), beatLate = Mathf.Cos(phase * 2f - 0.9f);
            float still = (1f - walk) * (1f - afloat) * (1f - air), stand = still * (1f - sit);
            float breath = Mathf.Sin(time * 2.4f), shift = Mathf.Sin(time * 0.95f) * stand;
            float bank = Mathf.Clamp(turning * -0.022f, -7f, 7f) * (1f - swim);
            float fall = Mathf.Clamp(-velocity.y / 12f, -0.6f, 1f) * air;
            var swing = Swing(out float strike);
            float surf = surfing ? 1f : 0f;

            // 탄 채로 달리면 달팽이의 박자를 따라 상체가 앞뒤로 조금 흔들린다.
            float rock = Mathf.Sin(time * 13f - 0.7f) * 3.5f * gait * sit;

            // 골반: 디딘 다리 쪽으로 무게를 옮기며, 드는 다리 쪽이 내려간다. 서 있을 때는 짝다리로 천천히 무게를 바꾼다.
            var hipTurn = Quaternion.Euler(walk * (3f + beat * -2f) + tilt.z * 0.35f, wave * -6f * walk + swing.y * 0.3f, step * -5f * walk + shift * -3.5f + bank * 0.4f);
            var hipMove = new Vector3(step * -0.045f * walk + shift * 0.05f, -0.012f * stand * (1f + breath * 0.5f) - Mathf.Abs(shift) * 0.008f - dip - strike * 0.03f - surf * 0.052f, strike * 0.03f) * size;
            // 허리와 가슴은 골반과 반대로 비틀리고, 위로 갈수록 조금씩 늦게 따라온다.
            var low = Quaternion.Euler(breath * still + walk * (5f + beat * 2f) - pull * 3f + fold * 3f + tilt.z * 0.7f + swing.x * 0.4f + sit * 2f + rock * 0.6f - fall * 6f, late * 2f * walk + swing.y * 0.6f, step * 2.5f * walk + shift * 2f + bank * 0.7f - tilt.x * 0.5f);
            var high = Quaternion.Euler(breath * 2.4f * still + walk * (8f + beatLate * 3f) - pull * 9f + tread * 5f + tilt.z + swing.x + sit * 3f + gait * sit * 4f + rock - fall * 8f, late * 8f * walk + swing.y, step * 5f * walk + shift * 2.5f + bank - tilt.x * 0.8f);
            // 머리는 앞을 보며 걸음마다 살짝 끄덕이고, 도는 쪽을 먼저 바라본다. 서 있을 때는 주위를 둘러본다.
            float gazeX = (Mathf.PerlinNoise(time * 0.37f, 3.7f) - 0.5f) * 30f * still, gazeY = (Mathf.PerlinNoise(8.1f, time * 0.31f) - 0.5f) * 14f * still;
            var gaze = Quaternion.Euler(gazeY - walk * (4f - beatLate * 2f) - swim * 56f - pull * 12f - tread * 6f + fall * 12f - breath * still + tilt.z * -0.3f + strike * 4f, gazeX + late * -1.5f * walk + Mathf.Clamp(turning * 0.045f, -14f, 14f) + swing.y * 0.4f, step * -1.5f * walk + shift * -2f + bank * 0.35f);

            // 솟을 때 가슴을 펴고, 꼭대기에서 몸을 모으고, 떨어질 때 바닥을 본다. 착지하면 상체가 앞으로 접혔다 펴진다.
            float crouch = landed * landed;
            low *= Quaternion.Euler(Phase(-5f, 9f, 7f) * air + crouch * 11f, 0f, 0f);
            high *= Quaternion.Euler(Phase(-11f, 15f, 12f) * air + crouch * 20f, lead * Phase(8f, 10f, 4f) * gait * air, 0f);
            gaze *= Quaternion.Euler(Phase(-12f, 2f, 12f) * air + crouch * 8f, 0f, 0f);

            if (ball > 0f)
            {
                // 턱을 당기고 등을 둥글게 만다.
                hipTurn = Quaternion.Slerp(hipTurn, Quaternion.Euler(-12f, 0f, 0f), ball);
                low = Quaternion.Slerp(low, Quaternion.Euler(24f, 0f, 0f), ball);
                high = Quaternion.Slerp(high, Quaternion.Euler(58f, 0f, 0f), ball);
                gaze = Quaternion.Slerp(gaze, Quaternion.Euler(88f, 0f, 0f), ball);
            }

            // 비탈에서는 낮은 쪽 발이 닿을 만큼 골반이 내려간다.
            float planted = (1f - air) * (1f - afloat) * (1f - sit) * (1f - ball);
            hipMove.y += Mathf.Min(0f, stepL.lift, stepR.lift) * planted / bodyScale;
            point = Phase(38f, 14f, -10f) * air;
            // 제자리에서는 두 무릎을 가슴으로 당기고, 달릴 때는 한 다리를 앞으로 내밀며 크게 벌린다.
            float Kick(float side) => Mathf.Lerp(side < 0f ? Phase(8f, -72f, -30f) : Phase(3f, -50f, -18f), side == lead ? Phase(-64f, -70f, -40f) : Phase(30f, 38f, 4f), gait);
            float Crook(float side) => Mathf.Lerp(side < 0f ? Phase(6f, 96f, 34f) : Phase(10f, 84f, 26f), side == lead ? Phase(82f, 46f, 20f) : Phase(14f, 68f, 46f), gait);
            Leg(root, stepL, planted, dt, thighL, shinL, footL, toeL, hipTurn, hipMove, -1f, Mathf.Lerp(Thigh(wave, walk) + Kick(-1f) * air - fold * 54f - tread * (24f + Mathf.Sin(paddle) * 20f) + Mathf.Sin(beatWater) * 17f * wet, -112f, ball), Mathf.Lerp((1f + Mathf.Cos(beatWater)) * 12f * wet + Knee(phase, walk) + Crook(-1f) * air + fold * 66f + tread * (44f + Mathf.Cos(paddle) * 26f), 128f, ball), fold * 32f + tread * 10f);
            Leg(root, stepR, planted, dt, thighR, shinR, footR, toeR, hipTurn, hipMove, 1f, Mathf.Lerp(Thigh(-wave, walk) + Kick(1f) * air - fold * 54f - tread * (24f - Mathf.Sin(paddle) * 20f) - Mathf.Sin(beatWater) * 17f * wet, -112f, ball), Mathf.Lerp((1f - Mathf.Cos(beatWater)) * 12f * wet + Knee(phase + Mathf.PI, walk) + Crook(1f) * air + fold * 66f + tread * (44f - Mathf.Cos(paddle) * 26f), 128f, ball), fold * 32f + tread * 10f);

            if (surfing)
            {
                low *= Quaternion.Euler(5f, -20f, 0f);
                high *= Quaternion.Euler(7f, -30f, 0f);
                gaze *= Quaternion.Euler(-5f, -52f, 0f);
            }
            // 옷의 골반 부분은 따로 떨어진 뼈에 붙어 있어 함께 옮겨 준다.
            if (waist.at != null)
            {
                waist.at.position = hips.at.position;
                waist.Turn(root, Quaternion.Slerp(hipTurn, low, 0.3f));
            }
            spine.Turn(root, low);
            chest.Turn(root, high);
            neck.Turn(root, Quaternion.Slerp(high, gaze, 0.45f));
            head.Turn(root, gaze);
            if (pack != null) Wear(high);

            // 어깨는 숨과 걸음에 맞춰 오르내리고 팔이 나가는 쪽으로 밀린다.
            float shrug = breath * 2.5f * still + walk * beatLate * 4f + air * 8f + fall * 6f;
            clavL.Turn(root, high * Quaternion.Euler(0f, late * 5f * walk, -shrug));
            clavR.Turn(root, high * Quaternion.Euler(0f, late * 5f * walk, shrug));
            float drift = Mathf.Sin(time * 2.4f - 0.8f) * 2.5f * still, flick = Mathf.Sin(phase - 1.1f) * walk;
            // 팔은 어깨에서 흔들리고, 팔꿈치는 앞으로 나올 때 굽었다가 뒤로 가며 펴진다.
            float ahead = 0.5f + 0.5f * Mathf.Sin(phase - 0.8f), behind = 1f - ahead;
            // 왼팔은 도약과 함께 위로 휘둘렀다가 옆으로 벌려 균형을 잡는다. 달릴 때는 내민 다리의 반대쪽으로 나간다.
            float throwUp = Mathf.Lerp(Phase(-62f, -40f, -14f), lead < 0f ? Phase(42f, 34f, 10f) : Phase(-92f, -70f, -26f), gait * 0.85f) * air;
            float spread = Mathf.Lerp(Phase(44f, 46f, 74f), Phase(14f, 36f, 62f), gait) * air;
            Arm(root, high, armL, foreL, handL, -1f, (late * -34f + 2f) * walk - walk * 6f - sit * 40f + drift + strike * 26f + tilt.z * 1.4f + throwUp - crouch * 22f,
                70f - surf * 48f + walk * 4f - spread - crouch * 26f + drift - Mathf.Abs(bank) - strike * 14f, 14f + walk * (22f + ahead * ahead * 34f) + breath * 3f * still + Phase(16f, 34f, 22f) * air + crouch * 16f + sit * 20f, 6f + flick * 14f);
            Arm(root, high, armR, foreR, handR, 1f, late * 30f * walk - sit * 40f, 70f - surf * 48f - air * 20f, 14f + walk * (2f + behind * behind * 46f), 0f);
            var chestTurn = root * high;
            if (afloat > 0.001f)
            {
                var reach = Vector3.Lerp(new Vector3(0.44f + Mathf.Sin(paddle * 0.8f) * 0.16f, -0.34f, 0.3f + Mathf.Cos(paddle * 0.8f) * 0.12f), Reach(), swim) * (wide * 0.5f);
                reach.x = -reach.x;
                var spot = Vector3.Lerp(handL.at.position, armL.at.position + chestTurn * reach, afloat * (1f - sit));
                Bend(armL.at, foreL.at, handL.at, spot, chestTurn * new Vector3(-1f, -0.35f, -0.35f));
                handL.at.rotation = Quaternion.Slerp(handL.at.rotation, foreL.at.rotation * Quaternion.Inverse(foreL.rest) * handL.rest, afloat);
            }
            if (sit > 0f)
            {
                // 왼손은 왼쪽 무릎 위에 가볍게 얹는다.
                var knee = Vector3.Lerp(thighL.at.position, shinL.at.position, 0.8f) + player.transform.rotation * new Vector3(-0.09f, 0.12f, -0.03f) * wide;
                Bend(armL.at, foreL.at, handL.at, Vector3.Lerp(handL.at.position, knee, sit), chestTurn * new Vector3(-0.45f, -0.6f, -0.9f));
                handL.at.rotation = Quaternion.Slerp(handL.at.rotation, foreL.at.rotation * Quaternion.Inverse(foreL.rest) * handL.rest, sit);
            }
            if (ball > 0f)
            {
                // 왼손은 정강이를 감싼다.
                var shin = Vector3.Lerp(shinL.at.position, footL.at.position, 0.45f) + root * new Vector3(-0.08f, 0f, 0.1f) * wide;
                Bend(armL.at, foreL.at, handL.at, Vector3.Lerp(handL.at.position, shin, ball), root * new Vector3(-1f, 0.2f, 0.2f));
                handL.at.rotation = Quaternion.Slerp(handL.at.rotation, foreL.at.rotation * Quaternion.Inverse(foreL.rest) * handL.rest, ball);
            }
            foreach (var k in left) k.Curl(k.loose * (1f + walk * 0.9f + sit * 0.5f - swim * 0.8f - air * 0.5f) + drift);
            Hold(root, high, late * walk, strike);
        }

        /// 닫힌 길을 따라 부드럽게 도는 자리
        static Vector3 Along(Vector3[] path, float t)
        {
            t *= path.Length;
            int i = Mathf.FloorToInt(t), n = path.Length;
            t -= i;
            Vector3 a = path[(i + n - 1) % n], b = path[i % n], c = path[(i + 1) % n], d = path[(i + 2) % n];
            return 0.5f * (2f * b + (c - a) * t + (2f * a - 5f * b + 4f * c - d) * t * t + (3f * b - a - 3f * c + d) * t * t * t);
        }

        /// 잠자리채를 휘두르는 만큼 허리와 어깨가 함께 돌아간다.
        Vector3 Swing(out float strike)
        {
            strike = 0f;
            if (net == null || !net.gameObject.activeInHierarchy) return Vector3.zero;
            var tip = net.localRotation * Vector3.up;
            strike = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.85f, 0.25f, tip.y));
            float side = Mathf.Atan2(tip.x, Mathf.Max(0.2f, tip.z)) * Mathf.Rad2Deg;
            return new Vector3(9f, Mathf.Clamp(side * 0.25f, -17f, 17f), 0f) * strike;
        }

        /// 등에 멘 테라리움이 끈과 함께 가슴에 붙어 움직인다.
        void Wear(Quaternion high)
        {
            pack.localRotation = high;
            // 등짐은 구르는 동안 눌려서 바닥에 덜 걸린다.
            // 시작 화면의 카메라는 등짐이 원래 크기일 때에 맞춰져 있다. 이어하기를 누르면 카메라가 물러나는 동안 제 크기가 된다.
            bool title = GameManager.Instance != null && GameManager.Instance.InTitle;
            showcase = title ? 1f : Mathf.MoveTowards(showcase, 0f, Time.unscaledDeltaTime / 1.8f);
            float shown = Mathf.Lerp(1f, 1f / bodyScale, Mathf.SmoothStep(0f, 1f, showcase));
            pack.localScale = Vector3.one * (packScale * shown * (1f - 0.4f * ball));
            pack.localPosition = transform.InverseTransformPoint(chest.at.position) + high * (back - chestHome);
        }

        /// 발밑의 높이와 기울기를 재어 부드럽게 따라간다.
        void Probe(Step step, Vector3 foot, float planted, float dt)
        {
            float level = player.transform.position.y - 0.08f, best = float.MinValue;
            var normal = Vector3.up;
            if (planted > 0.01f)
            {
                int count = Physics.RaycastNonAlloc(new Vector3(foot.x, level + 1.3f, foot.z), Vector3.down, hits, 2.2f, WorldLayout.Solid, QueryTriggerInteraction.Ignore);
                for (int i = 0; i < count; i++)
                {
                    if (hits[i].point.y <= best || hits[i].normal.y < 0.6f || hits[i].collider.GetComponentInParent<Combatant>() != null) continue;
                    best = hits[i].point.y;
                    normal = hits[i].normal;
                }
            }
            float goal = best > float.MinValue ? best - level : 0f;
            if (Mathf.Abs(goal) > 0.6f) { goal = 0f; normal = Vector3.up; }
            float follow = 1f - Mathf.Exp(-16f * dt);
            step.lift = Mathf.Lerp(step.lift, goal, follow);
            step.normal = Vector3.Slerp(step.normal, normal, follow);
            step.floor = level + step.lift;
        }

        /// 양수가 뒤쪽이다. 달릴 때 다리는 뒤보다 앞으로 조금 더 나간다.
        static float Thigh(float wave, float walk) => (wave * 32f - 19f) * walk;

        /// 다리를 앞으로 옮기는 동안 무릎이 굽었다가 끊김 없이 펴진다.
        static float Knee(float phase, float walk)
        {
            // 발은 뒤로 찬 직후 가장 높이 들리고, 땅에 닿기 전에 앞으로 펴진다.
            float lift = 0.5f - 0.5f * Mathf.Cos(phase + 0.35f);
            return (13f + lift * lift * lift * 60f) * walk;
        }

        /// 골반이 흔들려도 발은 제자리를 디딘다. 골반이 바로 선 자세로 발 자리를 정한 뒤 다리를 다시 맞춘다.
        void Leg(Quaternion root, Step step, float planted, float dt, Bone thigh, Bone shin, Bone foot, Bone toe, Quaternion hipTurn, Vector3 hipMove, float side, float pitch, float knee, float splay)
        {
            float bend = knee + sit * 78f + swim * 6f, raise = pitch - sit * 66f;
            bool surfing = player != null && player.Surfing;
            if (surfing) { raise = -14f; bend = 28f; splay = 12f; }
            var upper = Quaternion.Euler(raise, side * 12f * sit, side * splay);
            hips.at.position = transform.TransformPoint(hipHome);
            hips.Turn(root, Quaternion.identity);
            thigh.Turn(root, upper);
            shin.Turn(root, upper * Quaternion.Euler(bend, 0f, 0f));
            var spot = foot.at.position;
            Probe(step, spot, planted, dt);
            spot += Vector3.up * (step.lift * planted);
            hips.at.position = transform.TransformPoint(hipHome + hipMove);
            hips.Turn(root, hipTurn);
            thigh.Turn(root, upper);
            shin.Turn(root, upper * Quaternion.Euler(bend, 0f, 0f));
            Bend(thigh.at, shin.at, foot.at, spot, root * upper * Vector3.forward);
            if (sit > 0f)
            {
                // 두 다리를 벌려 껍데기를 감싸고, 발은 양옆 등자 자리로 늘어뜨린다. 등이 낮은 달팽이면 무릎을 더 굽힌다.
                float drop = Mathf.Max(seat - 0.42f * wide, 0.17f * wide);
                Bend(thigh.at, shin.at, foot.at, Vector3.Lerp(foot.at.position, Mounted(side * (0.15f * wide + 0.2f * saddle), drop, 0.25f * wide), sit), Quaternion.Slerp(root * upper, player.transform.rotation, sit) * new Vector3(side * 0.12f * sit, 0.5f * sit, 1f));
            }
            step.spot = foot.at.position;
            // 발은 정강이를 절반만 따라가 디딜 때 바닥과 나란해지고, 밀어낼 때 발끝이 꺾인다.
            float tread = (raise + bend) * Mathf.Lerp(Mathf.Lerp(0.55f, 0.85f, air), 1f, swim) * (1f - sit) + point;
            root = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(Vector3.up, step.normal), planted * 0.85f) * root;
            foot.Turn(root, Quaternion.Euler(tread, side * 8f * sit, 0f));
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
            var waistHome = new Vector3(0f, hipHome.y * 1.09f, 0f);
            var middle = transform.InverseTransformPoint(spine.at.position);
            float free = 1f - strike;
            var home = net.localPosition + (stock != null ? Vector3.up * GunRaise : Vector3.zero);
            net.localPosition = middle + body * (home - waistHome) + new Vector3(0f, Mathf.Abs(pump) * 0.06f - gait * (1f - sit) * (1f - afloat) * 0.12f, pump * -0.24f * size * 0.5f) * free
                + new Vector3(Phase(0.02f, 0.06f, 0.14f), Phase(0.2f, 0.08f, 0.16f), Phase(0.12f, 0.1f, 0.02f)) * (air * free);
            net.localRotation = Quaternion.Slerp(Quaternion.identity, body, 0.6f) * Quaternion.Euler((pump * 9f + Phase(16f, 4f, -12f) * air + landed * landed * 14f) * free, 0f, Phase(0f, -6f, -16f) * air * free) * net.localRotation;
            float paddling = swim * free;
            if (paddling > 0.001f)
            {
                // 헤엄칠 때는 무기를 앞으로 눕혀 쥔 채 오른팔도 함께 물을 젓는다.
                var path = Reach() * (wide * 0.5f);
                var trunk = root * body;
                var lying = trunk * Quaternion.FromToRotation(Vector3.up, new Vector3(0.3f + Mathf.Max(0f, path.x) * 0.5f, 1f, -0.02f));
                if (stock != null) lying *= Quaternion.Inverse(stock.localRotation) * Quaternion.Euler(-90f, 0f, 0f);
                net.rotation = Quaternion.Slerp(net.rotation, lying, paddling);
                var held = stock != null ? stock.position : net.TransformPoint(0f, GripUp, 0f);
                net.position += (armR.at.position + trunk * path - held) * paddling;
            }
            if (ball > 0f)
            {
                // 구를 때는 무기를 바퀴 축처럼 옆으로 뉘어 바닥에 찍히지 않게 한다.
                var axle = root * Quaternion.FromToRotation(Vector3.up, new Vector3(1f, 0.08f, 0f));
                if (stock != null) axle *= Quaternion.Inverse(stock.localRotation) * Quaternion.Euler(-90f, 0f, 0f);
                net.rotation = Quaternion.Slerp(net.rotation, axle, ball);
                var held = stock != null ? stock.position : net.TransformPoint(0f, GripUp, 0f);
                net.position += (Vector3.Lerp(shinR.at.position, footR.at.position, 0.35f) + root * new Vector3(0.12f, 0f, 0.14f) * wide - held) * ball;
            }
            var spot = stock != null ? stock.position : net.TransformPoint(0f, GripUp, 0f);
            var handle = stock != null ? stock.up : net.up;
            var toward = root * body * Vector3.Lerp(new Vector3(0.55f, -1f, -0.55f), new Vector3(1f, -0.35f, -0.35f), swim);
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
