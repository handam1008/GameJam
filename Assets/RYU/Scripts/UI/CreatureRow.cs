using UnityEngine;
using UnityEngine.UI;

namespace TinyWorld
{
    public class CreatureRow : MonoBehaviour
    {
        public Button button;
        public Image panel;
        public RawImage portrait;
        public Text title;
        public Text state;
        public UiBar hp;

        public void Bind(CreatureInstance creature, System.Action onClick)
        {
            portrait.enabled = true;
            portrait.texture = Portraits.Of(creature.species.model);
            button.onClick.AddListener(() => onClick());
        }

        public void Refresh(CreatureInstance creature, int quick, bool selected, bool isOut)
        {
            Color color = ElementChart.Color(creature.species.element);
            panel.color = Color.Lerp(Palette.Ink, color, selected ? 0.6f : 0.25f);
            title.text = creature.Label + (quick >= 0 ? $"  [{quick + 1}]" : "");
            state.text = isOut ? "밖에 나와 있음" : creature.Fainted ? "기절, 회복 중" : creature.HpRatio < 1f ? "회복 중" : "재료 모으는 중";
            hp.fill.color = creature.HpRatio < Vivarium.ReviveRatio ? Palette.Danger : Palette.Heal;
            hp.Set(creature.HpRatio, "");
        }
    }
}
