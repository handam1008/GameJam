using UnityEngine;

namespace BasePlus
{
    /// 그물망이 무게 때문에 처지고, 휘두르거나 달리면 뒤로 늦게 끌려온다. 테두리에 묶인 쪽은 움직이지 않는다.
    [DefaultExecutionOrder(210)]
    public class NetBag : MonoBehaviour
    {
        static readonly int LagId = Shader.PropertyToID("_Lag");

        [Tooltip("그물망의 깊이")] public float depth = 0.6f;
        [Tooltip("제 무게로 처지는 정도")] public float droop = 0.35f;

        Renderer view;
        MaterialPropertyBlock block;
        Vector3 lag, speed, last;
        bool started;

        void OnEnable()
        {
            started = false;
            if (view == null) view = GetComponent<Renderer>();
            if (block == null) block = new MaterialPropertyBlock();
        }

        void LateUpdate()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.04f);
            if (dt <= 0f) return;
            var at = transform.position;
            var moved = (at - last) / dt;
            last = at;
            var goal = Vector3.down * (droop * depth);
            if (!started || moved.sqrMagnitude > 1600f) { started = true; moved = speed = Vector3.zero; lag = goal; }
            goal -= Vector3.ClampMagnitude(moved * 0.035f, depth * 1.1f);
            // 두 번 나눠 계산해 느린 화면에서도 튀지 않는다.
            for (int i = 0; i < 2; i++)
            {
                speed += ((goal - lag) * 210f - speed * 17f) * (dt * 0.5f);
                lag += speed * (dt * 0.5f);
            }
            lag = Vector3.ClampMagnitude(lag, depth * 1.3f);
            var local = transform.InverseTransformVector(lag);
            // 망이 테두리 앞으로 뒤집혀 나오지 않게 한다.
            local.z = Mathf.Clamp(local.z, -depth * 0.35f, depth * 0.75f);
            block.SetVector(LagId, local);
            view.SetPropertyBlock(block);
        }
    }
}
