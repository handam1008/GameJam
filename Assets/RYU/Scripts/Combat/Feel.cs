using System.Collections;
using Unity.Cinemachine;
using UnityEngine;

namespace TinyWorld
{
    public class Feel : MonoBehaviour
    {
        const int Channel = 1;
        const float FarAway = 28f;

        static Feel instance;

        public float maxShakeAngle = 2f;
        public float maxShakeOffset = 0.2f;
        [Tooltip("폭발처럼 사방으로 떨리는 흔들림")] public CinemachineImpulseDefinition rumble = Shape(CinemachineImpulseDefinition.ImpulseShapes.Explosion, 0.5f);
        [Tooltip("맞은 쪽으로 한 번 밀렸다 돌아오는 흔들림")] public CinemachineImpulseDefinition knock = Shape(CinemachineImpulseDefinition.ImpulseShapes.Recoil, 0.26f);

        float fovKick, stopUntil;
        bool stopped, paused;

        static CinemachineImpulseDefinition Shape(CinemachineImpulseDefinition.ImpulseShapes shape, float seconds) => new CinemachineImpulseDefinition
        {
            ImpulseChannel = Channel,
            ImpulseShape = shape,
            ImpulseDuration = seconds,
            ImpulseType = CinemachineImpulseDefinition.ImpulseTypes.Uniform
        };

        void Awake()
        {
            instance = this;
            CinemachineImpulseManager.Instance.Clear();
            CinemachineImpulseManager.Instance.IgnoreTimeScale = true;
            ApplyTime();
        }

        public static void Shake(float amount)
        {
            float angle = Random.value * Mathf.PI * 2f;
            instance.rumble.CreateEvent(Vector3.zero, new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), Random.Range(-0.5f, 0.5f)) * amount);
        }

        public static void Shake(float amount, Vector3 at) =>
            Shake(amount * Mathf.Clamp01(1f - Vector3.Distance(at, GameManager.Instance.player.transform.position) / FarAway));

        public static void Knock(Vector3 direction, float amount, float stop)
        {
            var side = Quaternion.Inverse(Camera.main.transform.rotation) * direction.normalized;
            instance.knock.CreateEvent(Vector3.zero, new Vector3(side.x, side.y - 0.35f, side.z) * amount);
            Shake(amount * 0.35f);
            HitStop(stop);
        }

        public static void Kick(float degrees) => instance.fovKick = degrees;

        public static void Pause(bool value)
        {
            instance.paused = value;
            instance.ApplyTime();
        }

        void ApplyTime() => Time.timeScale = paused ? 0f : stopped ? 0.05f : 1f;

        public static void HitStop(float seconds)
        {
            instance.stopUntil = Mathf.Max(instance.stopUntil, Time.unscaledTime + seconds);
            if (!instance.stopped) instance.StartCoroutine(instance.Stop());
        }

        IEnumerator Stop()
        {
            stopped = true;
            ApplyTime();
            while (Time.unscaledTime < stopUntil) yield return null;
            stopped = false;
            ApplyTime();
        }

        public static void Apply(Camera camera, float baseFov)
        {
            var f = instance;
            f.fovKick = Mathf.Lerp(f.fovKick, 0f, 7f * Time.unscaledDeltaTime);
            camera.fieldOfView = baseFov + f.fovKick;
            var view = camera.transform;
            if (!CinemachineImpulseManager.Instance.GetImpulseAt(view.position, false, Channel, out var move, out _)) return;
            move = Vector3.ClampMagnitude(move, 1f);
            view.position += view.rotation * move * f.maxShakeOffset;
            view.rotation *= Quaternion.Euler(new Vector3(-move.y, move.x, -move.x * 0.7f) * f.maxShakeAngle);
        }
    }
}
