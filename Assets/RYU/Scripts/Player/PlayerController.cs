using UnityEngine;

namespace TinyWorld
{
    public class PlayerController : Combatant, IMotor, IStriker
    {
        public float maxHp = 120f;
        public float hpPerLevel = 10f;
        public float swingDamage = 14f;
        public float damagePerLevel = 2f;
        public Transform model;
        public ThirdPersonCamera view;
        public InputReader input;

        [SerializeField] PlayerMovement movement = new PlayerMovement();
        [SerializeField] PlayerGathering gathering = new PlayerGathering();

        readonly PlayerNet net = new PlayerNet();
        readonly PlayerAttack attack = new PlayerAttack();
        readonly PlayerCatcher catcher = new PlayerCatcher();

        GameManager game;
        PlayerAim aim;
        PlayerRiding riding;
        PlayerVisual visual;
        IInputListener[] listeners;
        ITickable[] tickables;
        IControllable[] controllables;

        public Growth Growth { get; private set; } = new Growth();
        public float Attack => (swingDamage + damagePerLevel * (Growth.Level - 1)) * game.Workshop.Weapon.damage;
        public Combatant FocusTarget => attack.Target;
        public Creature Mount => riding.Mount;
        public bool Surfing => Mount != null && Mount.OnBoard;
        public bool CanRide => riding.CanRide;
        public float RunBlend => visual.RunBlend;
        public bool Climbing => !Body.enabled;
        public bool Grounded => !Climbing && Body.isGrounded;

        Vector3 IMotor.Velocity => Body.velocity;
        bool IMotor.Stuck => Climbing;
        float IMotor.Pace => Pace;
        float IMotor.FallSpeed { get => fallSpeed; set => fallSpeed = value; }
        float IMotor.GravityScale { set => gravity = Gravity * value; }

        void Awake()
        {
            Team = Team.Player;
            Label = "채집가";
            Body.excludeLayers = 1 << WorldLayout.ShoreLayer;
            MaxHp = Hp = maxHp;
            flash = gameObject.AddComponent<HitFlash>();
            flash.Bind(model);
            Assemble();
        }

        void Assemble()
        {
            game = GameManager.Instance;
            var supplies = game.Workshop;
            var pose = new PlayerPose();
            aim = new PlayerAim(transform, view.transform);
            riding = new PlayerRiding(input, transform, pose, game, game, supplies);
            movement.Init(input, this, riding, pose, game, view);
            attack.Init(input, this, riding, this, supplies, net, aim);
            catcher.Init(input, this, riding, supplies, net, aim);
            gathering.Init(input, this, game, net);
            visual = new PlayerVisual(model, this, movement, riding, supplies, pose, net, Body.skinWidth, game.database.weapons);

            listeners = new IInputListener[] { movement, attack, catcher, gathering, riding, new PlayerCommands(input, game, game, game) };
            tickables = new ITickable[] { movement, gathering, net, pose, visual, new PlayerFootsteps(this, riding, visual) };
            controllables = new IControllable[] { movement, gathering, catcher, attack };
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            foreach (var listener in listeners) listener.Connect();
            view.Connect(input);
            input.Enable();
        }

        protected override void OnDisable()
        {
            input.Disable();
            view.Disconnect(input);
            foreach (var listener in listeners) listener.Disconnect();
            base.OnDisable();
        }

        void Update()
        {
            foreach (ITickable tickable in tickables) tickable.Tick();
            if (!game.CanControl)
            {
                if (!Climbing) Move(Vector3.zero);
                return;
            }
            foreach (IControllable controllable in controllables) controllable.Control();
        }

        void OnControllerColliderHit(ControllerColliderHit hit) => movement.Touch(hit.normal);

        public void Restore(int level, int exp)
        {
            Growth = new Growth(level, Growth.Max, exp);
            Level = level;
            MaxHp = Hp = maxHp + hpPerLevel * (level - 1);
        }

        public bool GainExp(int amount)
        {
            int levels = Growth.Gain(amount);
            if (levels == 0) return false;
            Level = Growth.Level;
            MaxHp += hpPerLevel * levels;
            if (!IsDown) HealFull();
            return true;
        }

        public void HealFull() => Hp = MaxHp;
        public void Heal(float ratio) => Hp = Mathf.Min(MaxHp, Hp + MaxHp * ratio);

        public void Drain(float amount, float floor)
        {
            if (Hp <= MaxHp * floor) return;
            Hp = Mathf.Max(MaxHp * floor, Hp - amount);
            if (IsDown) OnDown();
        }

        public Combatant AimedEnemy() => aim.Enemy();
        public IShrinkable AimedShrinkable() => catcher.Aimed;
        public void ForgetTarget(Combatant target) => attack.Forget(target);
        public void DelayScoop(float seconds) => gathering.Delay(seconds);
        public void Dismount() => riding.Dismount();

        void IMotor.Move(Vector3 velocity) => Move(velocity);
        void IMotor.Climb(Vector3 velocity) => Body.Move(velocity * Time.deltaTime);
        void IMotor.Unstick(Vector3 position) => Teleport(position);
        void IMotor.Stick(Vector3 position, Quaternion rotation)
        {
            Body.enabled = false;
            transform.SetPositionAndRotation(position, rotation);
        }
        void IMotor.Face(Vector3 direction, float speed) => Face(direction, speed);
        void IStriker.Strike(Combatant target, float share) => target.TakeDamage(Attack * share, game.Workshop.Weapon.element, this);
        void IStriker.Launch(ShotKind kind, Vector3 from, Vector3 direction, float share, Combatant target) =>
            WeaponShot.Launch(kind, this, game.Workshop.Weapon, Attack * share, from, direction, target);
        void IStriker.Shoot(Vector3 from, Vector3 direction, float speed, float range, Combatant target) =>
            Projectile.Launch(this, from, direction, speed, Attack, Element.None, target, game.database.cotton, range / speed);

        protected override float SwimSpeed(float lift) => movement.SwimSpeed(lift > SubmergedDepth, base.SwimSpeed(lift));
        public bool Launched => movement.Launched;
        protected override bool Planted => base.Planted && !movement.OnSteep;
        protected override float FloatHeight => Surfing ? WorldLayout.WaterLevel - 0.08f : base.FloatHeight;

        const float HopHeight = 0.3f;
        protected override bool OverGround => !Grounded && !Climbing && !Swimming
            && transform.position.y - WorldLayout.Height(transform.position.x, transform.position.z) > HopHeight;

        public override bool Evading => movement.Safe || !game.CanTakeDamage;
        protected override float LeadSpeed => movement.TopSpeed;

        public override void TakeDamage(float amount, Element element, Combatant source)
        {
            if (Evading)
            {
                if (movement.Safe) movement.Slip();
                return;
            }
            base.TakeDamage(amount, element, source);
            if (source != null) Feel.Knock(transform.position - source.transform.position, 0.3f, 0.12f);
        }

        protected override void ShowHit(Element element, float multiplier)
        {
            flash.Play();
            Fx.Impact(Center, ElementChart.Color(element), false);
            Sfx.Play(Sound.Hurt);
            GameUI.Instance.HurtFlash();
        }

        protected override void OnDown() => game.OnPlayerDown();
    }
}
