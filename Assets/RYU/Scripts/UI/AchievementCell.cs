using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TinyWorld
{
    public class AchievementCell : MonoBehaviour, IPointerEnterHandler
    {
        public RawImage picture;
        public System.Action hovered;

        public void OnPointerEnter(PointerEventData e) => hovered?.Invoke();

        public void Move(bool chosen)
        {
            float hop = chosen ? Mathf.Abs(Mathf.Sin(Time.unscaledTime * 4f)) : 0f;
            picture.rectTransform.anchoredPosition = Vector2.up * hop * 9f;
            picture.rectTransform.localScale = Vector3.one * (chosen ? 1.15f : 1f);
        }
    }
}
