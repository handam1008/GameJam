using UnityEngine;

namespace TinyWorld
{
    public class Hazards : MonoBehaviour
    {
        public float heatPerSecond = 2f;
        public float poisonPerSecond = 3f;
        public float stormPerSecond = 2.5f;
        public float lavaPerSecond = 22f;
        [Tooltip("물속에서 버티는 시간")] public float airSeconds = 30f;
        public float airRefillSeconds = 2f;
        public float drownPerSecond = 25f;
        [Tooltip("열기와 독은 체력을 이 비율 밑으로 떨어뜨리지 않는다")] public float floor = 0.15f;

        public string Status { get; private set; } = "";
        public float SpeedScale { get; private set; } = 1f;
        public float Air { get; private set; } = 1f;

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
            bool lavaproof = player.Mount != null && player.Mount.Species.lavaproof;
            string region = WorldLayout.RegionAt(at.x, at.z).key;

            if (player.Submerged && !NearAir(at)) Air = Mathf.Max(0f, Air - Time.deltaTime / (airSeconds + BreathShop.Extra));
            else Air = Mathf.Min(1f, Air + Time.deltaTime / airRefillSeconds);

            if (Air <= 0f) Burn(player, "숨이 막힘", drownPerSecond, Palette.Water);
            else if (surface == Surface.Lava && low && !lavaproof) Burn(player, "용암", lavaPerSecond, Palette.Fire);
            else if (region == "fire" && HouseDoor.Inside == null && ally != Element.Water && !lavaproof && !player.Launched && !GlideDeck.Holds(at)) Hurt("열기", "열기에 체력이 줄어듭니다. 물 달팽이를 꺼내면 괜찮습니다", heatPerSecond);
            else if (SandStorm.Hurts(at))
            {
                SpeedScale = 0.85f;
                Hurt("모래폭풍", "모래폭풍에 체력이 줄어듭니다. 바위 탁상 위나 협곡 그늘은 안전합니다", stormPerSecond);
            }
            else if (region == "mount" && Cold.Numb)
            {
                Status = "추위";
                SpeedScale = Cold.Pace;
            }
            else if (region == "swamp" && surface == Surface.Water && low && !AirDome.Holds(at))
            {
                SpeedScale = 0.6f;
                if (ally != Element.Earth && HerbShop.Guards()) Status = HerbShop.Left;
                else if (ally != Element.Earth) Hurt("독웅덩이", "독웅덩이입니다. 땅 달팽이를 꺼내면 괜찮습니다", poisonPerSecond);
            }
        }

        static bool NearAir(Vector3 at)
        {
            if (AirSpot.Near(at)) return true;
            var here = new Vector2(at.x, at.z);
            foreach (var place in WorldLayout.Places)
                if ((place.position - here).sqrMagnitude < AirReach(place.kind) * AirReach(place.kind)) return true;
            return false;
        }

        static float AirReach(string kind)
        {
            switch (kind)
            {
                case "vent": return 5f;
                case "bigvent": return 14f;
                case "palace": return 21f;
                case "city": return 38f;
                default: return 0f;
            }
        }

        void Burn(PlayerController player, string status, float perSecond, Color color)
        {
            Status = status;
            player.Drain(perSecond * Time.deltaTime, 0f);
            if ((burnLeft -= Time.deltaTime) > 0f) return;
            burnLeft = 0.35f;
            Fx.Burst(player.transform.position + Vector3.up * 0.4f, color, 10, 4f);
            Sfx.Play(Sound.Hurt, 0.6f);
            GameUI.Instance.HurtFlash(0.45f);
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
