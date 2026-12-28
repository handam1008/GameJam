using UnityEngine;

namespace TinyWorld
{
    public class TargetMarker : MonoBehaviour
    {
        public Renderer aim;
        public Renderer capturable;

        MaterialPropertyBlock block;

        void Awake() => block = new MaterialPropertyBlock();

        void LateUpdate()
        {
            var game = GameManager.Instance;
            bool active = game.CanControl;
            var shrinkable = game.CatchTarget;
            bool canShrink = shrinkable != null;
            var enemy = active && !canShrink ? game.player.AimedEnemy() : null;

            capturable.enabled = canShrink;
            aim.enabled = enemy != null;
            if (canShrink)
            {
                block.SetColor("_Color", Palette.Chance(shrinkable.CatchChance).Bright(1.8f));
                capturable.SetPropertyBlock(block);
                Place(capturable.transform, shrinkable.transform.position, (shrinkable is Combatant c ? c.Radius : 1f) * 3.4f + Mathf.Sin(Time.time * 7f) * 0.2f);
            }
            if (enemy != null) Place(aim.transform, enemy.transform.position, enemy.Radius * 3f);
        }

        static void Place(Transform t, Vector3 position, float size)
        {
            t.position = position + Vector3.up * 0.09f;
            t.localScale = new Vector3(size, size, 1f);
        }
    }
}
