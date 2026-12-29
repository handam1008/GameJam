using System;
using System.Reflection;
using SnailPlus;
using TinyWorld;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace BasePlus
{
    /// 숫자키나 휠로 달팽이를 고르고 E로 꺼내거나 넣는다. 고른 칸은 커진다. 들판과 비바리움이 같은 선택을 쓴다.
    public class SnailPick
    {
        const float SummonCooldown = 2f;
        const float TapSeconds = 0.25f, WheelGap = 0.07f;
        const float Picked = 1.4f, Unpicked = 0.88f, OutScale = 1.25f, PickedInside = 1.28f;

        /// E는 길게 누르면 원래대로 흙을 푼다. 짧게 눌렀는지 알 때까지만 흙 푸기를 미룬다.
        static readonly FieldInfo ScoopLeft = typeof(PlayerController).GetField("scoopLeft", BindingFlags.Instance | BindingFlags.NonPublic);

        readonly Host host;
        readonly NumberKeys numbers = new NumberKeys();
        readonly VivariumPanel panel;
        readonly float[] sizes, inside;
        readonly RectTransform tag;
        readonly Text tagText, callText;
        float pressedAt = -1f, wheelAt, readyAt;
        bool swallow;
        int openFrames;
        CreatureInstance lastOut;

        public int Selected { get; private set; }
        GameManager Game => host.Game;
        CreatureInstance[] Slots => Game.Vivarium.Slots;
        public CreatureInstance Snail => Slots[Selected];
        float Wait => Mathf.Max(0f, readyAt - Time.time);
        bool Free => Game.CanControl && !host.Yard.Placing && host.Yard.Near == null && Game.NearLandmark == null;

        public SnailPick(Host host)
        {
            this.host = host;
            panel = host.Ui.vivarium;
            sizes = new float[Slots.Length];
            inside = new float[Slots.Length];
            Array.Fill(sizes, 1f);
            Array.Fill(inside, 1f);
            tag = PlusUi.Rect("PickTag", host.Ui.slots[0].transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(160f, 22f));
            tagText = PlusUi.Label("Text", tag, Vector2.one * 0.5f, Vector2.zero, new Vector2(160f, 22f), 16, TextAnchor.MiddleCenter);
            tagText.color = Palette.Gold;
            callText = panel.callButton.GetComponentInChildren<Text>(true);
            foreach (var cell in panel.residents) cell.gameObject.AddComponent<WheelCell>().turned = StepInside;
            WheelArea();
        }

        /// 칸 사이 빈틈에서도 휠이 먹도록 칸들 뒤에 보이지 않는 판을 깐다.
        void WheelArea()
        {
            var parent = (RectTransform)panel.residents[0].transform.parent;
            Vector2 min = Vector2.one * float.MaxValue, max = -min;
            foreach (var cell in panel.residents)
            {
                var box = RectTransformUtility.CalculateRelativeRectTransformBounds(parent, cell.transform);
                min = Vector2.Min(min, box.min);
                max = Vector2.Max(max, box.max);
            }
            var area = PlusUi.Rect("WheelArea", parent, Vector2.one * 0.5f, Vector2.one * 0.5f, Vector2.zero, max - min + Vector2.one * 24f);
            area.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            area.localPosition = (min + max) * 0.5f;
            area.SetAsFirstSibling();
            area.gameObject.AddComponent<Image>().color = Color.clear;
            area.gameObject.AddComponent<WheelCell>().turned = StepInside;
        }

        // ---------- 고르기 ----------
        int Next(int step)
        {
            for (int i = 1; i <= Slots.Length; i++)
            {
                int at = ((Selected + step * i) % Slots.Length + Slots.Length) % Slots.Length;
                if (Slots[at] != null) return at;
            }
            return Selected;
        }

        /// 빈 칸은 건너뛴다.
        public bool Step(int step)
        {
            int next = Next(step);
            if (next == Selected || Time.unscaledTime - wheelAt < WheelGap) return false;
            wheelAt = Time.unscaledTime;
            Selected = next;
            Sfx.Play(Sound.Hover, 0.6f, 0f, 1f + next * 0.08f);
            return true;
        }

        void Choose(int slot)
        {
            if (slot == Selected || Slots[slot] == null) return;
            Selected = slot;
            pressedAt = -1f;
            Sfx.Play(Sound.Hover, 0.6f, 0f, 1f + slot * 0.08f);
        }

        void StepInside(int step)
        {
            if (panel.breed.activeSelf || !Step(step)) return;
            Show(Selected);
        }

        /// 이미 고른 칸을 다시 누르면 가까이 보기가 열리므로 다른 칸일 때만 누른다.
        void Show(int slot)
        {
            if (!panel.breed.activeSelf && !panel.residents[slot].mark.enabled) panel.residents[slot].button.onClick.Invoke();
        }

        // ---------- 입력 ----------
        public void Dispose() => numbers.Dispose();

        public void Update()
        {
            if (Game.Vivarium.Out != lastOut)
            {
                lastOut = Game.Vivarium.Out;
                int slot = Array.IndexOf(Slots, lastOut);
                if (lastOut != null && slot >= 0) Selected = slot;
                // 비바리움 화면에서 꺼내도 똑같이 기다리게 한다.
                if (lastOut != null) readyAt = Time.time + SummonCooldown;
            }
            if (Snail == null) Selected = Next(1);

            int number = numbers.Take();
            var keyboard = Keyboard.current;
            var mouse = Mouse.current;
            if (keyboard == null || mouse == null) return;
            if (swallow)
            {
                swallow = keyboard.eKey.isPressed;
                HoldScoop(0.1f);
            }
            if (!Game.CanControl) { pressedAt = -1f; return; }

            if (number >= 0) Choose(number);
            float wheel = mouse.scroll.ReadValue().y;
            if (wheel != 0f && !host.Yard.Placing) Step(wheel > 0f ? -1 : 1);

            if (keyboard.eKey.wasPressedThisFrame && Free && Snail != null && !swallow)
            {
                pressedAt = Time.unscaledTime;
                HoldScoop(TapSeconds);
            }
            if (pressedAt < 0f) return;
            if (Time.unscaledTime - pressedAt > TapSeconds) pressedAt = -1f;
            else if (keyboard.eKey.wasReleasedThisFrame)
            {
                pressedAt = -1f;
                if (Snail != null) Toggle();
            }
        }

        void HoldScoop(float seconds) => ScoopLeft?.SetValue(Game.player, seconds);

        void Toggle()
        {
            if (Game.Vivarium.Out == Snail) Game.RecallAlly();
            else if (Wait > 0f) Sfx.Play(Sound.Deny, 0.6f);
            else Game.Summon(Snail);
        }

        // ---------- 표시 ----------
        public void Late()
        {
            if (host.Ui.objective.text == "숫자키로 달팽이 꺼내기") host.Ui.objective.text = "숫자키로 고르고 E로 달팽이 꺼내기";
            if (Game.ShowHud) ShowField();
            openFrames = Game.VivariumOpen ? openFrames + 1 : 0;
            if (openFrames > 0) ShowInside();
        }

        static float Grow(float now, float goal) => Mathf.Lerp(now, goal, 1f - Mathf.Exp(-16f * Time.unscaledDeltaTime));

        void ShowField()
        {
            var slots = host.Ui.slots;
            for (int i = 0; i < slots.Length; i++)
            {
                // 꺼낸 칸은 원래 화면이 이미 키워 놓는다.
                float picked = Game.Ally != null && Game.Vivarium.Out == Slots[i] ? Picked / OutScale : Picked;
                sizes[i] = Grow(sizes[i], Snail == null ? 1f : i == Selected ? picked : Unpicked);
                slots[i].transform.localScale *= sizes[i];
            }
            tag.gameObject.SetActive(Snail != null && Free);
            if (!tag.gameObject.activeSelf) return;
            tagText.text = Snail.Fainted ? "기절" : Game.Vivarium.Out == Snail ? "E 넣기" : Wait > 0f ? $"대기 {Wait:0.0}" : "E 꺼내기";
            // 고른 칸의 바로 위에 붙인다.
            var slot = slots[Selected].transform;
            if (tag.parent != slot) tag.SetParent(slot, false);
        }

        void ShowInside()
        {
            // 여는 첫 프레임에는 칸의 선택 표시가 아직 지난번 것일 수 있다.
            if (openFrames == 2 && Snail != null) Show(Selected);
            else if (openFrames > 3)
            {
                int marked = Array.FindIndex(panel.residents, r => r.mark.enabled);
                if (marked >= 0 && Slots[marked] != null) Selected = marked;
            }
            for (int i = 0; i < panel.residents.Length; i++)
            {
                inside[i] = Grow(inside[i], i == Selected && Snail != null ? PickedInside : 1f);
                panel.residents[i].transform.localScale = Vector3.one * inside[i];
            }

            if (Wait > 0f && Snail != null && Game.Vivarium.Out != Snail)
            {
                // 패널이 매 프레임 버튼을 다시 켜므로 기다리는 동안만 꺼진다.
                panel.callButton.interactable = false;
                callText.text = $"대기 {Wait:0.0}";
            }
            if (!panel.callButton.isActiveAndEnabled || !panel.callButton.interactable) return;
            if (!callText.text.StartsWith("E ")) callText.text = "E " + callText.text;
            var focus = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
            bool typing = focus != null && focus.TryGetComponent(out InputField field) && field.isFocused;
            if (openFrames < 3 || typing || panel.breed.activeSelf || Keyboard.current == null || !Keyboard.current.eKey.wasPressedThisFrame) return;
            swallow = true; // 화면이 닫힌 뒤에도 눌려 있는 E가 흙을 푸지 않게 한다.
            panel.callButton.onClick.Invoke();
        }
    }
}
