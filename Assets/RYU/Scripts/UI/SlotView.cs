using UnityEngine;
using UnityEngine.UI;

namespace TinyWorld
{
    public class SlotView : MonoBehaviour
    {
        public RawImage portrait;
        public Image hpBack;
        public Image hp;
        public Text key;
        public Text skill;
        public Text level;
        GameObject shown;
        float pop, hpWidth;

        void Awake() => hpWidth = hpBack.rectTransform.sizeDelta.x;

        public void Show(CreatureInstance creature, Creature ally)
        {
            bool isOut = ally != null && ally.Instance == creature;
            GameObject model = creature != null ? creature.species.model : null;
            if (shown != model)
            {
                shown = model;
                pop = model != null ? 1f : 0f;
                if (model != null) portrait.texture = Portraits.Of(model);
            }
            pop = Mathf.MoveTowards(pop, 0f, 3f * Time.unscaledDeltaTime);
            transform.localScale = Vector3.one * (1f + Mathf.Sin(pop * Mathf.PI) * 0.22f + (isOut ? 0.25f : 0f));

            portrait.enabled = creature != null;
            hpBack.enabled = hp.enabled = creature != null && (isOut || creature.HpRatio < 1f);
            key.color = Palette.Cream.Alpha(creature == null ? 0.35f : 1f);
            skill.enabled = isOut;
            level.text = creature != null ? $"Lv.{creature.Level}" : "";
            if (creature == null) return;
            portrait.color = creature.Fainted ? Palette.StoneDark : creature.tint;
            hp.rectTransform.sizeDelta = new Vector2(hpWidth * creature.HpRatio, hp.rectTransform.sizeDelta.y);
            hp.color = Palette.Health(creature.HpRatio);
            if (!isOut) return;
            skill.text = ally.SkillLeft > 0f ? Mathf.CeilToInt(ally.SkillLeft).ToString() : "R";
            skill.color = ally.SkillLeft > 0f ? Palette.Cream.Alpha(0.6f) : Palette.Gold;
        }
    }
}
