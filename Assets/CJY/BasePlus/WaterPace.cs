using System.Reflection;
using TinyWorld;
using UnityEngine;

namespace BasePlus
{
    /// 물 속성 달팽이는 물속에서 더 빠르다. 혼자 다닐 때도, 주인을 태웠을 때도 같다.
    public class WaterPace
    {
        const float Boost = 1.3f, Depth = 0.5f;

        readonly PlayerController player;
        readonly PlayerMovement pace;
        readonly float usual;

        public WaterPace(GameManager game)
        {
            player = game.player;
            pace = typeof(PlayerController).GetField("movement", BindingFlags.Instance | BindingFlags.NonPublic)?.GetValue(player) as PlayerMovement;
            if (pace != null) usual = pace.rideSpeed;
        }

        public void Before()
        {
            if (pace == null) return;
            bool swift = player.Mount != null && player.Mount.Element == Element.Water && player.Swimming;
            pace.rideSpeed = swift ? usual * Boost : usual;
        }

        /// 달팽이가 이번 프레임에 움직인 만큼을 조금 더 나아가게 한다.
        public void After()
        {
            foreach (var c in Combatant.All)
            {
                if (!(c is Creature snail) || snail.Ridden || snail.Element != Element.Water || !InWater(snail)) continue;
                var body = snail.GetComponent<CharacterController>();
                var way = body.velocity;
                way.y = 0f;
                if (body.enabled && way.sqrMagnitude > 0.01f) body.Move(way * ((Boost - 1f) * Time.deltaTime));
            }
        }

        /// 깊은 바다에 사는 달팽이는 헤엄치지 않고 바닥을 기어 다닌다.
        static bool InWater(Creature snail)
        {
            var at = snail.transform.position;
            return snail.Swimming || at.y < WorldLayout.WaterLevel - Depth && WorldLayout.Height(at.x, at.z) < WorldLayout.WaterLevel - Depth;
        }

        public void Dispose()
        {
            if (pace != null) pace.rideSpeed = usual;
        }
    }
}
