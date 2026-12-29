using System;
using UnityEngine;

namespace TinyWorld
{
    [Serializable]
    public class PlayerMovement : IInputListener, ITickable, IControllable, IRunner
    {
        const float DodgeSeconds = 0.28f;
        const float DodgeCooldown = 0.8f;
        const float SafeSeconds = 0.35f;
        const float WalkableSlope = 0.62f;
        const float CoyoteSeconds = 0.12f;
        const float SwimScale = 0.6f;
        const float DiveSpeed = 3.9f;
        const float GlideFall = 2.5f;

        public float moveSpeed = 7f;
        public float dodgeSpeed = 17f;
        public float jumpSpeed = 9.4f;
        public float rideSpeed = 12.5f;
        public float climbSpeed = 5f;

        IMoveInput input;
        IMotor motor;
        IRider rider;
        IPose pose;
        IField field;
        ThirdPersonCamera view;
        WallClimb wall;

        Vector2 stick;
        Vector3 dodgeDirection;
        Vector3 slope = Vector3.up;
        float dodgeLeft, dodgeWait, safeLeft, airTime, airSpeed;
        bool rising, diving, slipped;

        public bool Launched { get; private set; }

        public bool Dodging => dodgeLeft > 0f;
        public bool Safe => safeLeft > 0f;
        bool Riding => rider.Mount != null;
        public float TopSpeed => Riding ? rideSpeed : moveSpeed;
        bool Gliding => rising && Riding && rider.Mount.Element == Element.Wind && !motor.Grounded && !motor.Swimming && motor.FallSpeed < 0f;
        public bool OnSteep => !motor.Swimming && motor.Grounded && slope.y < WalkableSlope && !Footing;
        bool Footing => Physics.Raycast(motor.transform.position + Vector3.up * 0.5f, Vector3.down, out var ground, 0.95f, WorldLayout.Solid, QueryTriggerInteraction.Ignore) && ground.normal.y >= WalkableSlope;
        Vector3 Heading => Quaternion.Euler(0f, view.Yaw, 0f) * new Vector3(stick.x, 0f, stick.y).normalized;

        public float RunRatio
        {
            get
            {
                if (wall.Holding) return field.CanControl && wall.Moving ? 1f : 0f;
                Vector3 velocity = motor.Velocity;
                velocity.y = 0f;
                return Mathf.Clamp01(velocity.magnitude / moveSpeed);
            }
        }

        public void Init(IMoveInput input, IMotor motor, IRider rider, IPose pose, IField field, ThirdPersonCamera view)
        {
            this.input = input;
            this.motor = motor;
            this.rider = rider;
            this.pose = pose;
            this.field = field;
            this.view = view;
            wall = new WallClimb(motor, rider);
        }

        public void Connect()
        {
            input.Moved += Steer;
            input.JumpPressed += Jump;
            input.DodgePressed += Dodge;
            input.RiseHeld += Rise;
            input.DiveHeld += Dive;
        }

        public void Disconnect()
        {
            input.Moved -= Steer;
            input.JumpPressed -= Jump;
            input.DodgePressed -= Dodge;
            input.RiseHeld -= Rise;
            input.DiveHeld -= Dive;
        }

        public void Touch(Vector3 normal)
        {
            if (normal.y > 0.05f) slope = normal;
        }

        public float SwimSpeed(bool submerged, float drift)
        {
            if (field.CanControl && diving) return -DiveSpeed;
            if (!submerged) return drift;
            return field.CanControl && rising ? DiveSpeed : 0f;
        }

        public void Tick()
        {
            dodgeWait -= Time.deltaTime;
            safeLeft -= Time.deltaTime;
            wall.Tick();
        }

        public void Control()
        {
            if (Dodging) Dash();
            else Walk(Heading);
        }

        void Steer(Vector2 value) => stick = value;
        void Rise(bool value) => rising = value;
        void Dive(bool value) => diving = value;

        void Jump()
        {
            if (!field.CanControl || motor.Submerged) return;
            if (wall.Holding)
            {
                wall.Leap(jumpSpeed * 0.8f);
                pose.Squash(-1f);
                Sfx.Play(Sound.Jump, 0.6f);
                return;
            }
            if (!motor.Swimming && (airTime > CoyoteSeconds || OnSteep || motor.FallSpeed > 0f)) return;
            motor.FallSpeed = Riding ? jumpSpeed * 1.15f : jumpSpeed;
            airTime = CoyoteSeconds;
            pose.Squash(-1f);
            Fx.Dust(motor.transform.position, 5);
            Sfx.Play(Sound.Jump, 0.6f);
        }

        void Dodge()
        {
            if (!field.CanControl || dodgeWait > 0f || Riding) return;
            dodgeDirection = stick != Vector2.zero ? Heading : motor.transform.forward;
            dodgeLeft = DodgeSeconds;
            dodgeWait = DodgeCooldown;
            safeLeft = SafeSeconds;
            slipped = false;
            pose.Roll();
            Sfx.Play(Sound.Dodge);
            Fx.Dust(motor.transform.position, 8);
            Feel.Kick(6f);
        }

        public void Slip()
        {
            if (slipped) return;
            slipped = true;
            dodgeWait = 0f;
            Fx.Flash(motor.Center, Palette.Wind, 3f);
            Fx.Ring(motor.transform.position, Palette.Cream, 2.6f, 0.4f);
            Fx.WorldText(motor.Center + Vector3.up * 2.2f, "회피!", Palette.Wind, 0.28f);
            Sfx.Play(Sound.Orb, 0.9f, 0f, 1.5f);
            Feel.HitStop(0.08f);
        }

        void Dash()
        {
            dodgeLeft -= Time.deltaTime;
            motor.Face(dodgeDirection, 30f);
            motor.Move(dodgeDirection * dodgeSpeed);
            Fx.Trail(motor.Center + Vector3.up * UnityEngine.Random.Range(-0.6f, 0.6f), Palette.Cream, 0.6f);
        }

        void Walk(Vector3 direction)
        {
            if (Climb(direction) || Stick(direction)) return;
            motor.Face(direction);
            if (motor.Grounded || motor.Swimming) Launched = false;
            else if (GlideDeck.Holds(motor.transform.position)) Launched = true;
            bool gliding = Gliding;
            motor.GravityScale = gliding ? 0f : Launched && motor.FallSpeed < 0f ? 0.4f : 1f;
            if (gliding) Glide();
            float speed = TopSpeed * field.SpeedScale * motor.Pace * (motor.Swimming ? SwimScale : 1f);
            Vector3 velocity = direction * speed;
            if (OnSteep) velocity = Slide(velocity);
            bool swam = motor.Swimming;
            motor.Move(velocity);
            if (motor.Swimming)
            {
                if (!swam && airSpeed < -4f) Splash();
                airTime = airSpeed = 0f;
                return;
            }
            Land();
        }

        Vector3 Slide(Vector3 velocity)
        {
            Vector3 outward = new Vector3(slope.x, 0f, slope.z);
            float steepness = outward.magnitude;
            outward /= steepness;
            velocity -= outward * Mathf.Min(0f, Vector3.Dot(velocity, outward));
            return velocity + outward * (Mathf.Max(2f, -motor.FallSpeed) * slope.y / steepness);
        }

        void Glide()
        {
            motor.FallSpeed = Mathf.Lerp(motor.FallSpeed, -GlideFall, 6f * Time.deltaTime);
            if (UnityEngine.Random.value < 20f * Time.deltaTime) Fx.Trail(motor.Center + UnityEngine.Random.insideUnitSphere, Palette.Wind, 0.5f);
        }

        bool Climb(Vector3 direction)
        {
            var ladder = Riding ? null : Ladder.At(motor.transform.position);
            if (ladder == null) return false;
            Vector3 up = ladder.transform.forward;
            if (Vector3.Dot(direction, up) > 0.3f)
            {
                motor.Face(up, 20f);
                motor.FallSpeed = 0f;
                airTime = 0f;
                motor.Climb(Vector3.up * climbSpeed + up * 1.5f);
                return true;
            }
            if (direction != Vector3.zero || motor.Grounded || motor.FallSpeed > 0f) return false;
            motor.FallSpeed = 0f;
            return true;
        }

        bool Stick(Vector3 direction)
        {
            if (!wall.Holding && !wall.Grab(direction)) return false;
            airTime = airSpeed = 0f;
            wall.Crawl(stick, climbSpeed * field.SpeedScale * motor.Pace);
            return true;
        }

        void Splash()
        {
            var at = motor.transform.position;
            var surface = new Vector3(at.x, WorldLayout.WaterLevel, at.z);
            Fx.Burst(surface, Palette.Wind, 18, 5f);
            Fx.Ring(surface, Palette.Cream, 2.4f, 0.6f);
            Sfx.Play(Sound.Water, 0.7f);
        }

        void Land()
        {
            if (!motor.Grounded)
            {
                airTime += Time.deltaTime;
                airSpeed = motor.FallSpeed;
                return;
            }
            if (airTime > 0.25f)
            {
                pose.Squash(1f);
                Fx.Dust(motor.transform.position, airSpeed < -12f ? 14 : 6);
                Sfx.Play(Sound.Step, 0.9f);
                if (airSpeed < -16f) Feel.Shake(0.25f);
            }
            airTime = 0f;
        }
    }
}
