using System.Collections;
using UnityEngine;

namespace TinyWorld
{
    /// <summary>다른 동굴 입구와 이어진 바다 동굴.</summary>
    public class SeaTunnel : Landmark
    {
        public SeaTunnel other;
        [Tooltip("나와서 서는 자리. 앞쪽이 바깥이다")] public Transform arrive;

        public override string Prompt => "E 바다 동굴 지나가기";

        public override bool Use()
        {
            StartCoroutine(Pass());
            return true;
        }

        IEnumerator Pass()
        {
            Sfx.Play(Sound.Water, 0.6f, 0f, 0.6f);
            yield return GameManager.Instance.TravelTo(other.arrive.position, other.arrive.eulerAngles.y);
            GameUI.Instance.Banner(other.title, "");
        }
    }
}
