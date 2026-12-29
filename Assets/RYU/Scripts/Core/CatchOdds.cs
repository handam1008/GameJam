using UnityEngine;

namespace TinyWorld
{
    public enum Rank { Normal, Alpha, Guardian }

    public static class CatchOdds
    {
        public const int Shakes = 3;
        public const float StrongNet = 1.6f;
        public const int TooStrong = 20;

        public static float Chance(float hpRatio, Rank rank, bool strongNet = false, int levelGap = 0)
        {
            float chance = Mathf.Lerp(0.9f, 0.1f, hpRatio) * (rank == Rank.Guardian ? 0.5f : rank == Rank.Alpha ? 0.7f : 1f);
            return Mathf.Min(0.95f, chance * (strongNet ? StrongNet : 1f)) * Mathf.Clamp01(1f - (float)levelGap / TooStrong);
        }

        public static int ShakesHeld(float chance, float roll)
        {
            if (roll < chance) return Shakes;
            float miss = Mathf.InverseLerp(chance, 1f, roll);
            return Mathf.Clamp(Shakes - 1 - (int)(miss * Shakes), 0, Shakes - 1);
        }
    }
}
