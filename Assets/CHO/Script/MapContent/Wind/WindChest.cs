using UnityEngine;

namespace TinyWorld
{
    /// <summary>회오리가 감싼 상자. 활공대의 바람 고리를 모두 지나야 열린다.</summary>
    public class WindChest : Treasure
    {
        [Tooltip("상자를 감싼 회오리")] public GameObject swirl;

        static bool Free => GameManager.Instance.Places[GlideRings.Key] > 0;

        public override string Prompt => Free ? base.Prompt : "E 회오리 살펴보기";

        void Update()
        {
            if (swirl.activeSelf == Free) swirl.SetActive(!Free);
        }

        public override bool Use()
        {
            if (Free) return base.Use();
            Sfx.Play(Sound.Deny, 0.6f);
            GameUI.Instance.Toast("바람이 너무 셉니다. 절벽 위 활공대의 바람 달팽이에게 말을 걸고 고리를 모두 지나 보세요");
            return true;
        }
    }
}
