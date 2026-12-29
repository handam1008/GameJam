using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TinyWorld
{
    [RequireComponent(typeof(Button), typeof(CanvasGroup))]
    public class ButtonFeel : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler, IPointerClickHandler
    {
        Button button;
        CanvasGroup group;
        bool over;
        float rest = 1f;

        void Awake()
        {
            button = GetComponent<Button>();
            group = GetComponent<CanvasGroup>();
        }

        void OnDisable()
        {
            over = false;
            rest = 1f;
            transform.DOKill();
            transform.localScale = Vector3.one;
        }

        public void OnPointerEnter(PointerEventData e)
        {
            over = true;
            if (!button.interactable) return;
            Sfx.Play(Sound.Hover, 0.35f);
            Resize(1.07f, 0.24f);
        }

        public void OnPointerExit(PointerEventData e)
        {
            over = false;
            Resize(1f, 0.18f);
        }

        public void OnPointerDown(PointerEventData e)
        {
            if (button.interactable) Resize(0.92f, 0.08f);
        }

        public void OnPointerUp(PointerEventData e) => Resize(over && button.interactable ? 1.07f : 1f, 0.3f);

        public void OnPointerClick(PointerEventData e) { if (button.interactable) Sfx.Play(Sound.Click); }

        void Resize(float size, float seconds)
        {
            rest = size;
            transform.DOKill();
            transform.DOScale(size, seconds).SetEase(DG.Tweening.Ease.OutBack, 2.6f).SetUpdate(true).SetLink(gameObject);
        }

        void Update()
        {
            group.alpha = button.interactable ? 1f : 0.35f;
            if (!DOTween.IsTweening(transform)) transform.localScale = Vector3.one * rest;
        }
    }
}
