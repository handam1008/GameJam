using System;
using System.Linq;
using TinyWorld;
using UnityEngine;
using UnityEngine.UI;

namespace SnailPlus
{
    /// 들판 화면: 지도를 보는 동안 멈추기, 등급 색
    public class FieldScreen
    {
        readonly GameManager game;
        readonly GameUI ui;
        readonly DexPanel dex;
        bool mapOpen;

        public FieldScreen(GameManager game)
        {
            this.game = game;
            ui = GameUI.Instance;
            dex = ui.dexPage.GetComponent<DexPanel>();
            foreach (var text in ui.title.GetComponentsInChildren<Text>(true)) text.text = text.text.Replace("1~6 달팽이 소환", "1~6 달팽이 고르기   E 꺼내기와 넣기");
        }

        public void Tick()
        {
            ShowMap();
            ShowColors();
            if (ui.dexPage.activeSelf) ShowDex();
        }

        void ShowMap()
        {
            bool open = game.Page == Page.Map;
            if (open && !mapOpen) Feel.Pause(true);
            mapOpen = open;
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
            string line = rule.name.Paint(rule.color);
            var zones = WildZone.All.Where(z => z.species.Contains(species)).ToList();
            if (zones.Count > 0) line += $"   {"야생 레벨".Paint(Palette.Muted)} {zones.Min(z => z.minLevel)}~{zones.Max(z => z.maxLevel)}";
            if (!dex.home.text.Contains(rule.name)) dex.home.text = $"{line}\n{dex.home.text}";
        }
    }
}
