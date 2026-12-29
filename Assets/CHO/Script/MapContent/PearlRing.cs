using System.Linq;
using UnityEngine;

namespace TinyWorld
{
    /// <summary>진주조개 고리 가운데의 큰 조개. 둘레 조개의 구슬을 모두 꺼내면 한 번 입을 연다.</summary>
    public class PearlRing : MonoBehaviour
    {
        public Transform lid;
        [Tooltip("큰 조개가 품은 선물")] public Treasure gift;
        [Tooltip("이 안에 있는 진주조개가 고리의 조개다")] public float reach = 40f;

        PearlClam[] ring;
        float angle = PearlClam.Shut;
        int taken;
        bool open;

        void Start()
        {
            ring = PearlClam.All.Where(c => Vector3.Distance(c.transform.position, transform.position) < reach).ToArray();
            open = GameManager.Instance.Places[gift.key] > 0;
            gift.gameObject.SetActive(open);
            if (open) angle = PearlClam.Wide;
        }

        void Update()
        {
            float target = open ? PearlClam.Wide : PearlClam.Shut;
            // 구슬을 꺼낼수록 입이 조금씩 벌어진다
            if (!open) target -= taken * 6f;
            angle = Mathf.MoveTowards(angle, target, 40f * Time.deltaTime);
            lid.localRotation = Quaternion.Euler(angle, 0f, 0f);
            if (open) return;
            int now = ring.Count(c => c.Empty);
            if (now > taken && now < ring.Length) GameUI.Instance.Toast($"고리의 조개 구슬 {now}/{ring.Length}. 모두 꺼내면 가운데 큰 조개가 열립니다");
            taken = now;
            if (ring.Length == 0 || taken < ring.Length) return;
            open = true;
            gift.gameObject.SetActive(true);
            GameUI.Instance.Toast("큰 진주조개가 입을 열었습니다");
            Fx.Ring(transform.position + Vector3.up, Palette.Cream, 6f, 1f);
            Sfx.Play(Sound.Gate, 0.8f, 0f, 1.2f);
        }
    }
}
