using UnityEngine;
using UnityEngine.UI;

namespace TinyWorld
{
    /// 비바리움 메뉴 왼쪽의 비바리움 하나
    public class JarTab : MonoBehaviour
    {
        public Button button;
        public Image panel;
        public Image theme;
        public Text title;
        public Text count;

        public void Show(Vivarium jar, bool selected, bool carried)
        {
            Color color = ElementChart.Color(jar.Theme);
            panel.color = Color.Lerp(Palette.Ink, selected ? color : Palette.Magic, selected ? 0.6f : 0.16f);
            theme.color = color;
            title.text = jar.Name;
            count.text = $"{jar.Used}/{Vivarium.Capacity}칸" + (carried ? "   휴대 중" : "");
        }
    }
}
