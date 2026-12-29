using UnityEngine;

namespace TinyWorld
{
    public class Passage : Interactable
    {
        [Tooltip("E 뒤에 뜨는 글")] public string label;
        [Tooltip("도착해서 서는 자리와 바라보는 방향")] public Transform arrive;

        public override string Prompt => $"E {label}";

        public override void Use()
        {
            var game = GameManager.Instance;
            game.StartCoroutine(game.TravelTo(arrive.position, arrive.eulerAngles.y));
        }
    }
}
