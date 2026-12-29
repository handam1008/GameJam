using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace TinyWorld
{
    /// <summary>고를 수 있는 줄 하나</summary>
    public class PlaceChoice
    {
        public string name, help = "";
        [Tooltip("오른쪽에 뜨는 글")] public Func<string> side = () => "";
        public Func<bool> can = () => true;
        public Action pick;
        public GameObject model;
    }

    /// <summary>마을 사람의 말, 바꾸기, 이동처럼 글과 줄만으로 된 화면. 만들기 화면의 글자와 줄을 본떠 쓴다.</summary>
    public class PlacePage : MonoBehaviour
    {
        const float Wide = 980f, RowHeight = 104f;

        static PlacePage page;

        Text heading, words;
        RectTransform rows, board;
        readonly List<(Button button, Text side, PlaceChoice choice)> shown = new List<(Button, Text, PlaceChoice)>();
        Func<string> says;

        static GameManager Game => GameManager.Instance;
        static CraftPanel Look => GameUI.Instance.craftPage.GetComponent<CraftPanel>();

        public static bool IsOpen => page != null && page.gameObject.activeSelf;

        public static void Open(string title, Func<string> says, params PlaceChoice[] choices)
        {
            if (Game.Page != Page.Place) Game.TogglePage(Page.Place);
            if (Game.Page != Page.Place) return;
            if (page == null) page = Build();
            page.gameObject.SetActive(true);
            page.Fill(title, says, choices);
        }

        /// <summary>한 마디씩 넘기며 말하고, 마지막 말에서 고를 것을 보여 준다.</summary>
        public static void Talk(string title, string[] lines, params PlaceChoice[] last)
        {
            void Say(int i)
            {
                bool end = i == lines.Length - 1;
                Open(title, () => lines[i], end && last.Length > 0 ? last : new[] { end ? Close("알겠어요") : new PlaceChoice { name = "다음", pick = () => Say(i + 1) } });
            }
            Say(0);
        }

        public static PlaceChoice Close(string name) => new PlaceChoice { name = name, pick = () => Game.ClosePage() };

        static PlacePage Build()
        {
            var ui = GameUI.Instance;
            var root = Box("PlacePage", ui.craftPage.transform.parent, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            root.SetSiblingIndex(ui.pausePage.transform.GetSiblingIndex());
            var dim = root.gameObject.AddComponent<Image>();
            dim.color = Palette.Ink.Alpha(0.45f);
            var made = root.gameObject.AddComponent<PlacePage>();

            var close = Instantiate(ui.closeButtons[0], root);
            close.onClick = new Button.ButtonClickedEvent();
            close.onClick.AddListener(() => Game.ClosePage());

            var middle = new Vector2(0.5f, 0.5f);
            var look = ui.objective.transform.parent.GetComponent<Image>();
            made.board = Box("Board", root, middle, middle, new Vector2(0f, 372f), Vector2.zero);
            made.board.pivot = new Vector2(0.5f, 1f);
            var wood = made.board.gameObject.AddComponent<Image>();
            wood.sprite = look.sprite;
            wood.type = look.type;
            wood.color = look.color;
            made.heading = Write(root, "Heading", new Vector2(0f, 300f), new Vector2(Wide, 64f), 46, TextAnchor.MiddleLeft);
            Line(root, middle, new Vector2(0f, 262f), Wide, 0.7f);
            made.words = Write(root, "Words", new Vector2(0f, 178f), new Vector2(Wide, 140f), 30, TextAnchor.UpperLeft);
            made.words.horizontalOverflow = HorizontalWrapMode.Wrap;
            made.words.lineSpacing = 1.25f;
            made.rows = Box("Rows", root, middle, middle, new Vector2(0f, 84f), new Vector2(Wide, 0f));
            return made;
        }

        void Fill(string title, Func<string> says, PlaceChoice[] choices)
        {
            this.says = says;
            heading.text = title;
            foreach (Transform old in rows) Destroy(old.gameObject);
            shown.Clear();
            board.sizeDelta = new Vector2(Wide + 130f, 325f + choices.Length * RowHeight);
            for (int i = 0; i < choices.Length; i++) AddRow(choices[i], -i * RowHeight);
            Refresh();
        }

        void AddRow(PlaceChoice choice, float y)
        {
            var row = Instantiate(Look.buttons[0], rows);
            row.onClick = new Button.ButtonClickedEvent();
            var rect = (RectTransform)row.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.anchoredPosition = new Vector2(0f, y);
            rect.sizeDelta = new Vector2(Wide, RowHeight - 8f);
            Destroy(row.transform.Find("Count").gameObject);

            var picture = row.transform.Find("Picture").GetComponent<RawImage>();
            picture.gameObject.SetActive(choice.model != null);
            if (choice.model != null)
            {
                picture.texture = Portraits.Of(choice.model);
                picture.color = Color.white;
                picture.rectTransform.sizeDelta = Vector2.one * 92f;
            }
            var name = row.transform.Find("Name").GetComponent<Text>();
            name.text = choice.help == "" ? choice.name : $"{choice.name}\n<size=20>{choice.help}</size>";
            name.rectTransform.anchoredPosition = new Vector2(choice.model != null ? 112f : 0f, 2f);
            name.rectTransform.sizeDelta = new Vector2(640f, 84f);
            var side = row.transform.Find("Cost").GetComponent<Text>();
            side.rectTransform.anchoredPosition = new Vector2(0f, 2f);
            row.onClick.AddListener(() => { choice.pick(); if (IsOpen) Refresh(); });
            shown.Add((row, side, choice));
        }

        void Refresh()
        {
            words.text = says();
            foreach (var (button, side, choice) in shown)
            {
                if (button == null) continue;
                side.text = choice.side();
                button.interactable = choice.can();
            }
        }

        void Update()
        {
            // 닫기 버튼이나 Esc, 다른 화면으로 넘어가는 것은 모두 게임이 정한다
            if (Game.Page != Page.Place) gameObject.SetActive(false);
        }

        static RectTransform Box(string name, Transform parent, Vector2 from, Vector2 to, Vector2 at, Vector2 size)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = from;
            rect.anchorMax = to;
            rect.anchoredPosition = at;
            rect.sizeDelta = size;
            return rect;
        }

        static Text Write(Transform parent, string name, Vector2 at, Vector2 size, int fontSize, TextAnchor side)
        {
            var text = Object.Instantiate(Look.names[0], parent);
            text.name = name;
            text.fontSize = fontSize;
            text.alignment = side;
            var rect = text.rectTransform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = at;
            rect.sizeDelta = size;
            return text;
        }

        static void Line(Transform parent, Vector2 anchor, Vector2 at, float wide, float strength)
        {
            var image = Box("Line", parent, anchor, anchor, at, new Vector2(wide, 2f)).gameObject.AddComponent<Image>();
            image.color = Palette.Cream.Alpha(strength);
            image.raycastTarget = false;
        }
    }
}
