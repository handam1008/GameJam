using TinyWorld;
using UnityEngine;
using UnityEngine.UI;

namespace SnailPlus
{
    /// 기존 화면의 글자와 버튼을 본떠 같은 모양으로 만든다.
    public static class PlusUi
    {
        static VivariumPanel Panel => GameUI.Instance.vivarium;

        public static RectTransform Rect(string name, Transform parent, Vector2 anchor, Vector2 pivot, Vector2 at, Vector2 size)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            Place(rect, anchor, pivot, at, size);
            return rect;
        }

        public static void Place(RectTransform rect, Vector2 anchor, Vector2 pivot, Vector2 at, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = anchor;
            rect.pivot = pivot;
            rect.anchoredPosition = at;
            rect.sizeDelta = size;
        }

        public static RectTransform Screen(string name, Transform parent)
        {
            var rect = Rect(name, parent, Vector2.zero, Vector2.one * 0.5f, Vector2.zero, Vector2.zero);
            rect.anchorMax = Vector2.one;
            return rect;
        }

        public static Text Label(string name, Transform parent, Vector2 anchor, Vector2 at, Vector2 size, int fontSize, TextAnchor alignment)
        {
            var text = Object.Instantiate(Panel.detailName, parent);
            text.name = name;
            text.text = "";
            text.fontSize = fontSize;
            text.alignment = alignment;
            text.color = Palette.Cream;
            text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            Place(text.rectTransform, anchor, anchor, at, size);
            return text;
        }

        public static Image Picture(string name, Transform parent, Vector2 anchor, Vector2 at, Vector2 size, Sprite sprite, Color color)
        {
            var image = Rect(name, parent, anchor, anchor, at, size).gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        /// 할 일 상자와 같은 나무 판
        public static Image Board(string name, Transform parent, Vector2 anchor, Vector2 at, Vector2 size)
        {
            var look = GameUI.Instance.objective.transform.parent.GetComponent<Image>();
            var board = Picture(name, parent, anchor, at, size, look.sprite, look.color);
            board.type = look.type;
            return board;
        }

        /// 널빤지 버튼. 그 화면에서 가장 중요한 하나만 main으로 눈에 띄게 한다.
        public static Button TextButton(string name, Transform parent, Vector2 anchor, Vector2 at, Vector2 size, string label, int fontSize, System.Action clicked, bool main = false)
        {
            var button = Clone(main ? Panel.callButton : Panel.storeButton, name, parent, clicked);
            Place((RectTransform)button.transform, anchor, anchor, at, size);
            var text = button.GetComponentInChildren<Text>(true);
            text.text = label;
            text.fontSize = fontSize;
            return button;
        }

        /// 그림 버튼. 설명이 뜨는 자리는 도구 줄과 같다.
        public static Button IconButton(string name, Transform parent, Vector2 anchor, Vector2 at, Vector2 size, Sprite sprite, string title, string help, System.Action clicked)
        {
            var button = Clone(Panel.lampButton, name, parent, clicked);
            Place((RectTransform)button.transform, anchor, anchor, at, size);
            var icon = button.transform.Find("Icon").GetComponent<Image>();
            icon.sprite = sprite;
            icon.rectTransform.sizeDelta = Vector2.one * Mathf.Min(52f, size.x * 0.8f);
            var tip = button.GetComponent<HoverTip>();
            if (title == null) { Object.DestroyImmediate(tip); return button; }
            tip.title = title;
            tip.body = help;
            return button;
        }

        static Button Clone(Button source, string name, Transform parent, System.Action clicked)
        {
            var button = Object.Instantiate(source, parent);
            button.name = name;
            button.gameObject.SetActive(true);
            button.interactable = true;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.onClick = new Button.ButtonClickedEvent();
            button.onClick.AddListener(() => clicked());
            return button;
        }

        /// 세계의 한 점이 화면 전체를 덮는 rect에서 어디인지. 카메라 뒤면 false
        public static bool Project(Camera camera, RectTransform screen, Vector3 world, out Vector2 at)
        {
            var view = camera.WorldToViewportPoint(world);
            at = Vector2.Scale(new Vector2(view.x - 0.5f, view.y - 0.5f), screen.rect.size);
            return view.z > camera.nearClipPlane;
        }
    }
}
