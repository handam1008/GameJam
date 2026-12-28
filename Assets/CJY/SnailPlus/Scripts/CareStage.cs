using TinyWorld;
using UnityEngine;
using UnityEngine.Rendering;

namespace SnailPlus
{
    /// 돌보기 무대: 비바리움과 같은 모양의 작은 빈 유리 상자. 세계와 겹치지 않게 비바리움 한참 위에 둔다.
    public class CareStage
    {
        const float Width = 3.2f, Wall = 2f;
        const float BackdropSize = 60f;

        public static readonly Vector3 Spot = Vector3.up * 300f;

        readonly VivariumTank tank;
        readonly Transform root, box;

        public CareStage(VivariumTank tank)
        {
            this.tank = tank;
            root = new GameObject("CareStage").transform;
            root.SetParent(tank.transform, false);
            root.localPosition = Spot;
            box = new GameObject("Glass").transform;
            box.SetParent(root, false);
            Copy(tank.floor);
            foreach (var side in tank.sides) Glaze(Copy(side));

            var backdrop = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            backdrop.name = "Backdrop";
            Object.Destroy(backdrop.GetComponent<Collider>());
            backdrop.transform.SetParent(root, false);
            backdrop.transform.localScale = Vector3.one * BackdropSize;
            var paint = backdrop.GetComponent<Renderer>();
            paint.sharedMaterial = Plus.Config.careBackdrop;
            paint.shadowCastingMode = ShadowCastingMode.Off;
            Hide();
        }

        Transform Copy(Transform source)
        {
            var copy = Object.Instantiate(source, box);
            copy.localPosition = tank.transform.InverseTransformPoint(source.position);
            copy.localRotation = Quaternion.Inverse(tank.transform.rotation) * source.rotation;
            foreach (var collider in copy.GetComponentsInChildren<Collider>()) collider.enabled = false;
            return copy;
        }

        /// 유리, 테두리, 기둥만 남기고 뒤에 세운 풍경 그림은 뺀다. 카메라 쪽 유리는 비워 둔다.
        static void Glaze(Transform side)
        {
            for (int i = 3; i < side.childCount; i++) side.GetChild(i).gameObject.SetActive(false);
            side.GetChild(0).GetComponent<Renderer>().enabled = Vector3.Dot(side.localRotation * Vector3.forward, Vector3.back) < 0.5f;
        }

        public void Show(float snailHeight, float yaw)
        {
            float size = tank.Sim.size;
            root.localRotation = Quaternion.Euler(0f, yaw, 0f);
            box.localScale = new Vector3(Width / size, Wall / tank.Sim.wall, Width / size) * snailHeight;
            root.gameObject.SetActive(true);
        }

        public void Hide() => root.gameObject.SetActive(false);
    }
}
