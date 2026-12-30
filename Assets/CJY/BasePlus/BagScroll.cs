using TinyWorld;
using UnityEngine;
using UnityEngine.UI;

namespace BasePlus
{
    /// 장식 종류가 늘어 화면 아래로 넘치던 비바리움 장식 칸을 씬에 놓인 스크롤 틀(Bag/Props View) 안에 담는다.
    /// 장식 칸은 프리팹에 들어 있어서 씬에서는 부모를 바꿀 수 없다.
    public static class BagScroll
    {
        public static void Set(Host host)
        {
            var bag = host.Ui.vivarium.propCells[0].transform.parent.parent;
            var view = bag.Find("Props View");
            if (view == null) return;
            var props = (RectTransform)bag.Find("Props");
            props.SetParent(view, false);
            props.anchoredPosition = Vector2.zero;
            var scroll = view.GetComponent<ScrollRect>();
            scroll.content = props;
            scroll.verticalNormalizedPosition = 1f;
        }
    }
}
