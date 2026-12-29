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
            music.value = Settings.Music;
            effects.value = Settings.Effects;
            look.value = Settings.Look;
            music.onValueChanged.AddListener(v => Settings.Music = v);
            effects.onValueChanged.AddListener(v => Settings.Effects = v);
            look.onValueChanged.AddListener(v => Settings.Look = v);
            backButton.onClick.AddListener(Close);
        }

        void Update()
        {
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) Close();
        }

        static void Close() => GameUI.Instance.ShowSettings(false);
    }
}
