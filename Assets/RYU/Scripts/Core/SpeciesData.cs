using UnityEngine;

namespace TinyWorld
{
    public enum Skill { LavaPool, Sandstorm, Glare, Heal, Sting, Shell, Gather, Tailwind, Dash, Swing, Taunt, Slime, Snowball, Frost, Iceberg, Root, Spores, Wave, Drain }
    public enum Habitat { Grass, Flowers, WetSoil, Trees, Water, Sand, Rocks }

    [CreateAssetMenu(menuName = "TinyWorld/생물")]
    public class SpeciesData : ScriptableObject
    {
        public string displayName;
        public Element element;
        [Tooltip("발밑이 원점, 앞이 +Z인 모델 프리팹")] public GameObject model;
        public GameObject surfboard;
        public float maxHp = 70f;
        public float attack = 12f;
        public float moveSpeed = 4.5f;
        public float attackRange = 7f;
        public float attackInterval = 1.3f;
        public float radius = 0.6f;
        public float height = 1.4f;
        [Tooltip("안장을 놓는 등 높이 (크기 1일 때)")] public float seat = 1.2f;
        [Tooltip("수호신으로 나올 때 몸집 배율")] public float guardianScale = 2.5f;
        [Tooltip("타고 있으면 용암과 열기를 견딘다")] public bool lavaproof;

        [Header("기술 (R)")]
        public Skill skill;
        public string skillName;
        public string skillText;
        public float skillCooldown = 8f;

        [Header("도감")]
        [TextArea] public string story;
        [Tooltip("사는 곳")] public string home;

        [Header("조합")]
        [Tooltip("이 둘을 번식시키면 태어난다. 비우면 조합이 없다")] public SpeciesData[] parents = new SpeciesData[0];
        [Tooltip("야생과 둥지 알에서는 나오지 않는다")] public bool notWild;
        [Tooltip("야생에는 나오지만 둥지 알에서는 나오지 않는다")] public bool notInNest;

        [Header("비바리움")]
        public Habitat habitat;
        [Tooltip("만족도가 100%가 되는 넓이(0~1) 또는 개수")] public float habitatNeed = 0.25f;
        [Tooltip("모아 오는 재료")] public Mat[] gathers = new Mat[0];
        [Tooltip("물속에서 산다")] public bool swims;
    }
}
