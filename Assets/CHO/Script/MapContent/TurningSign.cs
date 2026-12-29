using UnityEngine;

namespace TinyWorld
{
    /// <summary>기둥 위에서 돌며 늘 플레이어 쪽을 보는 팻말. 멀어지면 조금 커져서 멀리서도 읽힌다.</summary>
    public class TurningSign : MonoBehaviour
    {
        [Tooltip("이 거리부터 커진다")] public float near = 28f;
        [Tooltip("이 거리에서 가장 크다")] public float far = 120f;
        public float farScale = 2f;

        Vector3 size;
        float phase;

        void Awake()
        {
            size = transform.localScale;
            phase = transform.position.x + transform.position.z;
        }

        void LateUpdate()
        {
            var eye = Camera.main;
            if (eye == null) return;
            Vector3 way = eye.transform.position - transform.position;
            way.y = 0f;
            float distance = way.magnitude;
            if (distance < 0.5f) return;
            float swing = Mathf.Sin(Time.time * 1.1f + phase) * 3f;
            var facing = Quaternion.LookRotation(way) * Quaternion.Euler(0f, swing, 0f);
            transform.rotation = Quaternion.Slerp(transform.rotation, facing, 1f - Mathf.Exp(-5f * Time.deltaTime));
            transform.localScale = size * Mathf.Lerp(1f, farScale, Mathf.InverseLerp(near, far, distance));
        }
    }
}
