using System.Collections.Generic;
using TinyWorld;
using UnityEngine;

namespace BasePlus
{
    /// 달팽이를 겨눌 때 뜨던 포획 확률 대신, 방금 준 데미지를 보여 준다.
    public class HitPrompt
    {
        const float ShowSeconds = 1.4f;

        readonly Host host;
        readonly Dictionary<Combatant, float> health = new Dictionary<Combatant, float>();
        float damage, since = float.MaxValue;

        public HitPrompt(Host host) => this.host = host;

        public void Late()
        {
            since += Time.deltaTime;
            var game = host.Game;
            foreach (var c in Combatant.All)
            {
                if (c.Team != Team.Wild) continue;
                if (health.TryGetValue(c, out float before) && c.Hp < before - 0.01f && (c == game.player.FocusTarget || Near(c)))
                {
                    damage = before - c.Hp;
                    since = 0f;
                }
                health[c] = c.Hp;
            }
            if (health.Count > Combatant.All.Count + 40) health.Clear();
            if (!game.ShowHud) return;

            var prompt = host.Ui.prompt;
            if (game.CatchTarget is Creature && game.Workshop.AnyNet) prompt.text = "";
            if (prompt.text != "" || since > ShowSeconds) return;
            prompt.text = $"데미지 {damage:0}";
            prompt.color = Color.Lerp(Palette.Gold, Palette.Danger, damage / 60f).Alpha(Mathf.Clamp01((ShowSeconds - since) * 3f));
        }

        bool Near(Combatant c) => (c.transform.position - host.Game.player.transform.position).sqrMagnitude < 64f;
    }
}
