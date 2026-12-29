using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;
using Curve = DG.Tweening.Ease;

namespace TinyWorld
{
    public class AchievementCard : MonoBehaviour
    {
        const int MostOneByOne = 3;

        public CanvasGroup group;
        public Text title;
        public Text note;
        public RawImage picture;

        readonly Queue<Achievement> waiting = new Queue<Achievement>();
        Vector2 home;
        bool showing;

        void Awake()
        {
            home = ((RectTransform)transform).anchoredPosition;
            group.alpha = 0f;
        }

        public void Add(List<Achievement> fresh)
        {
            foreach (var achievement in fresh) waiting.Enqueue(achievement);
        }

        void Update()
        {
            if (showing || waiting.Count == 0 || GameManager.Instance.Page == Page.Race) return;
            if (waiting.Count > MostOneByOne)
            {
                Play($"업적 {waiting.Count}개 달성", "J를 눌러 확인하세요", waiting.Peek().PictureIn(GameManager.Instance));
                waiting.Clear();
                return;
            }
            var next = waiting.Dequeue();
            Play(next.title, next.help, next.PictureIn(GameManager.Instance));
        }

        void Play(string heading, string text, Texture reward)
        {
            showing = true;
            title.text = heading;
            note.text = text;
            picture.texture = reward;
            picture.color = Color.black;
            Sfx.Play(Sound.LevelUp, 0.7f, 0f, 1.25f);
            var card = (RectTransform)transform;
            var outside = home + Vector2.left * 640f;
            card.anchoredPosition = outside;
            DOTween.Sequence().SetUpdate(true).SetLink(gameObject)
                .Append(group.DOFade(1f, 0.15f))
                .Join(card.DOAnchorPos(home, 0.45f).SetEase(Curve.OutBack, 1.5f))
                .Append(picture.DOColor(Color.white, 0.25f))
                .Join(picture.transform.DOPunchScale(Vector3.one * 0.25f, 0.45f, 6))
                .AppendInterval(2.4f)
                .Append(group.DOFade(0f, 0.25f))
                .Join(card.DOAnchorPos(outside, 0.3f).SetEase(Curve.InBack))
                .OnComplete(() => showing = false);
        }
    }
}
