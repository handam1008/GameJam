using TinyWorld;
using UnityEngine;

namespace BasePlus
{
    /// 비바리움을 들여다보는 카메라가 흙이나 물속으로 들어가거나, 언덕 너머에서 흙만 비추지 않게 한다.
    public class TankLens
    {
        const float Clearance = 0.45f, SightClearance = 0.12f, Around = 0.5f, Slope = 2f;
        const float TiltStep = 4f, MaxPitch = 80f, Ease = 9f;

        readonly Host host;
        float tilt;

        VivariumTank Tank => host.Game.tank;

        public TankLens(Host host) => this.host = host;

        public void Late()
        {
            if (!host.Game.VivariumOpen) { tilt = 0f; return; }
            var view = host.Game.view.transform;
            var eye = Tank.transform.InverseTransformPoint(view.position);
            var look = Quaternion.Inverse(Tank.transform.rotation) * view.rotation;

            var watched = Tank.Editor.Focused;
            var snail = watched != null ? Tank.ViewOf(watched) : null;
            if (snail != null)
            {
                var goal = snail.localPosition + Vector3.up * (watched.species.height * 0.5f * snail.localScale.x);
                float reach = Vector3.Dot(goal - eye, look * Vector3.forward);
                var middle = eye + look * Vector3.forward * reach;
                var angles = look.eulerAngles;
                float pitch = Mathf.DeltaAngle(0f, angles.x), wanted = 0f;
                while (pitch + wanted < MaxPitch && !Clear(middle + Turn(pitch + wanted, angles.y) * Vector3.back * reach, middle)) wanted += TiltStep;
                tilt = Mathf.Lerp(tilt, wanted, 1f - Mathf.Exp(-Ease * Time.unscaledDeltaTime));
                look = Turn(pitch + tilt, angles.y);
                eye = middle + look * Vector3.back * reach;
            }
            else tilt = 0f;

            float floor = Floor(eye);
            if (eye.y < floor) eye.y = floor;
            view.SetPositionAndRotation(Tank.transform.TransformPoint(eye), Tank.transform.rotation * look);
        }

        static Quaternion Turn(float pitch, float yaw) => Quaternion.Euler(pitch, yaw, 0f);

        bool Inside(Vector3 p) => Mathf.Abs(p.x) <= Tank.Half && Mathf.Abs(p.z) <= Tank.Half;

        /// 렌즈 둘레까지 살펴 가장 높은 곳에서 조금 띄운 높이. 비바리움을 벗어나면 가파르게 낮아져 경계에서 튀지 않는다.
        public float Floor(Vector3 eye)
        {
            float floor = float.MinValue, half = Tank.Half;
            for (int x = -1; x <= 1; x++)
                for (int z = -1; z <= 1; z++)
                {
                    float px = eye.x + x * Around, pz = eye.z + z * Around;
                    float ix = Mathf.Clamp(px, -half, half), iz = Mathf.Clamp(pz, -half, half);
                    float away = new Vector2(px - ix, pz - iz).magnitude;
                    floor = Mathf.Max(floor, Tank.Sim.Surface(ix, iz) + Clearance - away * Slope);
                }
            return floor;
        }

        bool Clear(Vector3 eye, Vector3 middle)
        {
            if (eye.y < Floor(eye)) return false;
            // 달팽이 바로 앞의 땅은 원래 가까우므로 보지 않는다.
            for (int i = 0; i < 16; i++)
            {
                var p = Vector3.Lerp(eye, middle, i / 20f);
                if (Inside(p) && p.y < Tank.Sim.Surface(p.x, p.z) + SightClearance) return false;
            }
            return true;
        }
    }
}
