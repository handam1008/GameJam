using System.Linq;
using SnailPlus;
using TinyWorld;
using UnityEngine;
using UnityEngine.UI;

namespace BasePlus
{
    /// 제작 창도 지도처럼 뒤로 게임 화면이 보이고 시간이 멈춘다. 글이 잘 읽히게 목록 뒤에만 어두운 판을 깐다.
    public class CraftSheet
    {
        const float Dim = 0.28f, Sheet = 0.86f;
        static readonly Vector2 Margin = new Vector2(50f, 28f);

        readonly GameManager game;
        bool open;

        /// 비바리움 줄까지 목록에 들어간 다음에 만들어야 판의 크기가 맞는다.
        public CraftSheet(Host host)
        {
            game = host.Game;
            var page = (RectTransform)host.Ui.craftPage.transform;
            page.Find("Dim").GetComponent<Image>().color = Palette.Ink.Alpha(Dim);
            var list = page.GetComponentInChildren<CraftPanel>(true).buttons[0].transform.parent;
            var rows = list.GetComponentsInChildren<Button>(true).Select(b => (RectTransform)b.transform).ToArray();
            var area = new Bounds(rows[0].localPosition + (Vector3)rows[0].rect.center, Vector3.zero);
            foreach (var row in rows)
            {
                area.Encapsulate(row.localPosition + (Vector3)row.rect.min);
                area.Encapsulate(row.localPosition + (Vector3)row.rect.max);
            }
            // 목록의 자식으로 두면 열릴 때 목록과 함께 커진다.
            var back = PlusUi.Picture("Sheet", list, Vector2.one * 0.5f, Vector2.zero, (Vector2)area.size + Margin * 2f, null, Palette.Ink.Alpha(Sheet));
            back.raycastTarget = false;
            back.rectTransform.pivot = Vector2.one * 0.5f;
            back.rectTransform.localPosition = area.center;
            back.transform.SetAsFirstSibling();
            PlusUi.Label("Paused", page, new Vector2(0f, 1f), new Vector2(32f, -24f), new Vector2(340f, 40f), 24, TextAnchor.MiddleLeft).text = "일시정지   C로 닫기";
        }

        public void Late()
        {
            bool now = game.Page == Page.Craft;
            if (now && !open) Feel.Pause(true);
            open = now;
        }
    }
}
