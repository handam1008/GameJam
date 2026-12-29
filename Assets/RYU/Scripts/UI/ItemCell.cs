using UnityEngine;
using UnityEngine.UI;

namespace TinyWorld
{
    public class ItemCell : MonoBehaviour
    {
        public Button button;
        public Image chip;
        public RawImage portrait;
        public Text count;
        public Text label;
        public Image mark;
        public HoverTip tip;

        public void Refresh(int have, bool selected)
        {
            count.text = have.ToString();
            count.color = Palette.Cream.Alpha(have > 0 ? 1f : 0.4f);
            chip.color = chip.color.Alpha(have > 0 ? 1f : 0.35f);
            mark.enabled = selected;
        }
    }
}
