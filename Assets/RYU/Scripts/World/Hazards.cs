using UnityEngine;

namespace TinyWorld
{
    public class Hazards : MonoBehaviour
    {
        public float heatPerSecond = 2f;
        public float poisonPerSecond = 3f;
        public float lavaPerSecond = 22f;
        [Tooltip("열기와 독은 체력을 이 비율 밑으로 떨어뜨리지 않는다")] public float floor = 0.15f;

        public string Status { get; private set; } = "";
        public float SpeedScale { get; private set; } = 1f;

        string warned = "";
        float burnLeft;

        void Update()
        {
            var game = GameManager.Instance;
            var player = game.player;
            Status = "";
            SpeedScale = 1f;
            if (!game.CanControl) return;

            var at = player.transform.position;
            var surface = WorldLayout.SurfaceAt(at.x, at.z);
            bool low = at.y < WorldLayout.Height(at.x, at.z) + 0.6f;
            var ally = game.Ally != null ? game.Ally.Element : Element.None;
            string region = WorldLayout.RegionAt(at.x, at.z).key;

            if (surface == Surface.Lava && low) Burn(player);
            else if (region == "fire" && ally != Element.Water) Hurt("열기", "열기에 체력이 줄어듭니다. 물 달팽이를 꺼내면 괜찮습니다", heatPerSecond);
            else if (region == "swamp" && surface == Surface.Water && low)
            {
                SpeedScale = 0.6f;
                if (ally != Element.Earth) Hurt("독웅덩이", "독웅덩이입니다. 땅 달팽이를 꺼내면 괜찮습니다", poisonPerSecond);
            }
        }

        void Burn(PlayerController player)
        {
            Status = "용암";
            player.Drain(lavaPerSecond * Time.deltaTime, 0f);
            if ((burnLeft -= Time.deltaTime) > 0f) return;
            burnLeft = 0.35f;
            Fx.Burst(player.transform.position + Vector3.up * 0.4f, Palette.Fire, 10, 4f);
            Sfx.Play(Sound.Hurt, 0.6f);
            GameUI.Instance.HurtFlash();
        }

        void Hurt(string status, string warning, float perSecond)
        {
            Status = status;
            GameManager.Instance.player.Drain(perSecond * Time.deltaTime, floor);
            if (warned == status) return;
            warned = status;
            GameUI.Instance.Toast(warning);
        }
    }
}
