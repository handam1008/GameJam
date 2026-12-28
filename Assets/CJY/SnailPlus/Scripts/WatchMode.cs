using System;
using System.Linq;
using TinyWorld;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace SnailPlus
{
    /// 감상 모드: 화면을 비우고 카메라가 천천히 돈다. 달팽이를 누르면 따라간다.
    public class WatchMode
    {
        const float TurnSpeed = 5f, CutSeconds = 14f, QuietSeconds = 3f, ClickPixels = 6f;

        readonly GameManager game;
        readonly TankCamera camera;
        readonly Action left;
        readonly RectTransform root;
        readonly CanvasGroup controls;
        readonly Text caption;
        CreatureInstance followed;
        Vector3 lookAt;
        float yaw, pitch, distance, reach, quiet, cut, dragged, time;

        public bool Open { get; private set; }

        public WatchMode(GameManager game, TankCamera camera, Action left)
        {
            this.game = game;
            this.camera = camera;
            this.left = left;
            var panel = GameUI.Instance.vivarium.transform;
            root = PlusUi.Screen("WatchMode", panel.parent);
            root.SetSiblingIndex(panel.GetSiblingIndex() + 1);
            controls = root.gameObject.AddComponent<CanvasGroup>();
            PlusUi.TextButton("Exit", root, Vector2.one, new Vector2(-32f, -24f), new Vector2(150f, 40f), "돌아가기 Esc", 22, Exit);
            caption = PlusUi.Label("Caption", root, new Vector2(0.5f, 0f), new Vector2(0f, 40f), new Vector2(900f, 80f), 26, TextAnchor.LowerCenter);
            root.gameObject.SetActive(false);
        }

        public void Enter()
        {
            Open = true;
            var to = game.tank.transform.InverseTransformPoint(camera.Camera.transform.position);
            yaw = Mathf.Atan2(-to.x, -to.z) * Mathf.Rad2Deg;
            pitch = 20f;
            distance = reach = game.tank.Sim.size * 1.75f;
            lookAt = Middle;
            followed = null;
            quiet = cut = time = 0f;
            root.gameObject.SetActive(true);
            controls.alpha = 1f;
            Sfx.Play(Sound.Page, 0.5f, 0f, 1.2f);
        }

        public void Exit()
        {
            if (!Open) return;
            Open = false;
            root.gameObject.SetActive(false);
            Cursor.visible = true;
            left();
        }

        static Vector3 Middle => Vector3.up * 1f;

        public void Tick()
        {
            if (!Open) return;
            float dt = Time.deltaTime;
            time += dt;
            if (followed != null && game.tank.ViewOf(followed) == null) Follow(null);
            if (Mouse.current != null) Control(Mouse.current);
            Wander(dt);
            Move(dt);
            Show(dt);
        }

        void Control(Mouse mouse)
        {
            var delta = mouse.delta.ReadValue();
            bool overUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
            float wheel = mouse.scroll.ReadValue().y;
            bool held = mouse.leftButton.isPressed || mouse.rightButton.isPressed;
            if (delta.sqrMagnitude > 0.5f || held || Mathf.Abs(wheel) > 0.01f) quiet = cut = 0f;
            if (mouse.leftButton.wasPressedThisFrame) dragged = overUi ? float.MaxValue : 0f;
            if (held && !overUi)
            {
                dragged += delta.magnitude;
                yaw += delta.x * 0.22f;
                pitch -= delta.y * 0.16f;
            }
            if (Mathf.Abs(wheel) > 0.01f) distance *= wheel > 0f ? 0.9f : 1.1f;
            if (mouse.leftButton.wasReleasedThisFrame && dragged < ClickPixels) Follow(game.tank.PickResident(camera.PointerRay(mouse.position.ReadValue())));
        }

        /// 한동안 손대지 않으면 전체와 달팽이를 번갈아 비춘다.
        void Wander(float dt)
        {
            quiet += dt;
            if ((cut += dt) < CutSeconds) return;
            cut = 0f;
            var others = game.Vivarium.Residents.Where(c => c != followed && game.tank.ViewOf(c) != null).ToArray();
            Follow(followed != null || others.Length == 0 ? null : others[UnityEngine.Random.Range(0, others.Length)]);
        }

        void Follow(CreatureInstance snail)
        {
            if (snail == followed) return;
            followed = snail;
            distance = snail == null ? game.tank.Sim.size * 1.75f : 1.4f + Height(snail) * 3.4f;
            pitch = snail == null ? 20f : 13f;
            cut = 0f;
        }

        float Height(CreatureInstance snail) => snail.species.height * game.tank.ViewOf(snail).localScale.x;

        void Move(float dt)
        {
            bool held = Mouse.current != null && (Mouse.current.leftButton.isPressed || Mouse.current.rightButton.isPressed);
            if (!held) yaw += TurnSpeed * dt;
            pitch = Mathf.Clamp(pitch, 5f, 80f);
            distance = followed != null ? Mathf.Clamp(distance, 1.1f, 9f) : Mathf.Clamp(distance, 5f, game.tank.Sim.size * 3f);
            float ease = 1f - Mathf.Exp(-2.6f * dt);
            var goal = followed != null ? game.tank.ViewOf(followed).localPosition + Vector3.up * (Height(followed) * 0.5f) : Middle;
            lookAt = Vector3.Lerp(lookAt, goal, ease);
            reach = Mathf.Lerp(reach, distance, ease);
            float sway = Mathf.Sin(time * 0.25f) * (followed != null ? 2f : 5f);
            camera.Drive(lookAt + Quaternion.Euler(Mathf.Clamp(pitch + sway, 4f, 85f), yaw, 0f) * Vector3.back * reach, lookAt);
        }

        void Show(float dt)
        {
            bool resting = quiet > QuietSeconds;
            controls.alpha = Mathf.MoveTowards(controls.alpha, resting ? 0f : 1f, 2.5f * dt);
            Cursor.visible = !resting;
            caption.text = followed != null ? Plus.Book.LabelOf(followed) : "끌어서 돌리기   휠로 다가가기   달팽이를 누르면 따라가기";
            caption.color = followed != null ? Plus.Config.ColorOf(followed.species) : Palette.Cream;
        }
    }
}
