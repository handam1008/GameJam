using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace TinyWorld
{
    /// <summary>설정과 멈춤 화면의 해상도, 화면 모드 줄. 마우스 감도 줄을 본떠 바로 아래에 만든다.</summary>
    public class ScreenRows : MonoBehaviour
    {
        const float Step = 70f, ArrowWidth = 56f;
        const int LeastWidth = 1280, LeastHeight = 720;

        readonly List<Vector2Int> sizes = new List<Vector2Int>();
        Text size, mode;
        int picked;
        bool full;

        public static void Add(Slider look, Button button)
        {
            var above = (RectTransform)look.transform.parent;
            var rows = above.parent.gameObject.AddComponent<ScreenRows>();
            rows.size = Row(above, button, "Resolution", "해상도", 1, rows.Resize);
            rows.mode = Row(above, button, "ScreenMode", "화면 모드", 2, _ => rows.Switch());
            rows.Read();
        }

        static Text Row(RectTransform above, Button button, string name, string title, int order, System.Action<int> turn)
        {
            var row = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            row.SetParent(above.parent, false);
            row.sizeDelta = above.sizeDelta;
            row.anchoredPosition = above.anchoredPosition + Vector2.down * (Step * order);

            var model = above.Find("Label").GetComponent<Text>();
            Instantiate(model, row).text = title;

            float width = ((RectTransform)above.Find("Slider")).sizeDelta.x;
            var value = Instantiate(model, row);
            value.name = "Value";
            value.alignment = TextAnchor.MiddleCenter;
            Place(value.rectTransform, -ArrowWidth, new Vector2(width - ArrowWidth * 2f, model.rectTransform.sizeDelta.y));

            Arrow(button, row, "<", ArrowWidth - width, () => turn(-1));
            Arrow(button, row, ">", 0f, () => turn(1));
            return value;
        }

        static void Arrow(Button model, Transform row, string sign, float x, UnityEngine.Events.UnityAction press)
        {
            var arrow = Instantiate(model, row);
            arrow.name = sign;
            arrow.GetComponentInChildren<Text>().text = sign;
            var line = arrow.transform.Find("Line");
            if (line != null) line.gameObject.SetActive(false);
            Place((RectTransform)arrow.transform, x, new Vector2(ArrowWidth, 50f));
            arrow.onClick.AddListener(press);
        }

        // 줄의 오른쪽 끝에서 잰다
        static void Place(RectTransform t, float x, Vector2 size)
        {
            t.anchorMin = t.anchorMax = t.pivot = new Vector2(1f, 0.5f);
            t.sizeDelta = size;
            t.anchoredPosition = new Vector2(x, 0f);
        }

        void OnEnable()
        {
            if (size != null) Read();
        }

        void Read()
        {
            full = Screen.fullScreenMode != FullScreenMode.Windowed;
            sizes.Clear();
            var now = new Vector2Int(Screen.width, Screen.height);
            foreach (var one in Screen.resolutions)
            {
                var found = new Vector2Int(one.width, one.height);
                if (found.x >= LeastWidth && found.y >= LeastHeight && !sizes.Contains(found)) sizes.Add(found);
            }
            if (!sizes.Contains(now)) sizes.Add(now);
            sizes.Sort((a, b) => a.x != b.x ? a.x.CompareTo(b.x) : a.y.CompareTo(b.y));
            picked = sizes.IndexOf(now);
            Show();
        }

        void Resize(int step)
        {
            picked = (picked + step + sizes.Count) % sizes.Count;
            Apply();
        }

        void Switch()
        {
            // Alt+Enter로 이미 바뀌어 있을 수 있다
            full = Screen.fullScreenMode == FullScreenMode.Windowed;
            Apply();
        }

        // 고른 값은 유니티가 저장해 다음에 켤 때도 그대로다
        void Apply()
        {
            Screen.SetResolution(sizes[picked].x, sizes[picked].y, full ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed);
            Show();
        }

        void Show()
        {
            size.text = $"{sizes[picked].x} x {sizes[picked].y}";
            mode.text = full ? "전체 화면" : "창 모드";
        }
    }
}
