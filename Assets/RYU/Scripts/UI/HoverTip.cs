using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TinyWorld
{
    public class HoverTip : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        public enum Side { Above, Left, Right }

        const float Gap = 12f;
        static readonly string TitleColor = ColorUtility.ToHtmlStringRGB(Palette.Gold);
        static readonly Vector3[] Corners = new Vector3[4];

        [Tooltip("설명이 뜨는 글자")] public Text view;
        [Tooltip("설명이 가리지 않을 영역")] public RectTransform area;
        public Side side;
        public string title;
        public string body;

        bool shown;

        void OnDisable() => Hide();
        public void OnPointerExit(PointerEventData e) => Hide();

        public void OnPointerEnter(PointerEventData e)
        {
            shown = true;
            view.enabled = true;
            view.text = $"<color=#{TitleColor}>{title}</color>\n{body}".TrimEnd();
            var own = (RectTransform)transform;
            var spot = own.TransformPoint(own.rect.center);
            float gap = Gap * view.canvas.scaleFactor;
            area.GetWorldCorners(Corners);
            switch (side)
            {
                case Side.Above:
                    Place(new Vector2(0.5f, 0f), TextAnchor.LowerCenter, new Vector3(spot.x, Corners[1].y + gap));
                    break;
                case Side.Left:
                    Place(new Vector2(1f, 0.5f), TextAnchor.MiddleRight, new Vector3(Corners[0].x - gap, spot.y));
                    break;
                case Side.Right:
                    Place(new Vector2(0f, 0.5f), TextAnchor.MiddleLeft, new Vector3(Corners[2].x + gap, spot.y));
                    break;
            }
        }

        void Place(Vector2 pivot, TextAnchor alignment, Vector3 position)
        {
            view.alignment = alignment;
            view.rectTransform.pivot = pivot;
            view.rectTransform.position = position;
        }

        void Hide()
        {
            if (shown) view.enabled = false;
            shown = false;
        }
    }
}
