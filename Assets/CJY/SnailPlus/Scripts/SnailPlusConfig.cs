using System;
using System.Collections.Generic;
using TinyWorld;
using UnityEngine;

namespace SnailPlus
{
    public enum Rarity { Normal, Rare, Epic, Legendary }

    [CreateAssetMenu(menuName = "TinyWorld/달팽이 플러스 설정")]
    public class SnailPlusConfig : ScriptableObject
    {
        [Serializable]
        public class RarityRule
        {
            public string name;
            public Color color = Color.white;
            [Tooltip("구역 레벨 안에서 가장 낮은 자리 (0은 구역 최소, 1은 구역 최대)"), Range(0f, 1f)] public float low;
            [Tooltip("구역 레벨 안에서 가장 높은 자리"), Range(0f, 1f)] public float high = 1f;
            [Tooltip("야생에서 나오는 비중. 그 지역에 있는 등급끼리만 나눈다")] public float weight = 60f;
        }

        [Serializable]
        public class SpeciesRule
        {
            [Tooltip("생물 데이터 파일 이름")] public string species;
            public Rarity rarity;
            [Tooltip("비워 두면 원래 이름")] public string displayName;
            [Tooltip("None이면 원래 속성")] public Element element;
            [Tooltip("안장을 놓는 등 높이. 0이면 원래 높이")] public float seat;
            [Tooltip("비워 두면 원래 설명")] [TextArea] public string story;
        }

        [Header("등급 (노멀, 레어, 에픽, 레전더리 순서)")]
        public RarityRule[] rarities;
        [Tooltip("여기 없는 생물은 노멀")] public SpeciesRule[] species;

        [Header("야생 분포 (배율)")]
        [Tooltip("한 구역의 달팽이가 흩어지는 넓이")] public float wildSpread = 1.4f;
        [Tooltip("한 구역의 달팽이 수")] public float wildCrowd = 1.5f;

        [Header("개체마다 다른 크기 (배율)")]
        public float minSize = 0.8f;
        public float maxSize = 1.25f;

        [Header("아이콘")]
        public Sprite camera;
        public Sprite pencil, heart, hand, leaf, cake, drop, ball, smile, bubble, bubbleTail;

        [Header("놀아 주기 공")]
        public Material ballMaterial;

        [Header("돌보기 배경")]
        public Material careBackdrop;

        [Header("돌보기 대사")]
        public SnailLines lines;

        /// 매 프레임 여러 번 찾으므로 한 번 찾은 것은 적어 둔다.
        [NonSerialized] Dictionary<SpeciesData, SpeciesRule> found;

        public SpeciesRule EntryOf(SpeciesData data)
        {
            found ??= new Dictionary<SpeciesData, SpeciesRule>();
            if (found.TryGetValue(data, out var rule)) return rule;
            string name = data.name;
            return found[data] = Array.Find(species, s => s.species == name);
        }

        public void Forget() => found = null;
        public Rarity RarityOf(SpeciesData data) => EntryOf(data)?.rarity ?? Rarity.Normal;

        public RarityRule RuleOf(SpeciesData data) => rarities[(int)RarityOf(data)];
        public Color ColorOf(SpeciesData data) => RuleOf(data).color;

        public float RollSize(System.Random random) =>
            Mathf.Lerp(minSize, maxSize, (float)(random.NextDouble() + random.NextDouble()) * 0.5f);
    }
}
