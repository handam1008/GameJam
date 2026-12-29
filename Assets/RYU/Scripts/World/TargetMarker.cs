using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace TinyWorld
{
    public class TargetMarker : MonoBehaviour
    {
        public Renderer aim;

        static WhiteOutline outline;

        void OnEnable()
        {
            outline = new WhiteOutline();
            RenderPipelineManager.beginCameraRendering += Draw;
        }

        void OnDisable()
        {
            RenderPipelineManager.beginCameraRendering -= Draw;
            outline.Dispose();
        }

        void LateUpdate()
        {
            var game = GameManager.Instance;
            var shrinkable = game.CatchTarget;
            var enemy = game.CanControl && shrinkable == null ? game.player.AimedEnemy() : null;
            aim.enabled = enemy != null;
            if (enemy != null) Place(aim.transform, enemy.transform.position, enemy.Radius * 3f);

            outline.Clear();
            var usable = Usable(game, shrinkable);
            if (usable != null) Show(usable);
        }

        static Transform Usable(GameManager game, IShrinkable target)
        {
            if (target is Creature) return target.transform;
            var landmark = game.NearLandmark;
            if (landmark != null) return landmark.Shape;
            var near = game.NearInteractable;
            return near != null ? near.transform : target?.transform;
        }

        public static void Show(Transform thing) => outline.Add(thing);

        static void Draw(ScriptableRenderContext context, Camera camera)
        {
            if (!outline.Empty && camera == Camera.main) camera.GetUniversalAdditionalCameraData().scriptableRenderer.EnqueuePass(outline);
        }

        static void Place(Transform t, Vector3 position, float size)
        {
            t.position = position + Vector3.up * 0.09f;
            t.localScale = new Vector3(size, size, 1f);
        }
    }
}
