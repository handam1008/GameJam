using UnityEngine;

namespace TinyWorld
{
    public interface IField
    {
        bool CanControl { get; }
        float SpeedScale { get; }
    }

    public interface IGatherSite
    {
        bool UseLandmark();
        void Scoop(Vector3 at);
    }

    public interface ICompanions
    {
        Creature Ally { get; }
        void UseAllySkill();
        void RecallAlly();
        void SummonSlot(int index);
    }

    public interface IPantry
    {
        void EatCake();
    }

    public interface ISupplies
    {
        bool AnyNet { get; }
        int WeaponTier { get; }
        Weapon Weapon { get; }
        int WeaponLook { get; }
        float CatchReach { get; }
        int Count(Craft craft);
    }
}
