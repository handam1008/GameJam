using System;
using System.Linq;
using TinyWorld;
using UnityEngine;
using UnityEngine.UI;

namespace SnailPlus
{
    /// 들판 화면: 겹쳐 보는 지도, 같은 숫자로 넣기, 등급 색
    public class FieldScreen
    {
        static readonly Vector2 MapSize = new Vector2(1000f, 750f);

        readonly Plus plus;
        readonly GameManager game;
        readonly GameUI ui;
        readonly GameObject realHud, spareHud, minimap;
        readonly Text caption;
        readonly DexPanel dex;
        bool mapOpen;

        public FieldScreen(Plus plus, GameManager game)
        {
            this.plus = plus;
            this.game = game;
            ui = GameUI.Instance;
            realHud = ui.hud;
            spareHud = new GameObject("SpareHud");
            spareHud.transform.SetParent(plus.transform, false);
            minimap = realHud.GetComponentInChildren<MapView>(true).gameObject;
            dex = ui.dexPage.GetComponent<DexPanel>();
            caption = RestyleMap();
            foreach (var text in ui.title.GetComponentsInChildren<Text>(true)) text.text = text.text.Replace("1~6 달팽이 소환", "1~6 달팽이 꺼내기와 넣기");
        }

        Text RestyleMap()
        {
            var view = ui.mapPage.GetComponentInChildren<MapView>(true);
            ui.mapPage.transform.Find("Dim").GetComponent<Image>().color = Palette.Ink.Alpha(0.28f);
            ((RectTransform)view.transform).sizeDelta = view.map.rectTransform.sizeDelta = MapSize;
            ((RectTransform)view.transform).anchoredPosition = new Vector2(0f, 20f);
            view.map.color = view.map.color.Alpha(0.93f);
            view.caption.rectTransform.anchorMin = view.caption.rectTransform.anchorMax = Vector2.one * 0.5f;
            view.caption.rectTransform.anchoredPosition = new Vector2(0f, 20f + MapSize.y * 0.5f + 6f);
            return view.caption;
        }

        public void Tick()
        {
            Recall();
            ShowMap();
            ShowColors();
            if (ui.dexPage.activeSelf) ShowDex();
        }

        void Recall()
        {
            var asked = plus.RecallAsked;
            if (asked == null || game.Vivarium.Out != asked) return;
            game.RecallAlly();
            ui.Toast($"{Korean.Object(Plus.Book.NameOf(asked))} 넣었습니다");
        }

        void ShowMap()
        {
            bool open = game.Page == Page.Map;
            if (open != mapOpen)
            {
                mapOpen = open;
                ui.hud = open ? spareHud : realHud;
                realHud.SetActive(open || game.ShowHud);
                if (open) Feel.Pause(true);
                minimap.SetActive(!open);
                ui.crosshair.enabled = !open;
                ui.prompt.enabled = !open;
                ui.markerText.enabled = !open;
                ui.marker.GetComponentInChildren<Image>(true).enabled = !open;
            }
            if (open && caption.text == "") caption.text = "일시정지   M으로 닫기";
        }

        void ShowColors()
        {
            foreach (var slot in ui.slots) if (slot.portrait.enabled) slot.hpBack.enabled = slot.hp.enabled = true;
            if (ui.captureCard.gameObject.activeSelf)
            {
                var kind = Array.Find(game.database.species, s => ui.captureName.text.StartsWith(s.displayName + " Lv."));
                if (kind != null) ui.captureName.color = Plus.Config.ColorOf(kind);
            }
            ColorTarget(ui.targetBar);
            if (game.boss == null || !game.boss.Engaged) ColorTarget(ui.bossBar); else ui.bossBar.label.color = Palette.Cream;
            foreach (var c in game.Vivarium.Residents)
                if (ui.toast.text.StartsWith(c.Label + " ")) ui.toast.text = Plus.Book.LabelOf(c) + ui.toast.text.Substring(c.Label.Length);
        }

        static void ColorTarget(UiBar bar)
        {
            if (!bar.isActiveAndEnabled || string.IsNullOrEmpty(bar.label.text)) return;
            var shown = Combatant.All.OfType<Creature>().FirstOrDefault(c => bar.label.text.EndsWith(c.Label));
            if (shown != null) bar.label.color = Plus.Config.ColorOf(shown.Species);
        }

        void ShowDex()
        {
            int chosen = Array.FindIndex(dex.marks, m => m.enabled);
            if (chosen < 0) return;
            var species = game.database.species[chosen];
            if (!game.Dex.Seen(species)) return;
            var rule = Plus.Config.RuleOf(species);
            dex.title.color = rule.color;
            string line = $"{rule.name}   야생 레벨 {rule.minLevel}~{rule.maxLevel}";
            if (!dex.home.text.Contains(rule.name)) dex.home.text = $"{line}\n{dex.home.text}";
        }
    }
}
