using UnityEngine;
using UnityEngine.UI;

namespace TinyWorld
{
    /// <summary>미니게임을 하는 동안 화면 위쪽에 뜨는 큰 숫자와 남은 시간 줄. 글자와 선만 쓴다.</summary>
    public class PlayBoard : MonoBehaviour
    {
        const float Wide = 420f;

        static PlayBoard board;

        Text big, small;
        RectTransform line;
        float pop;

        public static void Show(string big, string small, float left = -1f)
        {
            if (board == null) board = Build();
            board.gameObject.SetActive(true);
            if (board.big.text != big) board.pop = 1f;
            board.big.text = big;
            board.small.text = small;
            board.line.gameObject.SetActive(left >= 0f);
            board.line.sizeDelta = new Vector2(Wide * Mathf.Clamp01(left), 4f);
        }

        public static void Hide()
        {
            if (board != null) board.gameObject.SetActive(false);
        }

        void Update()
        {
            pop = Mathf.MoveTowards(pop, 0f, 5f * Time.deltaTime);
            big.transform.localScale = Vector3.one * (1f + 0.25f * pop);
        }

        static PlayBoard Build()
        {
            var page = GameUI.Instance.craftPage.transform;
            var root = new GameObject("PlayBoard", typeof(RectTransform)).GetComponent<RectTransform>();
            root.SetParent(page.parent, false);
            root.SetSiblingIndex(page.GetSiblingIndex());
            root.anchorMin = root.anchorMax = new Vector2(0.5f, 1f);
            root.anchoredPosition = Vector2.zero;
            root.sizeDelta = Vector2.zero;
            var made = root.gameObject.AddComponent<PlayBoard>();
            made.big = Write(root, new Vector2(0f, -120f), 84);
            made.small = Write(root, new Vector2(0f, -196f), 30);
            made.line = new GameObject("Line", typeof(RectTransform)).GetComponent<RectTransform>();
            made.line.SetParent(root, false);
            made.line.anchorMin = made.line.anchorMax = new Vector2(0.5f, 1f);
            made.line.anchoredPosition = new Vector2(0f, -226f);
            var image = made.line.gameObject.AddComponent<Image>();
            image.color = Palette.Gold;
            image.raycastTarget = false;
            return made;
        }

        static Text Write(Transform parent, Vector2 at, int size)
        {
            var text = Instantiate(GameUI.Instance.craftPage.GetComponent<CraftPanel>().names[0], parent);
            text.fontSize = size;
            text.alignment = TextAnchor.MiddleCenter;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            var outline = text.gameObject.AddComponent<Outline>();
            outline.effectColor = Palette.Ink.Alpha(0.7f);
            outline.effectDistance = new Vector2(2f, -2f);
            var rect = text.rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 1f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = at;
            rect.sizeDelta = new Vector2(900f, 100f);
            return text;
        }
    }
}
