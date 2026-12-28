using UnityEngine;

namespace TinyWorld
{
    public static class CatchOdds
    {
        public const int Shakes = 3;

        public static float Chance(float hpRatio, bool guardian) => Mathf.Lerp(0.9f, 0.1f, hpRatio) * (guardian ? 0.5f : 1f);

        public static int ShakesHeld(float chance, float roll)
        {
            if (roll < chance) return Shakes;
            float miss = Mathf.InverseLerp(chance, 1f, roll);
            return Mathf.Clamp(Shakes - 1 - (int)(miss * Shakes), 0, Shakes - 1);
        }
    }
}
