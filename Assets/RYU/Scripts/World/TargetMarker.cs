using UnityEngine;

namespace TinyWorld
{
    /// 조준한 적 발밑의 고리. 잡을 수 있으면 마법진으로 바뀐다. 비바리움 안에서는 꾸밀 자리를 보여준다.
    public class TargetMarker : MonoBehaviour
    {
        public Renderer aim;
        public Renderer capturable;

        void LateUpdate()
        {
            var game = GameManager.Instance;
            bool active = game.CanControl && !game.InsideVivarium;
            var shrinkable = active ? game.player.AimedShrinkable() : null;
            bool canShrink = shrinkable != null && shrinkable.CanShrink(out _);
            var enemy = active && !canShrink ? game.player.AimedEnemy() : null;

            capturable.enabled = canShrink;
            aim.enabled = enemy != null;
            if (canShrink) Place(capturable.transform, shrinkable.transform.position, (shrinkable is Combatant c ? c.Radius : 1f) * 3.4f + Mathf.Sin(Time.time * 7f) * 0.2f);
            if (enemy != null) Place(aim.transform, enemy.transform.position, enemy.Radius * 3f);
            if (game.player.BrushPoint == null) return;
            aim.enabled = true;
            Place(aim.transform, game.player.BrushPoint.Value, 3.2f);
        }

        static void Place(Transform t, Vector3 position, float size)
        {
            t.position = position + Vector3.up * 0.09f;
            t.localScale = new Vector3(size, size, 1f);
        }
    }
}
