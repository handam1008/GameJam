using UnityEngine;

namespace TinyWorld
{
    /// <summary>깊은 구멍: 조개 도시 촌장의 부탁을 받고 바닥까지 내려오면 알아차린다. 촌장은 집 안에 있어서 여기서 따로 본다.</summary>
    public class SeaHole : MonoBehaviour
    {
        const float Bottom = -52f;

        public float radius = 34f;

        void Update()
        {
            var game = GameManager.Instance;
            if (SeaChief.Step != 1 || !game.CanControl) return;
            Vector3 at = game.player.transform.position, middle = transform.position;
            if (at.y > Bottom || new Vector2(at.x - middle.x, at.z - middle.z).sqrMagnitude > radius * radius) return;
            SeaChief.Step = 2;
            Sfx.Play(Sound.Fanfare, 0.6f, 0f);
            GameUI.Instance.Banner("깊은 구멍 바닥", "조개 도시 촌장에게 알려 주세요");
        }
    }
}
