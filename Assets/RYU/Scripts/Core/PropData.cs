using UnityEngine;

namespace TinyWorld
{
    [CreateAssetMenu(menuName = "TinyWorld/환경물")]
    public class PropData : ScriptableObject
    {
        public string displayName;
        public Element element;
        [Tooltip("발밑이 원점인 모델 프리팹")] public GameObject model;
        [Tooltip("같은 속성 생물의 체력·공격 증가 비율")] public float bonus = 0.25f;
    }
}
