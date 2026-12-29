using UnityEngine;

namespace TinyWorld
{
    /// <summary>밭에서 뽑은 양배추. 달팽이 먹이로 쓰고, 팔거나 부탁받은 곳에 가져다준다.</summary>
    public static class Cabbages
    {
        const string Key = "양배추";
        public const float Hp = 0.35f;
        public const int Exp = 12;

        static GameManager Game => GameManager.Instance;

        public static int Count { get => Game.Places[Key]; set => Game.Places[Key] = Mathf.Max(0, value); }

        /// <summary>비바리움의 달팽이 하나가 양배추 하나를 먹는다</summary>
        public static bool Feed(CreatureInstance snail)
        {
            if (Count == 0 || snail == null) return false;
            Count--;
            snail.HpRatio += Hp;
            snail.growth.Gain(Exp);
            if (Game.Ally != null && Game.Vivarium.Out == snail) Game.Ally.ReadStats(Game.Vivarium);
            Sfx.Play(Sound.Eat, 0.7f);
            return true;
        }
    }
}
