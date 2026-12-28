using UnityEngine;
using UnityEngine.UI;

namespace TinyWorld
{
    public class ItemCell : MonoBehaviour
    {
        public Button button;
        public Image panel;
        public Image chip;
        public RawImage portrait;
        public Text title;
        public Text count;
        public Text help;

        public void Refresh(int have, bool selected)
        {
            count.text = have.ToString();
            panel.color = Color.Lerp(Palette.Ink, selected ? Palette.Gold : Palette.Magic, selected ? 0.5f : have > 0 ? 0.24f : 0.1f);
            title.color = have > 0 ? Palette.Cream : Palette.Cream.Alpha(0.5f);
            portrait.color = have > 0 ? Color.white : Color.white.Alpha(0.4f);
        }
    }
}
