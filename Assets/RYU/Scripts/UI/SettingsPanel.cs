using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace TinyWorld
{
    public class SettingsPanel : MonoBehaviour
    {
        public Slider music;
        public Slider effects;
        [Tooltip("마우스 감도")] public Slider look;
        public Button backButton;

        void Awake()
        {
            foreach (var slider in new[] { music, effects, look }) ((RectTransform)slider.transform.parent).anchoredPosition += Vector2.up * 60f;
            var heading = transform.Find("Heading") as RectTransform;
            if (heading != null) heading.anchoredPosition += Vector2.up * 60f;
            music.value = Settings.Music;
            effects.value = Settings.Effects;
            look.value = Settings.Look;
            music.onValueChanged.AddListener(v => Settings.Music = v);
            effects.onValueChanged.AddListener(v => Settings.Effects = v);
            look.onValueChanged.AddListener(v => Settings.Look = v);
            ScreenRows.Add(look, backButton);
            ((RectTransform)backButton.transform).anchoredPosition += Vector2.down * 80f;
            backButton.onClick.AddListener(Close);
        }

        void Update()
        {
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) Close();
        }

        static void Close() => GameUI.Instance.ShowSettings(false);
    }
}
