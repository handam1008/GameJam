using System;
using UnityEngine;

namespace TinyWorld
{
    /// <summary>
    /// 마을에서 나온 물건들: 설계도 무기의 모양, 날아가는 것의 모양, 양배추, 가게마다 파는 장식.
    /// 유니티 메뉴 "TinyWorld/마을 물건 만들기"가 Resources에 만든다. 아직 만들지 않았으면 Now가 비어 있다.
    /// </summary>
    public class VillageGoods : ScriptableObject
    {
        [Serializable]
        public class Shelf
        {
            public string shop;
            public PropData[] props = new PropData[0];
            [Tooltip("장식마다 값(골드)")] public int[] prices = new int[0];
        }

        public const string Path = "Village Goods";

        [Tooltip("반딧불 새총, 용암 이빨 검, 진주 마법봉")] public GameObject[] weapons = new GameObject[0];
        [Tooltip("새총 돌")] public GameObject stone;
        [Tooltip("마법봉 물방울")] public GameObject orb;
        [Tooltip("검의 불길")] public GameObject wave;
        public GameObject cabbage;
        [Tooltip("돌돌 말린 설계도")] public GameObject blueprint;
        public Shelf[] shelves = new Shelf[0];

        static VillageGoods now;

        public static VillageGoods Now => now != null ? now : now = Resources.Load<VillageGoods>(Path);

        /// <summary>설계도 무기의 모양. 없으면 null</summary>
        public static GameObject Weapon(Craft craft)
        {
            int index = Array.IndexOf(Workshop.Drawn, craft);
            return Now != null && index >= 0 && index < Now.weapons.Length ? Now.weapons[index] : null;
        }

        public static Shelf Of(string shop) => Now == null ? null : Array.Find(Now.shelves, s => s.shop == shop);
    }
}
