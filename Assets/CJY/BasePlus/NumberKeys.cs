using System;
using TinyWorld;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace BasePlus
{
    /// 원래 게임은 숫자키를 누르면 바로 달팽이를 꺼낸다.
    /// 입력이 게임에 닿기 전에 숫자키만 가로채서, 칸을 고르는 데에만 쓴다.
    public class NumberKeys : IDisposable
    {
        readonly bool[] held = new bool[Vivarium.Capacity];
        int pressed = -1;

        public NumberKeys() => InputSystem.onEvent += Filter;
        public void Dispose() => InputSystem.onEvent -= Filter;

        void Filter(InputEventPtr input, InputDevice device)
        {
            if (!(device is Keyboard keyboard) || !input.IsA<StateEvent>() && !input.IsA<DeltaStateEvent>()) return;
            if (GameManager.Instance.Page == Page.Talk) return;
            for (int i = 0; i < held.Length; i++)
            {
                var key = keyboard[Key.Digit1 + i];
                if (!key.ReadValueFromEvent(input, out float value)) continue;
                bool down = value > 0.5f;
                if (down && !held[i]) pressed = i;
                held[i] = down;
                if (down) key.WriteValueIntoEvent(0f, input);
            }
        }

        /// 지난번에 물어본 뒤로 새로 눌린 칸. 없으면 -1
        public int Take()
        {
            // 창을 벗어난 동안에는 키를 뗀 것을 알 수 없다.
            if (!Application.isFocused) Array.Clear(held, 0, held.Length);
            int slot = pressed;
            pressed = -1;
            return slot;
        }
    }
}
