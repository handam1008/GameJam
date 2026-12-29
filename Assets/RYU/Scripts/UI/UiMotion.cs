using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;
using Curve = DG.Tweening.Ease;

namespace TinyWorld
{
    public static class UiMotion
    {
        public static void Enter(Transform page)
        {
            int order = 0;
            foreach (Transform part in page)
            {
                if (!part.gameObject.activeSelf) continue;
                if (part.name == "Dim") { Appear(part.GetComponent<Image>(), 0.22f); continue; }
                part.DOKill(true);
                part.DOScale(0.82f, 0.34f).From().SetEase(Curve.OutBack, 1.9f).SetDelay(order++ * 0.035f).SetUpdate(true).SetLink(page.gameObject, LinkBehaviour.CompleteOnDisable);
            }
        }

        public static void Appear(Graphic graphic, float seconds)
        {
            graphic.DOKill(true);
            graphic.DOFade(0f, seconds).From().SetUpdate(true).SetLink(graphic.gameObject, LinkBehaviour.CompleteOnDisable);
        }

        public static void Pop(Transform part, float from = 0.6f, float delay = 0f)
        {
            part.DOKill(true);
            part.DOScale(from, 0.3f).From().SetEase(Curve.OutBack, 2.2f).SetDelay(delay).SetUpdate(true).SetLink(part.gameObject, LinkBehaviour.CompleteOnDisable);
        }

        public static void Punch(Transform part, float amount = 0.2f)
        {
            part.DOKill(true);
            part.DOPunchScale(Vector3.one * amount, 0.32f, 7, 0.6f).SetUpdate(true).SetLink(part.gameObject, LinkBehaviour.CompleteOnDisable);
        }
    }
}
