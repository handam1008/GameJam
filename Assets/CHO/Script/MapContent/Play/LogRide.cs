using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TinyWorld
{
    /// <summary>통나무 급류. 통나무에 올라 강을 따라 내려가며 좌우로 피하고 뛰어넘는다.</summary>
    public class LogRide : MiniGame
    {
        const float Slow = 6f, Fast = 12.5f, Steer = 8.5f, Gravity = 24f, Hop = 9f, Deck = 0.62f, HitWait = 1.1f;

        public enum Kind { Acorn, Rock, Beam }

        [Serializable]
        public class Thing
        {
            public Kind kind;
            [Tooltip("출발에서 잰 거리")] public float along;
            [Tooltip("강 가운데에서 오른쪽으로")] public float side;
            [Tooltip("물 위 높이")] public float lift;
            public Transform body;
            [NonSerialized] public bool gone;
        }

        [Tooltip("강 가운데를 따라가는 점")] public Vector3[] river = new Vector3[0];
        public float halfWidth = 3.6f;
        public Thing[] things = new Thing[0];
        [Tooltip("타고 가는 통나무")] public Transform log;
        [Tooltip("끝나고 돌아오는 자리")] public Transform back;

        float along, side, speed, lift, rise, sway, hurt;
        float[] lengths;
        int score;
        bool aboard;

        static Keyboard Keys => Keyboard.current;
        static Gamepad Pad => Gamepad.current;

        protected override void Awake()
        {
            base.Awake();
            log.gameObject.SetActive(false);
            Show(false);
            lengths = new float[river.Length];
            for (int i = 1; i < river.Length; i++) lengths[i] = lengths[i - 1] + Vector3.Distance(river[i - 1], river[i]);
        }

        void Show(bool on)
        {
            foreach (var t in things) t.body.gameObject.SetActive(on);
        }

        (Vector3 at, Vector3 way) River(float far)
        {
            int i = Array.BinarySearch(lengths, far);
            if (i < 0) i = ~i;
            i = Mathf.Clamp(i, 1, river.Length - 1);
            Vector3 at = Vector3.Lerp(river[i - 1], river[i], Mathf.InverseLerp(lengths[i - 1], lengths[i], far));
            Vector3 before = river[Mathf.Max(0, i - 3)], after = river[Mathf.Min(river.Length - 1, i + 2)];
            return (at, (after - before).normalized);
        }

        protected override IEnumerator Ready()
        {
            yield return base.Ready();
            var (at, way) = River(0f);
            yield return Game.TravelTo(at + Vector3.up * Deck, Quaternion.LookRotation(way).eulerAngles.y, () =>
            {
                along = side = lift = rise = sway = hurt = 0f;
                speed = 0f;
                score = 0;
                foreach (var t in things) t.gone = false;
                Show(true);
                foreach (var prop in props) prop.gameObject.SetActive(false);
                log.gameObject.SetActive(true);
                Game.player.Dismount();
                Game.player.enabled = false;
                aboard = true;
            });
        }

        protected override void Begin() => speed = Slow;

        protected override void Clear() { }

        protected override IEnumerator Leave()
        {
            aboard = false;
            Game.player.enabled = true;
            yield return Game.TravelTo(back.position, back.eulerAngles.y, () =>
            {
                log.gameObject.SetActive(false);
                Show(false);
            });
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            if (aboard && Game != null && Game.player != null) Game.player.enabled = true;
            aboard = false;
        }

        // 카메라보다 먼저 자리를 옮겨야 떨리지 않는다
        void Update()
        {
            if (!aboard) return;
            float turn = 0f;
            bool hop = false;
            if (Playing && Game.CanControl)
            {
                if (Keys != null)
                {
                    turn += (Keys.dKey.isPressed || Keys.rightArrowKey.isPressed ? 1f : 0f) - (Keys.aKey.isPressed || Keys.leftArrowKey.isPressed ? 1f : 0f);
                    hop |= Keys.spaceKey.wasPressedThisFrame;
                }
                if (Pad != null)
                {
                    turn += Pad.leftStick.x.ReadValue();
                    hop |= Pad.buttonSouth.wasPressedThisFrame;
                }
                Ride(Mathf.Clamp(turn, -1f, 1f), hop);
            }
            Place(turn);
        }

        /// <summary>한 프레임을 나아간다</summary>
        public void Ride(float turn, bool hop)
        {
            float dt = Time.deltaTime, was = along;
            hurt -= dt;
            speed = Mathf.MoveTowards(speed, Fast, (hurt > 0f ? 2f : 5f) * dt);
            along += speed * dt;
            side = Mathf.Clamp(side + turn * Steer * dt, -halfWidth, halfWidth);
            if (hop && lift <= 0f)
            {
                rise = Hop;
                Sfx.Play(Sound.Jump, 0.6f);
            }
            rise -= Gravity * dt;
            bool flying = lift > 0f;
            lift = Mathf.Max(0f, lift + rise * dt);
            if (lift <= 0f)
            {
                if (flying) Splash(1f);
                rise = 0f;
            }
            foreach (var t in things)
                if (!t.gone && t.along > was - 1f && t.along <= along + 1f) Meet(t);
            if (lift <= 0f && UnityEngine.Random.value < dt * 16f) Fx.Trail(log.position + UnityEngine.Random.insideUnitSphere * 1.2f, Palette.Cream, 0.4f);
            PlayBoard.Show(score.ToString(), "", 1f - along / lengths[lengths.Length - 1]);
            if (along >= lengths[lengths.Length - 1]) Finish(score);
        }

        void Meet(Thing t)
        {
            float away = Mathf.Abs(side - t.side);
            if (t.kind == Kind.Acorn)
            {
                if (away > 1.35f || Mathf.Abs(lift + 0.9f - t.lift) > 1.35f) return;
                t.gone = true;
                t.body.gameObject.SetActive(false);
                score++;
                Fx.Burst(t.body.position, Palette.Gold, 8, 4f);
                Sfx.Play(Sound.Orb, 0.6f, 0f, 1f + Mathf.Repeat(score, 10) * 0.05f);
                return;
            }
            bool hit = t.kind == Kind.Rock ? away < 1.7f && lift < 1.5f : lift < 0.75f;
            if (!hit || hurt > 0f) return;
            hurt = HitWait;
            speed = Slow * 0.6f;
            score = Mathf.Max(0, score - 3);
            Splash(1.6f);
            Fx.WorldText(log.position + Vector3.up * 3f, "-3", Palette.Danger, 0.2f);
            Sfx.Play(Sound.Slam, 0.6f);
            Feel.Shake(0.45f);
            // 바위는 옆으로 밀려나고, 가로 통나무는 타 넘는다
            if (t.kind == Kind.Rock) side = Mathf.Clamp(t.side + (side >= t.side ? 2f : -2f), -halfWidth, halfWidth);
            else rise = Hop * 0.8f;
            if (t.kind == Kind.Beam) lift = 0.01f;
        }

        void Splash(float size)
        {
            var at = new Vector3(log.position.x, WorldLayout.WaterLevel + 0.05f, log.position.z);
            Fx.Ring(at, Palette.Cream, 3f * size, 0.5f);
            Fx.Burst(at, Palette.Wind, (int)(14 * size), 5f);
            Sfx.Play(Sound.Water, 0.5f);
        }

        void Place(float turn)
        {
            var (at, way) = River(along);
            var right = Vector3.Cross(Vector3.up, way);
            sway = Mathf.Lerp(sway, turn, 6f * Time.deltaTime);
            float bob = lift > 0f ? 0f : Mathf.Sin(Time.time * 5f) * 0.07f;
            log.position = at + right * side + Vector3.up * (lift + bob);
            float nose = lift > 0f ? Mathf.Clamp(-rise * 2f, -16f, 16f) : Mathf.Sin(Time.time * 4f) * 2f;
            log.rotation = Quaternion.LookRotation(way) * Quaternion.Euler(nose, sway * 14f, -sway * 10f);
            var body = Game.player.transform;
            body.position = log.position + log.up * Deck;
            body.rotation = Quaternion.LookRotation(way) * Quaternion.Euler(0f, sway * 18f, 0f);
            Game.view.Yaw = Mathf.LerpAngle(Game.view.Yaw, Quaternion.LookRotation(way).eulerAngles.y, 5f * Time.deltaTime);
            Game.view.Pitch = Mathf.Lerp(Game.view.Pitch, 17f, 3f * Time.deltaTime);
        }
    }
}
