using UnityEngine;

namespace TinyWorld
{
    public class PageDoor : Interactable
    {
        [Tooltip("E 뒤에 뜨는 글")] public string label;
        public Page page;

        public override string Prompt => $"E {label}";
        public override void Use() => GameManager.Instance.TogglePage(page);
    }
}
