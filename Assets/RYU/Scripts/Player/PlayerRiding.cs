using UnityEngine;

namespace TinyWorld
{
    public class PlayerRiding : IRider, IInputListener
    {
        const float MountRange = 5f;

        readonly IRideInput input;
        readonly Transform body;
        readonly IPose pose;
        readonly IField field;
        readonly ICompanions companions;
        readonly ISupplies supplies;

        public Creature Mount { get; private set; }
        public bool CanRide => Mount == null && AllyNear && Obstacle == null;

        bool AllyNear => companions.Ally != null && Vector3.Distance(companions.Ally.transform.position, body.position) < MountRange;
        string Obstacle => supplies.Count(Craft.Saddle) == 0 ? "안장이 없습니다. C로 만드세요"
            : companions.Ally.Level < Creature.RideLevel ? $"레벨 {Creature.RideLevel}부터 탈 수 있습니다" : null;

        public PlayerRiding(IRideInput input, Transform body, IPose pose, IField field, ICompanions companions, ISupplies supplies)
        {
            this.input = input;
            this.body = body;
            this.pose = pose;
            this.field = field;
            this.companions = companions;
            this.supplies = supplies;
        }

        public void Connect() => input.RidePressed += Toggle;
        public void Disconnect() => input.RidePressed -= Toggle;

        void Toggle()
        {
            if (!field.CanControl) return;
            if (Mount != null) { Dismount(); return; }
            if (!AllyNear) return;
            string obstacle = Obstacle;
            if (obstacle != null)
            {
                Sfx.Play(Sound.Deny);
                GameUI.Instance.Toast(obstacle);
                return;
            }
            Mount = companions.Ally;
            Mount.SetRidden(true);
            pose.Squash(-1f);
            Sfx.Play(Sound.Summon, 0.6f);
            Fx.Ring(body.position, Palette.Cream, 2.5f);
        }

        public void Dismount()
        {
            if (Mount == null) return;
            Mount.SetRidden(false);
            Mount.Teleport(body.position + body.right * 1.6f + Vector3.up * 0.3f);
            Mount = null;
        }
    }
}
