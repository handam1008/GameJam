using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TinyWorld
{
    [CreateAssetMenu(fileName = "InputReader", menuName = "TinyWorld/Input Reader")]
    public class InputReader : ScriptableObject, InputSystem_Actions.IPlayerActions,
        ILookInput, IMoveInput, IAttackInput, ICatchInput, IGatherInput, IRideInput, ICommandInput
    {
        public event Action<Vector2> Looked;
        public event Action<Vector2> Moved;
        public event Action JumpPressed;
        public event Action DodgePressed;
        public event Action<bool> RiseHeld;
        public event Action<bool> DiveHeld;
        public event Action<bool> AttackHeld;
        public event Action<bool> CatchHeld;
        public event Action<bool> GatherHeld;
        public event Action RidePressed;
        public event Action CakePressed;
        public event Action SkillPressed;
        public event Action RecallPressed;
        public event Action<int> SlotPressed;

        InputSystem_Actions actions;

        public void Enable()
        {
            if (actions != null) return;
            actions = new InputSystem_Actions();
            actions.Player.SetCallbacks(this);
            actions.Player.Enable();
        }

        public void Disable()
        {
            if (actions == null) return;
            actions.Player.Disable();
            actions.Dispose();
            actions = null;
        }

        public void OnMove(InputAction.CallbackContext context) => Moved?.Invoke(context.ReadValue<Vector2>());
        public void OnLook(InputAction.CallbackContext context) => Looked?.Invoke(context.ReadValue<Vector2>());
        public void OnDive(InputAction.CallbackContext context) => Hold(context, DiveHeld);

        public void OnJump(InputAction.CallbackContext context)
        {
            Press(context, JumpPressed);
            Hold(context, RiseHeld);
        }

        public void OnDodge(InputAction.CallbackContext context) => Press(context, DodgePressed);
        public void OnAttack(InputAction.CallbackContext context) => Hold(context, AttackHeld);
        public void OnCatch(InputAction.CallbackContext context) => Hold(context, CatchHeld);
        public void OnInteract(InputAction.CallbackContext context) => Hold(context, GatherHeld);
        public void OnRide(InputAction.CallbackContext context) => Press(context, RidePressed);
        public void OnCake(InputAction.CallbackContext context) => Press(context, CakePressed);
        public void OnSkill(InputAction.CallbackContext context) => Press(context, SkillPressed);
        public void OnRecall(InputAction.CallbackContext context) => Press(context, RecallPressed);

        public void OnSlot(InputAction.CallbackContext context)
        {
            if (context.performed && context.ReadValueAsButton())
                SlotPressed?.Invoke(context.action.GetBindingIndexForControl(context.control));
        }

        static void Press(InputAction.CallbackContext context, Action pressed)
        {
            if (context.performed) pressed?.Invoke();
        }

        static void Hold(InputAction.CallbackContext context, Action<bool> held)
        {
            if (context.performed) held?.Invoke(true);
            else if (context.canceled) held?.Invoke(false);
        }
    }
}
