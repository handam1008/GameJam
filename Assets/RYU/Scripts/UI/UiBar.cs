using UnityEngine;
using UnityEngine.UI;

namespace TinyWorld
{
    public class UiBar : MonoBehaviour
    {
        public Image fill;
        public Image lag;
        public Text label;
        float width, shown = 1f, trailing = 1f;

        void Awake() => width = fill.rectTransform.sizeDelta.x;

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
