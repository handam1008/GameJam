using System;
using UnityEngine;
using UnityEngine.UI;

namespace TinyWorld
{
    /// 비바리움 메뉴의 카드 한 장. 빈칸이면 Empty, 아니면 Filled를 보여준다.
    public class CardView : MonoBehaviour
    {
        public Image panel;
        public Image border;
        public GameObject empty;
        public GameObject filled;
        public Image glow;
        public RawImage portrait;
        public Text title;
        public Text detail;
        public Button release;
        public Button[] moves;

        public void ShowEmpty()
        {
            empty.SetActive(true);
            filled.SetActive(false);
            panel.color = Palette.Ink.Alpha(0.5f);
            border.color = Palette.Magic.Alpha(0.2f);
        }

        /// onRelease가 없으면(알) 버튼을 모두 숨긴다.
        public void Show(GameObject model, Element element, string heading, string body, Vivarium shownJar, Func<Vivarium, bool> onMove, Action onRelease)
        {
            empty.SetActive(false);
            filled.SetActive(true);
            Color color = ElementChart.Color(element);
            panel.color = Color.Lerp(Palette.Ink, color, 0.28f);
            border.color = color.Alpha(0.8f);
            glow.color = color.Alpha(0.35f);
            portrait.enabled = true;
            portrait.texture = Portraits.Of(model);
            title.text = heading;
            detail.text = body;

            release.gameObject.SetActive(onRelease != null);
            release.onClick.RemoveAllListeners();
            if (onRelease != null) release.onClick.AddListener(() => onRelease());

            int used = 0;
            if (onRelease != null)
                foreach (var jar in GameManager.Instance.Jars)
                {
                    if (jar == shownJar || used == moves.Length) continue;
                    var move = moves[used++];
                    move.gameObject.SetActive(true);
                    move.interactable = !jar.IsFull;
                    move.image.color = Color.Lerp(ElementChart.Color(jar.Theme), Palette.Ink, 0.4f);
                    move.GetComponentInChildren<Text>().text = "→" + (jar.Theme == Element.None ? "첫" : ElementChart.Name(jar.Theme));
                    move.onClick.RemoveAllListeners();
                    move.onClick.AddListener(() => onMove(jar));
                }
            for (; used < moves.Length; used++) moves[used].gameObject.SetActive(false);
        }
    }
}
