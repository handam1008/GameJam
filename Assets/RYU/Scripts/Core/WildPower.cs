using UnityEngine;

namespace TinyWorld
{
    /// <summary>야생 달팽이의 세기. 처음 지역은 순하고, 레벨 25까지 점점 거칠어진다.</summary>
    public static class WildPower
    {
        public const float SkillPower = 0.6f;
        const int FullLevel = 25, LateFrom = 30, LateFull = 100;

        static float Growth(int level) => Mathf.Clamp01((level - 1f) / (FullLevel - 1f));

        static float Late(int level) => Mathf.Clamp01((level - LateFrom) / (float)(LateFull - LateFrom));

        public static float Hp(Rank rank, int level) =>
            Mathf.Lerp(1.3f, 2.5f, Growth(level)) * (rank == Rank.Guardian ? Mathf.Lerp(4f, 6f, Late(level)) : rank == Rank.Alpha ? Mathf.Lerp(2.5f, 5.5f, Late(level)) : 1f);

        public static float Attack(Rank rank, int level) =>
            Mathf.Lerp(1.1f, 1.6f, Growth(level)) * (rank == Rank.Guardian ? 1.1f : rank == Rank.Alpha ? 0.9f : 0.7f);

        /// <summary>기술을 다시 쓰기까지. 종마다 정한 시간에 곱한다.</summary>
        public static float SkillWait(Rank rank) => rank == Rank.Guardian ? 1f : rank == Rank.Alpha ? 1.2f : 1.6f;

        /// <summary>채집가보다 훨씬 높은 상대는 깎아 둔 체력을 되찾지 못한다.</summary>
        public static bool KeepsWounds(int level, int playerLevel) => level - playerLevel >= CatchOdds.TooStrong;
    }
}
