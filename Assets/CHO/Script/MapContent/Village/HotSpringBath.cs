using UnityEngine;

namespace TinyWorld
{
    /// <summary>온천: 물가에 있기만 해도 플레이어 체력이 차오르고, E로 몸을 담그면 플레이어와 달팽이가 모두 낫는다.</summary>
    public class HotSpringBath : SnailInn
    {
        const float PerSecond = 0.08f;

        public float warm = 7.5f;

        float steam;

        public override string Prompt => $"E {title}에 몸 담그기";
        protected override string Healed => "온천에 몸을 담가 모두 나았습니다";

        void Update()
        {
            if (!Game.CanControl || Vector3.Distance(Game.player.transform.position, transform.position) > warm || Game.player.HpRatio >= 1f) return;
            Game.player.Heal(PerSecond * Time.deltaTime);
            if ((steam -= Time.deltaTime) > 0f) return;
            steam = 0.6f;
            Fx.Burst(Game.player.Center, Palette.Heal, 3, 1.4f);
        }
    }
}
