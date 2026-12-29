using UnityEngine;

namespace TinyWorld
{
    /// <summary>상자를 여는 순간 뚜껑이 뒤쪽 경첩을 축으로 젖혀진다. 끝나면 스스로 꺼진다.</summary>
    public class ChestLid : MonoBehaviour
    {
        [Tooltip("다 열렸을 때 경첩 축으로 돈 각도")] public float open = -112f;

        const float Length = 0.75f;
        float time;

        void OnEnable()
        {
            time = 0f;
            Turn(0f);
        }

        void Update()
        {
            time += Time.deltaTime;
            float t = Mathf.Clamp01(time / Length), back = t - 1f;
            // 끝까지 젖혀졌다가 살짝 되튄다
            Turn(1f + 2.2f * back * back * back + 1.2f * back * back);
            if (t >= 1f) enabled = false;
        }

        void Turn(float share) => transform.localRotation = Quaternion.Euler(open * share, 0f, 0f);
    }
}
