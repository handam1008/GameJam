using UnityEngine;

namespace TinyWorld
{
    /// <summary>집 안 방 하나. 문은 +z 쪽에 있다.</summary>
    public class HouseRoom : MonoBehaviour
    {
        [Tooltip("들어와서 서는 자리")] public Transform arrive;
        [Tooltip("나가는 문 앞")] public Transform exit;
        public float cameraDistance = 5f;

        [Header("방 안의 빛")]
        public Color light_ = new Color(1f, 0.86f, 0.66f);
        public float brightness = 0.8f;
        public Color above = new Color(0.36f, 0.31f, 0.3f);
        public Color around = new Color(0.36f, 0.28f, 0.24f);
        public Color below = new Color(0.24f, 0.17f, 0.13f);
    }
}
