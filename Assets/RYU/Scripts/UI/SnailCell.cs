using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TinyWorld
{
    public class SnailCell : MonoBehaviour, IPointerEnterHandler
    {
        public Button button;
        public RawImage portrait;
        public Image hpBack;
        public Image hp;
        public Image mark;
        public System.Action hovered;

        float hpWidth;

        void Awake() => hpWidth = hpBack.rectTransform.sizeDelta.x;

        public void OnPointerEnter(PointerEventData e) => hovered?.Invoke();

        public void Refresh(CreatureInstance creature, bool selected)
        {
            mark.enabled = selected;
            portrait.enabled = creature != null;
            hpBack.enabled = hp.enabled = creature != null && creature.HpRatio < 1f;
            if (creature == null) return;
            portrait.texture = Portraits.Of(creature.species.model);
            portrait.color = creature.Fainted ? Palette.StoneDark : Color.white;
            hp.rectTransform.sizeDelta = new Vector2(hpWidth * creature.HpRatio, hp.rectTransform.sizeDelta.y);
            hp.color = creature.HpRatio < Vivarium.ReviveRatio ? Palette.Danger : Palette.Heal;
        }
    }
}
