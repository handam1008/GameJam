using UnityEngine;

namespace TinyWorld
{
    public class PlayerFootsteps : ITickable
    {
        readonly IMotor motor;
        readonly IRider rider;
        readonly PlayerVisual visual;
        float wait;

        public PlayerFootsteps(IMotor motor, IRider rider, PlayerVisual visual)
        {
            this.motor = motor;
            this.rider = rider;
            this.visual = visual;
        }

        public void Tick()
        {
            wait -= Time.deltaTime;
            if (visual.RunBlend < 0.5f || wait > 0f) return;
            if (motor.Swimming) Paddle();
            else if (motor.Grounded) Step();
        }

        void Paddle()
        {
            wait = 0.45f;
            if (motor.Submerged)
            {
                Fx.Burst(motor.Center, Palette.Cream, 3, 1.2f);
                return;
            }
            var at = motor.transform.position;
            Fx.Ring(new Vector3(at.x, WorldLayout.WaterLevel, at.z), Palette.Cream.Alpha(0.6f), 1.3f, 0.7f);
            Sfx.Play(Sound.Water, 0.18f, 0.2f);
        }

        void Step()
        {
            bool riding = rider.Mount != null;
            wait = riding ? 0.2f : 0.29f;
            Fx.Dust(motor.transform.position, riding ? 4 : 2);
            Sfx.Play(Sound.Step, 0.35f, 0.15f);
        }
    }
}
