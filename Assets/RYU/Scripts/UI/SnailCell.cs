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
        public Text level;
        public System.Action hovered;

        float hpWidth;

        void Awake() => hpWidth = hpBack.rectTransform.sizeDelta.x;

        public void OnPointerEnter(PointerEventData e) => hovered?.Invoke();

        public void Refresh(CreatureInstance creature, bool selected)
        {
            mark.enabled = selected;
            portrait.enabled = creature != null;
            hpBack.enabled = hp.enabled = creature != null && creature.HpRatio < 1f;
            level.text = creature != null ? creature.Level.ToString() : "";
            if (creature == null) return;
            portrait.texture = Portraits.Of(creature.species.model);
            portrait.color = creature.Fainted ? Palette.StoneDark : creature.tint;
            hp.rectTransform.sizeDelta = new Vector2(hpWidth * creature.HpRatio, hp.rectTransform.sizeDelta.y);
            hp.color = Palette.Health(creature.HpRatio);
        }

        public void ShowEgg(Egg egg, Texture picture)
        {
            gameObject.SetActive(egg != null);
            if (egg == null) return;
            mark.enabled = false;
            level.text = "";
            portrait.texture = picture;
            portrait.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(Time.unscaledTime * Mathf.Lerp(3f, 26f, egg.Ripe)) * 9f * egg.Ripe);
            hp.rectTransform.sizeDelta = new Vector2(hpWidth * egg.Ripe, hp.rectTransform.sizeDelta.y);
            hp.color = Palette.Gold;
        }
    }
}
