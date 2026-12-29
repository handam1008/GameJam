using System;
using UnityEngine;

namespace TinyWorld
{
    [Serializable]
    public struct Solid
    {
        public Vector3 center;
        public Vector3 radius;
    }

    [CreateAssetMenu(menuName = "TinyWorld/환경물")]
    public class PropData : ScriptableObject
    {
        public string displayName;
        [Tooltip("자라는 지역이자, 보너스를 받는 달팽이의 속성")] public Element element;
        [Tooltip("발밑이 원점인 모델 프리팹")] public GameObject model;
        [Tooltip("같은 속성 달팽이의 체력·공격 증가 비율")] public float bonus;
        [Tooltip("지역에 한꺼번에 자라는 수")] public int population;
        [Tooltip("필드에 놓일 때의 크기")] public float fieldScale = 1.6f;
        [Tooltip("비바리움에 놓일 때의 크기")] public float tankScale = 1f;

        [Header("담을 때 함께 얻는 재료")]
        public Mat gift;
        public int giftCount;

        [Header("재료 1개를 그대로 놓는 물체")]
        public bool fromMaterial;
        public Mat material;

        [Header("성질")]
        public bool tree;
        public bool flower;
        public bool rock;
        [Tooltip("젖은 땅에서 자란다")] public bool grows;
        [Tooltip("마른 땅에서도 자란다")] public bool growsDry;
        [Tooltip("고인 물을 끌어올려 계속 흐르게 한다")] public bool pumps;
        [Tooltip("물에 뜬다")] public bool floats;
        [Tooltip("물에 잠기는 깊이")] public float draft;
        [Tooltip("물길을 막는 타원체들")] public Solid[] solids = new Solid[0];
        [Tooltip("마을 가게에서만 파는 장식")] public bool sold;
    }
}
