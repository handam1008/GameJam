using UnityEngine;

namespace TinyWorld
{
    /// 모델 부품을 사인파로 흔든다. 숨쉬기, 날갯짓, 꼬리 흔들기, 떠다니기에 쓴다.
    public class Wobble : MonoBehaviour
    {
        public Vector3 rotate;
        public Vector3 move;
        public Vector3 scale;
        [Tooltip("초당 회전 각도 (계속 돈다)")] public Vector3 spin;
        public float speed = 2f;
        public float phase;

        Vector3 basePosition, baseScale;
        Quaternion baseRotation;
        float offset;

        void Awake()
        {
            basePosition = transform.localPosition;
            baseScale = transform.localScale;
            baseRotation = transform.localRotation;
            offset = Random.value * 0.6f;
        }

        void Update()
        {
            float wave = Mathf.Sin(Time.time * speed + phase + offset);
            transform.localPosition = basePosition + move * wave;
            transform.localScale = baseScale + Vector3.Scale(baseScale, scale * wave);
            transform.localRotation = baseRotation * Quaternion.Euler(rotate * wave + spin * Time.time);
        }
    }
}
