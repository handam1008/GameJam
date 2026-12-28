using System.Collections;
using UnityEngine;

namespace TinyWorld
{
    public static class Ease
    {
        public static float OutCubic(float t) => 1f - Mathf.Pow(1f - t, 3f);

        public static float OutBack(float t)
        {
            const float c = 1.70158f;
            return 1f + (c + 1f) * Mathf.Pow(t - 1f, 3f) + c * Mathf.Pow(t - 1f, 2f);
        }

        /// 화면 연출용. 시간이 느려지거나 멈춰도 계속 움직인다.
        public static IEnumerator Tween(float duration, System.Action<float> apply)
        {
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / duration)
            {
                apply(t);
                yield return null;
            }
            apply(1f);
        }
    }
}
