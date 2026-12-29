using System;
using UnityEngine;

namespace TinyWorld
{
    public interface ILookInput
    {
        event Action<Vector2> Looked;
    }

    public interface IMoveInput
    {
        event Action<Vector2> Moved;
        event Action JumpPressed;
        event Action DodgePressed;
        event Action<bool> RiseHeld;
        event Action<bool> DiveHeld;
    }

    public interface IAttackInput
    {
        event Action<bool> AttackHeld;
    }

    public interface ICatchInput
    {
        event Action<bool> CatchHeld;
    }

    public interface IGatherInput
    {
        event Action<bool> GatherHeld;
    }

    public interface IRideInput
    {
        event Action RidePressed;
    }

    public interface ICommandInput
    {
        event Action CakePressed;
        event Action SkillPressed;
        event Action RecallPressed;
        event Action<int> SlotPressed;
    }
}
