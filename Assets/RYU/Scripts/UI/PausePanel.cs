using UnityEngine;
using UnityEngine.UI;

namespace TinyWorld
{
    public class PausePanel : MonoBehaviour
    {
        const string ResetLabel = "처음부터", ConfirmLabel = "정말 지울까요?";

        public Slider music;
        public Slider effects;
        [Tooltip("마우스 감도")] public Slider look;
        public Button achievementsButton;
        public Button titleButton;
        [Tooltip("저장을 지우고 처음부터. 두 번 눌러야 지운다")] public Button resetButton;
        public Text resetLabel;
        public Button quitButton;

        void Awake()
        {
            music.value = Settings.Music;
            effects.value = Settings.Effects;
            look.value = Settings.Look;
            music.onValueChanged.AddListener(v => Settings.Music = v);
            effects.onValueChanged.AddListener(v => Settings.Effects = v);
            look.onValueChanged.AddListener(v => Settings.Look = v);
            foreach (var slider in new[] { music, effects, look }) ((RectTransform)slider.transform.parent).anchoredPosition += Vector2.up * 110f;
            var heading = transform.Find("Heading") as RectTransform;
            if (heading != null) heading.anchoredPosition += Vector2.up * 110f;
            ScreenRows.Add(look, titleButton);
            achievementsButton.onClick.AddListener(() => GameManager.Instance.TogglePage(Page.Achievements));
            titleButton.onClick.AddListener(() => GameManager.Instance.ToTitle());
            resetButton.onClick.AddListener(Reset);
            quitButton.onClick.AddListener(() => GameManager.Instance.Quit());
        }

        void OnEnable() => resetLabel.text = ResetLabel;

        void Reset()
        {
            if (resetLabel.text == ConfirmLabel) GameManager.Instance.Restart();
            else resetLabel.text = ConfirmLabel;
        }
    }
}
