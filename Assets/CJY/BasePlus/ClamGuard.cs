using System.Linq;
using TinyWorld;
using UnityEngine;

namespace BasePlus
{
    /// 큰 진주조개 앞에서 E를 연타하면 물이 계속 담겨 조개를 여러 번 먹는 것처럼 보인다. 조개 앞에서는 떠 담기를 쉰다.
    public class ClamGuard
    {
        const string Clam = "진주조개";
        const float Reach = 2.6f, Pause = 0.3f;

        readonly GameManager game;
        readonly (Vector3 at, float reach)[] clams;

        public ClamGuard(GameManager game)
        {
            this.game = game;
            clams = Object.FindObjectsByType<Transform>().Where(t => t.name.EndsWith(Clam)).Select(t => (t.position, Reach * t.lossyScale.x + 1f)).ToArray();
        }

        public void Update()
        {
            var here = game.player.transform.position;
            foreach (var (at, reach) in clams)
                if ((at - here).sqrMagnitude < reach * reach) { game.player.DelayScoop(Pause); return; }
        }
    }
}
