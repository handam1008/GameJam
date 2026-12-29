using DG.Tweening;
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
        bool raised;
        float hpWidth, size = 1f;

        void Awake() => hpWidth = hpBack.rectTransform.sizeDelta.x;

        public void Show(CreatureInstance creature, Creature ally)
        {
            bool isOut = ally != null && ally.Instance == creature;
            GameObject model = creature != null ? creature.species.model : null;
            if (shown != model)
            {
                shown = model;
                if (model != null)
                {
                    portrait.texture = Portraits.Of(model);
                    UiMotion.Pop(portrait.transform, 0f);
                }
            }
            if (raised != isOut)
            {
                raised = isOut;
                DOTween.Kill(this);
                DOTween.To(() => size, s => size = s, isOut ? 1.25f : 1f, 0.35f).SetEase(DG.Tweening.Ease.OutBack, 3f).SetUpdate(true).SetTarget(this).SetLink(gameObject);
            }
            transform.localScale = Vector3.one * size;

            portrait.enabled = creature != null;
            hpBack.enabled = hp.enabled = creature != null && (isOut || creature.HpRatio < 1f);
            key.color = Palette.Cream.Alpha(creature == null ? 0.8f : 1f);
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
