using SnailPlus;
using TinyWorld;
using UnityEngine;
using UnityEngine.UI;

namespace BasePlus
{
    /// 들판 화면 아래 달팽이 칸마다 그림 왼쪽 아래에 타입 아이콘만 띄운다.
    public class SlotNames
    {
        readonly Host host;
        readonly Image[] icons;

        public SlotNames(Host host)
        {
            this.host = host;
            var slots = host.Ui.slots;
            icons = new Image[slots.Length];
            for (int i = 0; i < slots.Length; i++)
            {
                var icon = icons[i] = PlusUi.Picture("Type", slots[i].transform, new Vector2(0.5f, 0f), new Vector2(-20f, 34f), Vector2.one * 28f, null, Color.white);
                var outline = icon.gameObject.AddComponent<Outline>();
                outline.effectColor = Palette.Ink.Alpha(0.85f);
                outline.effectDistance = new Vector2(1.5f, -1.5f);
            }
        }

        public void Late()
        {
            if (!host.Game.ShowHud) return;
            for (int i = 0; i < icons.Length; i++)
            {
                var snail = host.Game.Vivarium.Slots[i];
                icons[i].enabled = snail != null;
                if (snail == null) continue;
                var type = SnailTypes.Of(snail.species);
                icons[i].sprite = SnailTypes.PictureOf(type);
                icons[i].color = SnailTypes.ColorOf(type);
            }
        }
    }
}
