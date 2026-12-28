using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TinyWorld
{
    /// 둥근 패널, 글자, 버튼, 막대 등 UI 부품. 색은 Palette만 쓴다.
    public static class UiKit
    {
        public static readonly Color PanelColor = Palette.Ink.Alpha(0.8f);
        public static readonly Color CardColor = Color.Lerp(Palette.Ink, Palette.Magic, 0.16f);

        static Sprite rounded, outline, circle, vignette;
        public static Sprite Rounded => rounded != null ? rounded : rounded = Make(64, 22, (d, r) => 0.5f - d);
        public static Sprite Outline => outline != null ? outline : outline = Make(64, 22, (d, r) => 0.5f - Mathf.Abs(d + 2.2f) + 1.4f);
        public static Sprite Circle => circle != null ? circle : circle = Make(128, 0, (d, r) => (1f - r) * 64f);
        public static Sprite Vignette => vignette != null ? vignette : vignette = Make(128, 0, (d, r) => Mathf.Pow(Mathf.Clamp01((r - 0.62f) / 0.8f), 1.9f));

        /// alpha(모서리까지 거리, 중심에서 0~1 거리)로 스프라이트를 그린다.
        static Sprite Make(int size, int radius, System.Func<float, float, float> alpha)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color32[size * size];
            float half = size * 0.5f;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float px = Mathf.Abs(x + 0.5f - half), py = Mathf.Abs(y + 0.5f - half);
                    float qx = Mathf.Max(0f, px - half + radius), qy = Mathf.Max(0f, py - half + radius);
                    float distance = Mathf.Sqrt(qx * qx + qy * qy) - radius + Mathf.Min(0f, Mathf.Max(px - half + radius, py - half + radius));
                    float a = Mathf.Clamp01(alpha(distance, Mathf.Sqrt(px * px + py * py) / half));
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                }
            texture.SetPixels32(pixels);
            texture.Apply();
            return Sprite.Create(texture, new Rect(0, 0, size, size), Vector2.one * 0.5f, 100f, 0, SpriteMeshType.FullRect, Vector4.one * radius);
        }

        public static RectTransform Rect(Transform parent, string name, Vector2 anchor, Vector2 position, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rect = go.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = anchor;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return rect;
        }

        public static RectTransform Stretch(Transform parent, string name)
        {
            var rect = Rect(parent, name, Vector2.one * 0.5f, Vector2.zero, Vector2.zero);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            return rect;
        }

        public static Image Image(Transform parent, string name, Sprite sprite, Vector2 anchor, Vector2 position, Vector2 size, Color color)
        {
            var image = Rect(parent, name, anchor, position, size).gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.type = sprite != null && sprite.border != Vector4.zero ? UnityEngine.UI.Image.Type.Sliced : UnityEngine.UI.Image.Type.Simple;
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        /// 테두리가 있는 둥근 패널
        public static Image Panel(Transform parent, string name, Vector2 anchor, Vector2 position, Vector2 size, Color color, Color? border = null)
        {
            var panel = Image(parent, name, Rounded, anchor, position, size, color);
            var line = Image(panel.transform, "Border", Outline, Vector2.one * 0.5f, Vector2.zero, Vector2.zero, border ?? Palette.Magic.Alpha(0.45f));
            line.rectTransform.anchorMin = Vector2.zero;
            line.rectTransform.anchorMax = Vector2.one;
            return panel;
        }

        public static Text Label(Transform parent, string text, Vector2 anchor, Vector2 position, Vector2 size, int fontSize, TextAnchor align = TextAnchor.MiddleCenter, bool bold = false, Color? color = null)
        {
            var label = Rect(parent, "Text", anchor, position, size).gameObject.AddComponent<Text>();
            label.font = GameUI.Font;
            label.fontSize = fontSize;
            label.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            label.alignment = align;
            label.color = color ?? Palette.Cream;
            label.text = text;
            label.raycastTarget = false;
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            var shadow = label.gameObject.AddComponent<Shadow>();
            shadow.effectColor = Palette.Ink.Alpha(0.85f);
            shadow.effectDistance = new Vector2(1.5f, -2f);
            return label;
        }

        public static RawImage Portrait(Transform parent, GameObject model, Vector2 anchor, Vector2 position, float size)
        {
            var raw = Rect(parent, "Portrait", anchor, position, Vector2.one * size).gameObject.AddComponent<RawImage>();
            raw.raycastTarget = false;
            if (model != null) raw.texture = Portraits.Of(model);
            return raw;
        }

        public static Button Button(Transform parent, string text, Vector2 anchor, Vector2 position, Vector2 size, Color color, UnityEngine.Events.UnityAction onClick, bool enabled = true, int fontSize = 24)
        {
            var panel = Panel(parent, text, anchor, position, size, enabled ? color : color.Alpha(0.25f), Palette.Cream.Alpha(enabled ? 0.55f : 0.15f));
            panel.raycastTarget = true;
            var button = panel.gameObject.AddComponent<Button>();
            button.interactable = enabled;
            button.transition = Selectable.Transition.None;
            button.onClick.AddListener(() => Sfx.Play(Sound.Click));
            button.onClick.AddListener(onClick);
            Label(panel.transform, text, Vector2.one * 0.5f, Vector2.zero, size, fontSize, TextAnchor.MiddleCenter, true, Palette.Cream.Alpha(enabled ? 1f : 0.35f));
            if (enabled) panel.gameObject.AddComponent<HoverPop>();
            return button;
        }

        public static Bar Bar(Transform parent, string name, Vector2 anchor, Vector2 position, Vector2 size, Color color, int fontSize)
        {
            var bar = new Bar { root = Image(parent, name, Rounded, anchor, position, size, Palette.Ink.Alpha(0.85f)).rectTransform, width = size.x - 8f };
            bar.lag = Image(bar.root, "Lag", Rounded, new Vector2(0f, 0.5f), new Vector2(4f, 0f), size - Vector2.one * 8f, Palette.Cream.Alpha(0.8f));
            bar.fill = Image(bar.root, "Fill", Rounded, new Vector2(0f, 0.5f), new Vector2(4f, 0f), size - Vector2.one * 8f, color);
            foreach (var image in new[] { bar.root.GetComponent<Image>(), bar.lag, bar.fill }) image.pixelsPerUnitMultiplier = Mathf.Max(1f, 44f / size.y);
            bar.label = Label(bar.root, "", Vector2.one * 0.5f, Vector2.zero, size, fontSize, TextAnchor.MiddleCenter, true);
            return bar;
        }
    }

    /// 부드럽게 줄고, 잃은 만큼이 잠시 하얗게 남는 막대
    public class Bar
    {
        public RectTransform root;
        public Image fill, lag;
        public Text label;
        public float width;
        float shown = 1f, trailing = 1f;

        public void Set(float ratio, string text)
        {
            ratio = Mathf.Clamp01(ratio);
            shown = Mathf.Lerp(shown, ratio, 1f - Mathf.Exp(-18f * Time.unscaledDeltaTime));
            trailing = ratio > trailing ? ratio : Mathf.MoveTowards(trailing, ratio, 0.55f * Time.unscaledDeltaTime);
            Resize(fill, shown);
            Resize(lag, trailing);
            label.text = text;
        }

        void Resize(Image image, float ratio)
        {
            image.enabled = ratio > 0.004f;
            image.rectTransform.sizeDelta = new Vector2(Mathf.Max(8f, width * ratio), image.rectTransform.sizeDelta.y);
        }
    }

    /// 마우스를 올리면 살짝 커진다.
    public class HoverPop : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        float target = 1f;
        public void OnPointerEnter(PointerEventData e) => target = 1.06f;
        public void OnPointerExit(PointerEventData e) => target = 1f;
        void Update() => transform.localScale = Vector3.one * Mathf.Lerp(transform.localScale.x, target, 1f - Mathf.Exp(-20f * Time.unscaledDeltaTime));
    }
}
