using TinyWorld;
using UnityEngine;

namespace BasePlus
{
    /// 담을 수 있는 것 밑의 마법진을 땅 기울기에 맞춰 눕히고, 풀이나 언덕에 가려도 보이게 한다.
    public class CatchCircle
    {
        const float Lift = 0.12f, Step = 0.8f, Range = 20f;

        readonly Host host;
        readonly Renderer circle;
        readonly BodyMask mask;

        public BodyMask Mask => mask;

        public CatchCircle(Host host)
        {
            this.host = host;
            var marker = Object.FindAnyObjectByType<TargetMarker>();
            if (marker == null) return;
            circle = marker.capturable;
            circle.sharedMaterial = new Material(Resources.Load<Shader>("ClearCircle"));
            mask = new BodyMask(BodyMask.Circle, 3009);
        }

        public void Late()
        {
            if (circle == null || !circle.enabled) return;
            var target = host.Game.CatchTarget;
            if (target == null) return;
            var at = target.transform.position;
            float height = WorldLayout.Height(at.x, at.z);
            // 절벽 위나 다리처럼 지형과 떨어진 곳에서는 평평하게 둔다.
            bool onGround = Mathf.Abs(at.y - height) < 1f;
            var normal = !onGround ? Vector3.up : new Vector3(
                WorldLayout.Height(at.x - Step, at.z) - WorldLayout.Height(at.x + Step, at.z), Step * 2f,
                WorldLayout.Height(at.x, at.z - Step) - WorldLayout.Height(at.x, at.z + Step)).normalized;
            at.y = (onGround ? Mathf.Max(at.y, height) : at.y) + Lift;
            circle.transform.SetPositionAndRotation(at, Quaternion.FromToRotation(Vector3.up, normal) * Quaternion.Euler(90f, 0f, 0f));
            Cover((Component)target);
        }

        void Cover(Component target)
        {
            mask.Clear();
            var player = host.Game.player;
            mask.Add(player);
            foreach (var body in Combatant.All)
                if (body != player && body != target && (body.transform.position - player.transform.position).sqrMagnitude < Range * Range) mask.Add(body);
            if (target != player) mask.Add(target);
        }
    }
}
