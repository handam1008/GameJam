using UnityEngine;
using UnityEngine.UI;

namespace TinyWorld
{
    /// 화면 아래 비바리움 한 칸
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

        public void Show(Vivarium jar, int index, CreatureInstance active)
        {
            int propIndex = index - jar.Creatures.Count;
            var creature = index < jar.Creatures.Count ? jar.Creatures[index] : null;
            var prop = creature == null && propIndex < jar.Props.Count ? jar.Props[propIndex] : null;
            bool egg = jar.Breeding != null && index == jar.Used - 1;
            bool isActive = creature != null && creature == active;

            GameObject model = creature != null ? creature.species.model : prop != null ? prop.model : egg ? jar.Breeding.model : null;
            if (shown != model)
            {
                shown = model;
                pop = model != null ? 1f : 0f;
                if (model != null) portrait.texture = Portraits.Of(model);
            }
            pop = Mathf.MoveTowards(pop, 0f, 3f * Time.unscaledDeltaTime);
            transform.localScale = Vector3.one * (1f + Mathf.Sin(pop * Mathf.PI) * 0.22f + (isActive ? 0.07f : 0f));

            portrait.enabled = model != null;
            portrait.color = creature != null && creature.Fainted ? Palette.StoneDark : egg ? Palette.Magic.Alpha(0.45f) : Color.white;
            hpBack.enabled = hp.enabled = creature != null;
            Element element = creature != null ? creature.species.element : prop != null ? prop.element : Element.None;
            panel.color = model == null ? Palette.Ink.Alpha(0.55f) : Color.Lerp(Palette.Ink, ElementChart.Color(element), isActive ? 0.75f : 0.4f);
            title.text = creature != null ? creature.species.displayName : prop != null ? prop.displayName : egg ? "알" : "";
            state.text = creature != null ? (index + 1).ToString() : egg ? Mathf.CeilToInt(jar.BreedLeft) + "초" : "";
            if (creature == null) return;
            hp.rectTransform.sizeDelta = new Vector2(Mathf.Max(6f, hpWidth * creature.hpRatio), hp.rectTransform.sizeDelta.y);
            hp.color = creature.hpRatio < 0.3f ? Palette.Danger : Palette.Heal;
        }
    }
}
