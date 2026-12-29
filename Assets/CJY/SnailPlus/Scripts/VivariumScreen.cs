using System;
using System.Collections.Generic;
using System.Linq;
using TinyWorld;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SnailPlus
{
    /// 비바리움 화면: 개체 크기, 등급 색, 이름 고치기, 감상과 돌보기 들어가기
    public class VivariumScreen
    {
        const int NameLength = 8;
        const float CardGap = 14f;

        readonly GameManager game;
        readonly GameUI ui;
        readonly VivariumPanel panel;
        readonly CanvasGroup panelGroup;
        readonly TankCamera camera;
        readonly WatchMode watch;
        readonly CareMode care;
        readonly NameField cardField, detailField;
        readonly Button careButton;
        readonly Text cardLove;
        bool away;

        static TankEditor Editor => GameManager.Instance.tank.Editor;
        bool Editing => cardField.Open || detailField.Open;

        public VivariumScreen(GameManager game)
        {
            this.game = game;
            ui = GameUI.Instance;
            panel = ui.vivarium;
            panelGroup = panel.gameObject.AddComponent<CanvasGroup>();
            camera = new TankCamera(game);
            watch = new WatchMode(game, camera, Leave);
            care = new CareMode(game, camera, Leave);
            cardField = new NameField(panel.cardName, 34f);
            detailField = new NameField(panel.detailName, 26f);
            PlusUi.IconButton("WatchButton", panel.tools.transform, new Vector2(0.5f, 1f), new Vector2(448f, -2f), new Vector2(64f, 48f),
                Plus.Config.camera, "감상하기", "화면을 비우고 작은 세계를 구경합니다", () => Enter(() => watch.Enter()));
            careButton = PlusUi.TextButton("CareButton", panel.card.transform, new Vector2(0f, 1f), Vector2.zero, new Vector2(132f, 48f), "돌보기", 26, StartCare);
            cardLove = PlusUi.Label("Love", panel.card.transform, new Vector2(0f, 1f), Vector2.zero, new Vector2(320f, 48f), 22, TextAnchor.MiddleLeft);
        }

        void StartCare()
        {
            var snail = Editor.Focused;
            if (snail != null) Enter(() => care.Enter(snail));
        }

        void Enter(Action open)
        {
            away = true;
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
            Editor.Cancel();
            Editor.enabled = false;
            panelGroup.alpha = 0f;
            panelGroup.interactable = panelGroup.blocksRaycasts = false;
            camera.Blend(false);
            open();
        }

        void Leave()
        {
            away = false;
            Editor.enabled = true;
            panelGroup.alpha = 1f;
            panelGroup.interactable = panelGroup.blocksRaycasts = true;
            camera.Blend(true);
        }

        public void Tick()
        {
            foreach (var c in game.Vivarium.Residents)
            {
                var root = game.tank.ViewOf(c);
                if (root != null) root.localScale = Vector3.one * (BaseScale(game.tank.Opened) * c.Size * Plus.Book.Of(c).size);
            }
            if (!game.VivariumOpen)
            {
                cardField.Close(false);
                detailField.Close(false);
                if (away) { watch.Exit(); care.Exit(); }
                camera.Skip();
                Plus.Modal = null;
                return;
            }
            watch.Tick();
            care.Tick();
            if (away) { Plus.Modal = watch.Open ? watch.Exit : (Action)care.Exit; return; }

            camera.Settle();
            Editor.enabled = !Editing;
            ShowNames();
            Plus.Modal = Editing ? () => { cardField.Close(false); detailField.Close(false); } : (Action)null;
        }

        /// VivariumTank.ApplyDetail이 쓰는 배율과 같다.
        static float BaseScale(bool opened) => opened ? 0.72f : 1.1f;

        void ShowNames()
        {
            if (panel.card.activeSelf && Editor.Focused != null) ShowCard(Editor.Focused);
            else cardField.Close(false);
            var selected = panel.detail.activeSelf ? Selected() : null;
            if (selected != null)
            {
                panel.detailName.text = Plus.Book.LabelOf(selected);
                panel.detailName.color = Plus.Config.ColorOf(selected.species);
                detailField.Show(selected);
            }
            else detailField.Close(false);

            foreach (var cell in panel.residents) ShowHp(cell);
            if (panel.box.activeSelf) ShowBox();
        }

        CreatureInstance Selected()
        {
            int slot = Array.FindIndex(panel.residents, r => r.mark.enabled);
            return slot < 0 ? null : game.Vivarium.Slots[slot];
        }

        static void ShowHp(SnailCell cell)
        {
            if (cell.portrait.enabled) cell.hpBack.enabled = cell.hp.enabled = true;
        }

        void ShowCard(CreatureInstance c)
        {
            var record = Plus.Book.Of(c);
            var rule = Plus.Config.RuleOf(c.species);
            panel.cardName.text = Plus.Book.LabelOf(c);
            panel.cardName.color = rule.color;
            cardField.Show(c);

            string kind = $"<color=#{ColorUtility.ToHtmlStringRGB(rule.color)}>{rule.name}</color> {c.species.displayName}   크기 {record.size * 100f:0}%   성격 {Plus.Book.NatureOf(c)}\n";
            if (!panel.cardInfo.text.StartsWith(kind)) panel.cardInfo.text = kind + panel.cardInfo.text.Replace("야생에서 옴   ", "").TrimEnd();
            float y = panel.cardInfo.rectTransform.anchoredPosition.y - panel.cardInfo.preferredHeight - CardGap;
            panel.cardStory.rectTransform.anchoredPosition = new Vector2(0f, y);
            if (panel.cardStory.text != "") y -= panel.cardStory.preferredHeight + CardGap;
            ((RectTransform)careButton.transform).anchoredPosition = new Vector2(0f, y);
            cardLove.rectTransform.anchoredPosition = new Vector2(148f, y);
            cardLove.text = Feeling(record);
        }

        public static string Feeling(SnailRecord r) =>
            r.food < 35f ? "배가 고픕니다" : r.clean < 35f ? "씻고 싶어 합니다" : r.mood < 35f ? "심심해합니다" : r.mood > 80f ? "기분이 아주 좋습니다" : "잘 지냅니다";

        void ShowBox()
        {
            foreach (var cell in panel.boxGrid.GetComponentsInChildren<SnailCell>()) ShowHp(cell);
            var pointed = game.Vivarium.Box.Find(c => panel.boxInfo.text.StartsWith(c.Label + "   "));
            panel.boxInfo.color = pointed != null ? Plus.Config.ColorOf(pointed.species) : Palette.Cream;
            if (pointed == null) return;
            var exact = game.Vivarium.Box.Where(c => c.Label == pointed.Label).FirstOrDefault(c => panel.boxInfo.text == $"{c.Label}   {Numbers(c)}");
            if (exact != null) panel.boxInfo.text = $"{Plus.Book.LabelOf(exact)}   {Numbers(exact)}";
        }

        string Numbers(CreatureInstance c) => $"체력 {game.Vivarium.MaxHpOf(c) * c.HpRatio:0}/{game.Vivarium.MaxHpOf(c):0}   공격 {game.Vivarium.AttackOf(c):0}";

        /// 이름 옆 연필을 누르면 그 자리에서 이름을 고친다.
        class NameField
        {
            readonly Text title;
            readonly Button pencil;
            readonly InputField input;
            CreatureInstance snail;

            public bool Open => input.gameObject.activeSelf;

            public NameField(Text title, float buttonSize)
            {
                this.title = title;
                var rect = title.rectTransform;
                pencil = PlusUi.IconButton("Rename", rect.parent, new Vector2(0f, 1f), Vector2.zero, Vector2.one * (buttonSize + 14f), Plus.Config.pencil, null, null, Begin);
                input = MakeInput(title);
                input.onEndEdit.AddListener(_ => Close(!input.wasCanceled));
            }

            static InputField MakeInput(Text title)
            {
                var rect = title.rectTransform;
                var root = PlusUi.Rect("NameInput", rect.parent, new Vector2(0f, 1f), new Vector2(0f, 1f), rect.anchoredPosition, new Vector2(320f, rect.sizeDelta.y));
                root.gameObject.SetActive(false);
                root.gameObject.AddComponent<Image>().color = Palette.Ink.Alpha(0.6f);
                var text = PlusUi.Label("Text", root, new Vector2(0f, 0.5f), new Vector2(10f, 0f), new Vector2(300f, rect.sizeDelta.y), title.fontSize, TextAnchor.MiddleLeft);
                var hint = PlusUi.Label("Hint", root, new Vector2(0f, 0.5f), new Vector2(10f, 0f), new Vector2(300f, rect.sizeDelta.y), title.fontSize, TextAnchor.MiddleLeft);
                hint.color = Palette.Cream.Alpha(0.45f);
                text.supportRichText = false;
                PlusUi.Picture("Line", root, new Vector2(0f, 0f), Vector2.zero, new Vector2(320f, 3f), null, Palette.Gold);
                var input = root.gameObject.AddComponent<InputField>();
                input.textComponent = text;
                input.placeholder = hint;
                input.characterLimit = NameLength;
                input.lineType = InputField.LineType.SingleLine;
                input.customCaretColor = true;
                input.caretColor = Palette.Gold;
                input.caretWidth = 3;
                input.selectionColor = Palette.Gold.Alpha(0.4f);
                input.navigation = new Navigation { mode = Navigation.Mode.None };
                return input;
            }

            public void Show(CreatureInstance shown)
            {
                if (Open && shown != snail) Close(true);
                snail = shown;
                title.enabled = !Open;
                pencil.gameObject.SetActive(!Open);
                float width = title.preferredWidth;
                var at = title.rectTransform.anchoredPosition;
                var own = (RectTransform)pencil.transform;
                own.anchoredPosition = at + new Vector2(width + 6f, -(title.rectTransform.sizeDelta.y - own.sizeDelta.y) * 0.5f);
            }

            void Begin()
            {
                if (snail == null) return;
                input.gameObject.SetActive(true);
                ((Text)input.placeholder).text = snail.species.displayName;
                input.text = Plus.Book.Of(snail).nickname;
                input.Select();
                input.ActivateInputField();
            }

            public void Close(bool save)
            {
                if (!Open) return;
                string typed = input.text;
                input.gameObject.SetActive(false);
                title.enabled = true;
                if (EventSystem.current != null && !EventSystem.current.alreadySelecting) EventSystem.current.SetSelectedGameObject(null);
                if (!save || snail == null) return;
                Plus.Book.Rename(snail, typed);
                Sfx.Play(Sound.Craft, 0.5f);
            }
        }
    }
}
