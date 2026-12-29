using System.Reflection;
using TinyWorld;
using UnityEngine;

namespace BasePlus
{
    /// 사다리에 매달린 동안 몸을 사다리 한가운데에 붙잡아 두고, 물에서 올라탔으면 헤엄을 끝낸다.
    /// 원래 게임은 오르는 몸을 계속 앞으로 민다. 등대는 위로 갈수록 벽이 안으로 들어가서 몸이 사다리 뒤로 빠지므로 바깥쪽으로도 당긴다.
    public class LadderGuard
    {
        // 전망탑 사다리는 9.6m이고 벽이 곧아서 그대로 둔다.
        const float Tall = 9.7f, Outside = -0.14f, Landing = 0.4f, Pull = 8f, Centre = 3f;
        const float Toward = 0.3f, Away = -0.5f, DeepBody = 0.7f, DeepWater = 1f;
        const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        static readonly FieldInfo Stick = typeof(PlayerMovement).GetField("stick", Hidden);
        static readonly PropertyInfo Swims = typeof(Combatant).GetProperty("Swimming", Hidden), Sunk = typeof(Combatant).GetProperty("Submerged", Hidden);

        readonly GameManager game;
        readonly PlayerController player;
        readonly CharacterController body;
        readonly PlayerMovement movement;
        Vector2 pressed;
        float from;
        bool holding, lent;

        public LadderGuard(GameManager game)
        {
            this.game = game;
            player = game.player;
            body = player.GetComponent<CharacterController>();
            movement = typeof(PlayerController).GetField("movement", Hidden)?.GetValue(player) as PlayerMovement;
        }

        /// 매달린 동안에는 시점이 비스듬해도 앞으로 누르면 곧장 오르고, 옆으로 누르면 그 자리에 머문다. 사다리 반대쪽으로 누르면 원래대로 내린다.
        public void Before()
        {
            from = player.transform.position.y;
            lent = false;
            if (!holding || !game.CanControl || movement == null || Stick == null) return;
            var ladder = Ladder.At(player.transform.position);
            if (ladder == null) return;
            pressed = (Vector2)Stick.GetValue(movement);
            if (pressed == Vector2.zero) return;
            var yaw = Quaternion.Euler(0f, player.view.Yaw, 0f);
            var up = Vector3.ProjectOnPlane(ladder.transform.forward, Vector3.up).normalized;
            float toward = Vector3.Dot(yaw * new Vector3(pressed.x, 0f, pressed.y).normalized, up);
            if (toward < Away) return;
            var way = Quaternion.Inverse(yaw) * up;
            Stick.SetValue(movement, toward > Toward || pressed.y > Toward ? new Vector2(way.x, way.z) : Vector2.zero);
            lent = true;
        }

        public void After()
        {
            if (lent) Stick.SetValue(movement, pressed);
            lent = false;
            var ladder = player.Mount != null || player.Grounded || !body.enabled || !game.CanControl ? null : Ladder.At(player.transform.position);
            // 원래 게임은 매달린 동안 떨어지는 빠르기를 0으로 붙잡아 둔다. 물에서는 가만히 떠 있을 때도 0에 가까워서, 실제로 올라가기 시작했는지도 본다.
            holding = ladder != null && Mathf.Abs(((IMotor)player).FallSpeed) < 0.01f
                && (!player.Swimming || player.transform.position.y - from > 0.3f * Time.deltaTime);
            if (!holding)
            {
                if (ladder != null) Lean(ladder);
                return;
            }
            Dry();
            float side = Vector3.Dot(player.transform.position - ladder.transform.position, ladder.transform.right);
            if (Mathf.Abs(side) > 0.01f) body.Move(-ladder.transform.right * Mathf.Clamp(side, -Centre * Time.deltaTime, Centre * Time.deltaTime));
            Lean(ladder);
        }

        void Lean(Ladder ladder)
        {
            if (ladder.height < Tall || Vector3.Angle(ladder.transform.up, Vector3.up) > 0.5f) return;
            var at = ladder.transform.InverseTransformPoint(player.transform.position);
            if (at.z <= Outside || at.y > ladder.height - Landing) return;
            body.Move(-ladder.transform.forward * Mathf.Min(at.z - Outside, Pull * Time.deltaTime));
        }

        /// 원래 게임은 사다리를 오르는 동안 헤엄치는지를 다시 재지 않아서, 물 밖에서도 헤엄치는 자세로 남는다.
        void Dry()
        {
            if (player.Swimming) Swims?.SetValue(player, false);
            // 물속 사다리에서는 아직 숨을 쉴 수 없다.
            float depth = WorldLayout.WaterLevel - body.height * player.transform.localScale.y * DeepBody - player.transform.position.y;
            if (player.Submerged && depth <= DeepWater) Sunk?.SetValue(player, false);
        }
    }
}
