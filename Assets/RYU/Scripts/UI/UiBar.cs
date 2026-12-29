using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace TinyWorld
{
    public class UiBar : MonoBehaviour
    {
        public Image fill;
        public Image lag;
        public Text label;
        float width, shown = 1f, trailing = 1f, last = 1f;
        RectTransform rect;

        void Awake()
        {
            width = fill.rectTransform.sizeDelta.x;
            rect = (RectTransform)transform;
        }

        public void SetHealth(float ratio, string text = null)
        {
            if (text != null && label.text != text) { shown = trailing = last = ratio; rect.DOKill(true); }
            if (ratio < last - 0.015f)
            {
                rect.DOKill(true);
                rect.DOShakeAnchorPos(0.35f, 11f, 28).SetUpdate(true).SetLink(gameObject, LinkBehaviour.CompleteOnDisable);
                rect.DOPunchScale(new Vector3(0.04f, 0.5f, 0f), 0.3f, 6).SetUpdate(true).SetLink(gameObject, LinkBehaviour.CompleteOnDisable);
            }
            last = ratio;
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
