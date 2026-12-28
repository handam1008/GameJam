using UnityEngine;

namespace TinyWorld
{
    [CreateAssetMenu(menuName = "TinyWorld/생물")]
    public class SpeciesData : ScriptableObject
    {
        public string displayName;
        public Element element;
        [Tooltip("발밑이 원점, 앞이 +Z인 모델 프리팹")] public GameObject model;
        public float maxHp = 70f;
        public float attack = 12f;
        public float moveSpeed = 4.5f;
        public float attackRange = 7f;
        public float attackInterval = 1.3f;
        public float radius = 0.6f;
        public float height = 1.4f;
    }
}
