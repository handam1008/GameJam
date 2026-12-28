using UnityEngine;
using UnityEngine.UI;

namespace TinyWorld
{
    public class SlotView : MonoBehaviour
    {
        public Image panel;
        public RawImage portrait;
        public Image hpBack;
        public Image hp;
        public Text title;
        public Text state;
        GameObject shown;
        float pop, hpWidth;

        void Awake() => hpWidth = hp.rectTransform.sizeDelta.x;

        public void Show(CreatureInstance creature, int index, CreatureInstance active)
        {
            bool isActive = creature != null && creature == active;
            GameObject model = creature != null ? creature.species.model : null;
            if (shown != model)
            {
                shown = model;
                pop = model != null ? 1f : 0f;
                if (model != null) portrait.texture = Portraits.Of(model);
            }
            pop = Mathf.MoveTowards(pop, 0f, 3f * Time.unscaledDeltaTime);
            transform.localScale = Vector3.one * (1f + Mathf.Sin(pop * Mathf.PI) * 0.22f + (isActive ? 0.07f : 0f));

            portrait.enabled = hpBack.enabled = hp.enabled = creature != null;
            state.text = (index + 1).ToString();
            title.text = creature != null ? creature.species.displayName : "";
            panel.color = creature == null ? Palette.Ink.Alpha(0.55f) : Color.Lerp(Palette.Ink, ElementChart.Color(creature.species.element), isActive ? 0.75f : 0.4f);
            if (creature == null) return;
            portrait.color = creature.Fainted ? Palette.StoneDark : Color.white;
            hp.rectTransform.sizeDelta = new Vector2(Mathf.Max(6f, hpWidth * creature.HpRatio), hp.rectTransform.sizeDelta.y);
            hp.color = creature.HpRatio < 0.3f ? Palette.Danger : Palette.Heal;
        }
    }
}
