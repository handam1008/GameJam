using TinyWorld;
using UnityEngine;

namespace BasePlus
{
    /// 뼈대로 움직이는 플레이어 모델. 기존 게임이 몸 전체를 띄우고 기울이는 동안 팔다리와 표정을 맡는다.
    [DefaultExecutionOrder(200)]
    public class HeroRig : MonoBehaviour
    {
        const float BlinkSeconds = 0.13f, StrideSpeed = 11f;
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

        [Tooltip("등에 메는 테라리움 자리")] public Vector3 back = new Vector3(0f, 0.58f, -0.45f);

        PlayerController player;
        Transform net;
        SkinnedMeshRenderer[] skins;
        SkinnedMeshRenderer face;
        MaterialPropertyBlock block;
        Bone hips, spine, head;
        Bone thighL, thighR, shinL, shinR, armL, armR, foreL, foreR;
        Transform handR;
        int blink = -1;
        float sit, air, swim, blinkLeft = 2f, flash, hp;

        void Awake()
        {
            player = GetComponentInParent<PlayerController>();
            net = transform.Find("Net");
            var pack = transform.parent != null ? transform.parent.Find("Back") : null;
            if (pack != null) pack.localPosition = back;
            foreach (var animator in GetComponentsInChildren<Animator>()) animator.enabled = false;
            skins = GetComponentsInChildren<SkinnedMeshRenderer>();
            block = new MaterialPropertyBlock();
            foreach (var skin in skins)
            {
                skin.updateWhenOffscreen = true;
                int found = skin.sharedMesh != null ? skin.sharedMesh.GetBlendShapeIndex("EYE_tozi") : -1;
                if (found < 0) continue;
                face = skin;
                blink = found;
            }
            hips = Get("Hips"); spine = Get("Spine"); head = Get("Head");
            thighL = Get("UpperLeg_L"); shinL = Get("LowerLeg_L"); thighR = Get("UpperLeg_R"); shinR = Get("LowerLeg_R");
            armL = Get("UpperArm_L"); foreL = Get("LowerArm_L"); armR = Get("UpperArm_R"); foreR = Get("LowerArm_R");
            handR = Get("Hand_R").at;
        }

        Bone Get(string name)
        {
            foreach (var t in GetComponentsInChildren<Transform>(true))
                if (t.name == name) return new Bone { at = t, rest = Quaternion.Inverse(transform.rotation) * t.rotation };
            Debug.LogWarning($"HeroRig: 뼈 '{name}'을(를) 찾지 못했습니다", this);
            return default;
        }

        void LateUpdate()
        {
            float dt = Time.deltaTime;
            bool riding = player != null && player.Mount != null;
            bool swims = player != null && player.Swimming && !riding;
            float run = player != null ? player.RunBlend : 0f;
            sit = Mathf.MoveTowards(sit, riding ? 1f : 0f, 6f * dt);
            air = Mathf.MoveTowards(air, player == null || riding || swims || player.Grounded ? 0f : 1f, 6f * dt);
            swim = Mathf.MoveTowards(swim, swims ? Mathf.Clamp01(run * 2f) : 0f, 4f * dt);
            Pose(Time.time, run * (1f - sit) * (1f - air) * (1f - swim), run);
            Blink(dt);
            Flash(dt);
        }

        void Pose(float time, float walk, float run)
        {
            var root = transform.rotation;
            float phase = time * StrideSpeed, wave = Mathf.Sin(phase), kick = Mathf.Sin(time * 9f) * 12f * swim;
            float breath = Mathf.Sin(time * 2.4f) * 1.5f;

            var body = Quaternion.Euler(0f, wave * 6f * walk, 0f);
            var chest = body * Quaternion.Euler(breath + walk * 4f, wave * -12f * walk, 0f);
            hips.Turn(root, body);
            spine.Turn(root, chest);
            head.Turn(root, Quaternion.Euler(breath * -0.5f - walk * 8f - swim * 52f, 0f, 0f));

            Leg(root, body, thighL, shinL, -1f, wave * 30f * walk - air * 22f + kick, Knee(phase, walk));
            Leg(root, body, thighR, shinR, 1f, wave * -30f * walk + air * 12f - kick, Knee(phase + Mathf.PI, walk));

            Arm(root, chest, armL, foreL, -1f, wave * -34f * walk - sit * 40f - swim * (140f + Mathf.Sin(time * 4.5f) * 30f), 62f - air * 28f, 12f + walk * 48f);
            Arm(root, chest, armR, foreR, 1f, wave * 34f * walk - sit * 40f, 62f - air * 28f, 12f + walk * 48f);
            if (net != null && net.gameObject.activeInHierarchy) Reach(net.position);
        }

        /// 다리를 앞으로 옮기는 동안에만 무릎이 굽는다.
        static float Knee(float phase, float walk) => (8f + Mathf.Max(0f, -Mathf.Cos(phase)) * 62f) * walk;

        void Leg(Quaternion root, Quaternion body, Bone thigh, Bone shin, float side, float pitch, float knee)
        {
            var upper = body * Quaternion.Euler(pitch - sit * 50f, 0f, side * 5f * sit);
            thigh.Turn(root, upper);
            shin.Turn(root, upper * Quaternion.Euler(knee + sit * 54f + air * 34f + swim * 12f, 0f, 0f));
        }

        static void Arm(Quaternion root, Quaternion chest, Bone arm, Bone fore, float side, float pitch, float down, float elbow)
        {
            var upper = chest * Quaternion.Euler(pitch, 0f, -side * down);
            arm.Turn(root, upper);
            fore.Turn(root, upper * Quaternion.Euler(0f, -side * elbow, 0f));
        }

        /// 오른손이 잠자리채 손잡이를 따라간다.
        void Reach(Vector3 target)
        {
            if (armR.at == null || foreR.at == null || handR == null) return;
            Vector3 from = armR.at.position, elbow = foreR.at.position, hand = handR.position;
            float upper = Vector3.Distance(from, elbow), lower = Vector3.Distance(elbow, hand) * 1.25f;
            var way = target - from;
            float far = Mathf.Clamp(way.magnitude, Mathf.Abs(upper - lower) + 0.01f, (upper + lower) * 0.995f);
            way.Normalize();
            float along = (upper * upper + far * far - lower * lower) / (2f * far);
            // 팔꿈치는 바깥쪽 아래로 굽는다.
            var bend = Vector3.ProjectOnPlane(transform.rotation * new Vector3(0.5f, -1f, -0.4f), way).normalized;
            var joint = from + way * along + bend * Mathf.Sqrt(Mathf.Max(0f, upper * upper - along * along));
            armR.at.rotation = Quaternion.FromToRotation(elbow - from, joint - from) * armR.at.rotation;
            foreR.at.rotation = Quaternion.FromToRotation(handR.position - foreR.at.position, from + way * far - foreR.at.position) * foreR.at.rotation;
        }

        void Blink(float dt)
        {
            if (face == null) return;
            blinkLeft -= dt;
            if (blinkLeft <= -BlinkSeconds) blinkLeft = Random.Range(2f, 5f);
            face.SetBlendShapeWeight(blink, blinkLeft < 0f ? 100f : 0f);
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
