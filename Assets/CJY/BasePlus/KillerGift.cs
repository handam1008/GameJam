using SnailPlus;
using TinyWorld;
using UnityEngine;
using UnityEngine.UI;

namespace BasePlus
{
    /// 살인달팽이의 친구가 되겠다고 할 때까지는 이름이 ???로 남고, 친구가 되면 가호를 받아 플레이어의 공격력이 크게 오른다.
    public class KillerGift
    {
        const string Accepted = "killer.chase";
        const float Power = 3f;

        readonly Host host;
        readonly KillerSnail killer;
        readonly Dialogue known;
        readonly float swing, perLevel;
        readonly Text sign;
        bool given;

        GameManager Game => host.Game;

        public KillerGift(Host host)
        {
            this.host = host;
            (swing, perLevel) = (Game.player.swingDamage, Game.player.damagePerLevel);
            sign = PlusUi.Label("KillerGift", host.Hud, Vector2.zero, new Vector2(120f, 66f), new Vector2(400f, 30f), 22, TextAnchor.MiddleLeft);
            sign.rectTransform.pivot = Vector2.zero;
            sign.color = Palette.Danger;
            sign.text = "";
            killer = Object.FindAnyObjectByType<KillerSnail>(FindObjectsInactive.Include);
            if (Game.Notes.Has(Accepted)) Give();
            else if (killer != null)
            {
                known = killer.dialogue;
                // 만났다는 기록은 대화 파일의 이름으로 남으므로 이름은 같아야 한다.
                var masked = Object.Instantiate(known);
                masked.name = known.name;
                masked.speaker = known.alias;
                killer.dialogue = masked;
                killer.nameTag.SetText(known.alias);
            }
        }

        void Give()
        {
            given = true;
            Game.player.swingDamage = swing * Power;
            Game.player.damagePerLevel = perLevel * Power;
            sign.text = $"살인달팽이의 가호  공격력 {Power:0.#}배";
        }

        public void Late()
        {
            if (given || !Game.Notes.Has(Accepted)) return;
            Give();
            if (killer != null && known != null)
            {
                killer.dialogue = known;
                killer.nameTag.SetText(known.speaker);
                if (Game.Page == Page.Talk) host.Ui.talk.speaker.text = known.speaker;
            }
            host.Ui.Banner("살인달팽이의 가호", $"공격력이 {Power:0.#}배가 되었습니다");
        }
    }
}
