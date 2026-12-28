using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TinyWorld
{
    /// 버튼 공통 반응: 마우스를 올리면 살짝 커지고, 누르면 소리가 나고, 쓸 수 없으면 흐려진다.
    [RequireComponent(typeof(Button), typeof(CanvasGroup))]
    public class ButtonFeel : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
    {
        Button button;
        CanvasGroup group;
        float target = 1f;

        void Awake()
        {
            button = GetComponent<Button>();
            group = GetComponent<CanvasGroup>();
        }

        void OnDisable()
        {
            target = 1f;
            transform.localScale = Vector3.one;
        }

        public void OnPointerEnter(PointerEventData e) => target = 1.06f;
        public void OnPointerExit(PointerEventData e) => target = 1f;
        public void OnPointerClick(PointerEventData e) { if (button.interactable) Sfx.Play(Sound.Click); }

        void Update()
        {
            group.alpha = button.interactable ? 1f : 0.35f;
            float scale = button.interactable ? target : 1f;
            transform.localScale = Vector3.one * Mathf.Lerp(transform.localScale.x, scale, 1f - Mathf.Exp(-20f * Time.unscaledDeltaTime));
        }
    }
}
