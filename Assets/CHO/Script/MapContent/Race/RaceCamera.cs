using UnityEngine;

namespace TinyWorld
{
    public class RaceCamera : MonoBehaviour
    {
        const float InsideLane = 0.42f, Height = 5f, StarSeconds = 3.5f;
        const float WideFov = 46f, StarFov = 34f;

        public RaceTrack track;

        Racer main, star;
        float starLeft, fov, seen;
        Vector3 focus;

        static ThirdPersonCamera View => GameManager.Instance.view;

        public void Follow(Racer racer)
        {
            main = racer;
            star = null;
            starLeft = 0f;
            fov = WideFov;
            seen = racer.Progress;
            focus = racer.Center;
            View.enabled = false;
            enabled = true;
        }

        public void Release()
        {
            enabled = false;
            View.enabled = true;
        }

        public void Look(Racer racer)
        {
            star = racer;
            starLeft = StarSeconds;
        }

        void LateUpdate()
        {
            starLeft -= Time.deltaTime;
            var subject = starLeft > 0f ? star : main;
            float ease = 1f - Mathf.Exp(-4f * Time.deltaTime);
            seen = Mathf.Lerp(seen, subject.Progress, ease);
            focus = Vector3.Lerp(focus, subject.Center, ease * 1.6f);
            fov = Mathf.Lerp(fov, starLeft > 0f ? StarFov : WideFov, ease);
            var from = track.At(seen + 3f, InsideLane) + Vector3.up * Height;
            View.transform.SetPositionAndRotation(from, Quaternion.LookRotation(focus - from));
            Feel.Apply(Camera.main, fov);
        }
    }
}
