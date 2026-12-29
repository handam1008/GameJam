using UnityEngine;
using UnityEngine.Events;

namespace TinyWorld
{
    public class Device : Interactable
    {
        [Tooltip("E 뒤에 뜨는 글")] public string label;
        [Tooltip("켰을 때, 그리고 켜 둔 채로 저장한 게임을 다시 열 때 하는 일")] public UnityEvent turnedOn;

        static Notes Notes => GameManager.Instance.Notes;
        string Key => "on." + Notes.PlaceKey(transform);

        public bool On => Notes.Has(Key);
        public override bool Ready => !On;
        public override string Prompt => $"E {label}";

        void Start()
        {
            if (On) turnedOn.Invoke();
        }

        public override void Use()
        {
            Notes.Write(Key, 1f);
            turnedOn.Invoke();
            Sfx.Play(Sound.Gate, 0.6f);
        }
    }
}
