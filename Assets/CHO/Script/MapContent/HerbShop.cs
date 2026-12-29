using UnityEngine;

namespace TinyWorld
{
    /// <summary>약초 집: 재료를 받고 독 막는 약을 준다. 약은 독웅덩이에 들어가면 저절로 쓴다.</summary>
    public class HerbShop : TownPlace
    {
        const string Key = "독 막는 약";
        const float Seconds = 90f;

        static readonly Cost[] One = { new Cost { mat = Mat.Fiber, count = 3 }, new Cost { mat = Mat.Honey, count = 1 } };
        static readonly Cost[] Four = { new Cost { mat = Mat.Fiber, count = 10 }, new Cost { mat = Mat.Honey, count = 3 } };

        static float until;

        static int Count { get => Game.Places[Key]; set => Game.Places[Key] = value; }

        public static string Left => $"독 막는 중 {Mathf.CeilToInt(until - Time.time)}초";

        void Awake() => until = 0f;

        /// <summary>약 기운이 남아 있으면 true. 없으면 가진 약을 하나 쓴다.</summary>
        public static bool Guards()
        {
            if (Time.time < until) return true;
            if (Count == 0) return false;
            Count--;
            until = Time.time + Seconds;
            Fx.Burst(Game.player.Center, Palette.Heal, 16, 3f);
            Sfx.Play(Sound.Eat, 0.8f);
            GameUI.Instance.Toast($"독 막는 약을 썼습니다. {Seconds:0}초 동안 괜찮습니다 (남은 약 {Count}개)");
            return true;
        }

        protected override void Open() => PlacePage.Open(title,
            () => $"독웅덩이에 들어가면 저절로 쓰는 약이에요. 하나로 {Seconds:0}초를 버텨요. 땅 달팽이와 함께라면 없어도 돼요.\n<size=24>가진 약 {Count}개\n{Purse}</size>",
            Pack(1, One), Pack(4, Four));

        static PlaceChoice Pack(int count, Cost[] costs) => new PlaceChoice
        {
            name = $"독 막는 약 {count}개",
            side = () => Tag(costs),
            can = () => Affords(costs),
            pick = () => { Buy(costs); Count += count; }
        };
    }
}
