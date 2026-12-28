using TinyWorld;
using UnityEngine;

namespace SnailPlus
{
    /// 비바리움 카메라를 빌려 쓰고, 빌릴 때와 돌려줄 때 부드럽게 이어 준다.
    public class TankCamera
    {
        const float BlendSeconds = 0.7f;

        readonly Transform view;
        readonly VivariumTank tank;
        Vector3 fromPosition, lastPosition;
        Quaternion fromRotation, lastRotation;
        float blend = 1f;

        public Camera Camera { get; }
        public bool Settled => blend >= 1f;

        public TankCamera(GameManager game)
        {
            view = game.view.transform;
            tank = game.tank;
            Camera = game.view.GetComponent<Camera>();
        }

        /// 지금 화면에서부터 새 자리로 옮겨 가기 시작한다.
        public void Blend(bool fromLast)
        {
            fromPosition = fromLast ? lastPosition : view.position;
            fromRotation = fromLast ? lastRotation : view.rotation;
            blend = 0f;
        }

        public void Skip() => blend = 1f;

        public void Drive(Vector3 local, Vector3 lookAt)
        {
            float x = Mathf.Clamp(local.x, -tank.Half, tank.Half), z = Mathf.Clamp(local.z, -tank.Half, tank.Half);
            if (x == local.x && z == local.z) local.y = Mathf.Max(local.y, tank.Sim.Surface(x, z) + 0.35f);
            view.SetPositionAndRotation(tank.transform.TransformPoint(local), Quaternion.LookRotation(lookAt - local));
            Settle();
        }

        /// 다른 코드가 정해 둔 카메라 자리를 앞의 화면과 섞는다.
        public void Settle()
        {
            if (blend < 1f)
            {
                blend = Mathf.Min(1f, blend + Time.unscaledDeltaTime / BlendSeconds);
                float k = Mathf.SmoothStep(0f, 1f, blend);
                view.SetPositionAndRotation(Vector3.Lerp(fromPosition, view.position, k), Quaternion.Slerp(fromRotation, view.rotation, k));
            }
            lastPosition = view.position;
            lastRotation = view.rotation;
        }

        public Ray PointerRay(Vector2 pointer)
        {
            var ray = Camera.ScreenPointToRay(pointer);
            return new Ray(tank.transform.InverseTransformPoint(ray.origin), tank.transform.InverseTransformDirection(ray.direction));
        }
    }
}
