using UnityEngine;
using UnityEngine.UI;

namespace TinyWorld
{
    public class UiBar : MonoBehaviour
    {
        public Image fill;
        public Image lag;
        public Text label;
        float width, shown = 1f, trailing = 1f, last = 1f, shake;
        RectTransform rect;
        Vector2 home;

        void Awake()
        {
            width = fill.rectTransform.sizeDelta.x;
            rect = (RectTransform)transform;
            home = rect.anchoredPosition;
        }

        public void SetHealth(float ratio, string text = null)
        {
            if (text != null && label.text != text) { shown = trailing = last = ratio; shake = 0f; }
            if (ratio < last - 0.015f) shake = 1f;
            last = ratio;
            shake = Mathf.MoveTowards(shake, 0f, 5f * Time.unscaledDeltaTime);
            rect.anchoredPosition = home + new Vector2(Mathf.Sin(Time.unscaledTime * 70f), Mathf.Cos(Time.unscaledTime * 55f)) * (shake * 5f);
            fill.color = Palette.Health(ratio);
            Set(ratio, text);
        }

        public void Set(float ratio, string text = null)
        {
            ratio = Mathf.Clamp01(ratio);
            shown = Mathf.Lerp(shown, ratio, 1f - Mathf.Exp(-18f * Time.unscaledDeltaTime));
            trailing = ratio > trailing ? ratio : Mathf.MoveTowards(trailing, ratio, 0.55f * Time.unscaledDeltaTime);
            Resize(fill, shown);
            Resize(lag, trailing);
            if (label != null) label.text = text;
        }

        void Resize(Image image, float ratio)
        {
            image.enabled = ratio > 0.004f;
            image.rectTransform.sizeDelta = new Vector2(width * ratio, image.rectTransform.sizeDelta.y);
        }
    }
}
