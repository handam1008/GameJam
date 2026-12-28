using System.Collections;
using UnityEngine;

namespace TinyWorld
{
    public class Feel : MonoBehaviour
    {
        static Feel instance;

        public float maxShakeAngle = 3.2f;
        public float maxShakeOffset = 0.45f;

        float trauma;
        float fovKick;
        bool stopped, paused;

        void Awake()
        {
            instance = this;
            ApplyTime();
        }

        public static void Shake(float amount) => instance.trauma = Mathf.Min(1f, instance.trauma + amount);
        public static void Kick(float degrees) => instance.fovKick = degrees;

        public static void Pause(bool value)
        {
            instance.paused = value;
            instance.ApplyTime();
        }

        void ApplyTime() => Time.timeScale = paused ? 0f : stopped ? 0.05f : 1f;

        public static void HitStop(float seconds)
        {
            if (!instance.stopped) instance.StartCoroutine(instance.Stop(seconds));
        }

        IEnumerator Stop(float seconds)
        {
            stopped = true;
            ApplyTime();
            yield return new WaitForSecondsRealtime(seconds);
            stopped = false;
            ApplyTime();
        }

        public static void Apply(Camera camera, float baseFov)
        {
            var f = instance;
            f.trauma = Mathf.MoveTowards(f.trauma, 0f, 1.7f * Time.unscaledDeltaTime);
            f.fovKick = Mathf.Lerp(f.fovKick, 0f, 7f * Time.unscaledDeltaTime);
            camera.fieldOfView = baseFov + f.fovKick;
            float power = f.trauma * f.trauma;
            if (power <= 0f) return;
            float t = Time.unscaledTime * 24f;
            var n = new Vector3(Mathf.PerlinNoise(t, 0f) - 0.5f, Mathf.PerlinNoise(0f, t) - 0.5f, Mathf.PerlinNoise(t, t) - 0.5f) * 2f;
            camera.transform.position += camera.transform.rotation * new Vector3(n.x, n.y, 0f) * (f.maxShakeOffset * power);
            camera.transform.rotation *= Quaternion.Euler(n * (f.maxShakeAngle * power));
        }
    }
}
