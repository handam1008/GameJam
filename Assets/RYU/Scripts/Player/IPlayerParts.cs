using UnityEngine;

namespace TinyWorld
{
    public interface IInputListener
    {
        void Connect();
        void Disconnect();
    }

    public interface ITickable
    {
        void Tick();
    }

    public interface IControllable
    {
        void Control();
    }

    public interface IMotor
    {
        Transform transform { get; }
        Vector3 Center { get; }
        Vector3 Velocity { get; }
        bool Grounded { get; }
        bool Swimming { get; }
        bool Submerged { get; }
        bool Stuck { get; }
        float Pace { get; }
        float FallSpeed { get; set; }
        float GravityScale { set; }

        void Move(Vector3 velocity);
        void Climb(Vector3 velocity);
        void Stick(Vector3 position, Quaternion rotation);
        void Unstick(Vector3 position);
        void Push(Vector3 direction, float strength);
        void Face(Vector3 direction, float speed = 12f);
    }

    public interface IStriker
    {
        void Strike(Combatant target, float share = 1f);
        void Launch(ShotKind kind, Vector3 from, Vector3 direction, float share, Combatant target);
        void Shoot(Vector3 from, Vector3 direction, float speed, float range, Combatant target);
    }

    public interface IRider
    {
        Creature Mount { get; }
    }

    public interface IRunner
    {
        float RunRatio { get; }
    }

    public interface IPose
    {
        void Squash(float amount);
        void Roll();
    }
}
