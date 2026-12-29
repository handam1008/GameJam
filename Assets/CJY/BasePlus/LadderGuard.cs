using TinyWorld;
using UnityEngine;

namespace BasePlus
{
    /// 사다리를 오르면 원래 게임이 몸을 계속 앞으로 민다. 등대는 위로 갈수록 벽이 안으로 들어가서 몸이 사다리 뒤로 빠진다.
    /// 꼭대기 바닥에 올라설 때까지 사다리 바깥쪽에 붙잡아 둔다.
    public class LadderGuard
    {
        // 전망탑 사다리는 9.6m이고 벽이 곧아서 그대로 둔다.
        const float Tall = 9.7f, Outside = -0.14f, Landing = 0.4f, Pull = 8f;

        readonly PlayerController player;
        readonly CharacterController body;

        public LadderGuard(GameManager game)
        {
            player = game.player;
            body = player.GetComponent<CharacterController>();
        }

        public void After()
        {
            if (player.Mount != null || player.Grounded || !body.enabled) return;
            var ladder = Ladder.At(player.transform.position);
            if (ladder == null || ladder.height < Tall || Vector3.Angle(ladder.transform.up, Vector3.up) > 0.5f) return;
            var at = ladder.transform.InverseTransformPoint(player.transform.position);
            if (at.z <= Outside || at.y > ladder.height - Landing) return;
            body.Move(-ladder.transform.forward * Mathf.Min(at.z - Outside, Pull * Time.deltaTime));
        }
    }
}
