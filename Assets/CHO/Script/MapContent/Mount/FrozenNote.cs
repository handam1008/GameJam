using UnityEngine;

namespace TinyWorld
{
    /// <summary>얼어붙은 탐험대의 마지막 기록. 몇 번이고 다시 읽을 수 있다.</summary>
    public class FrozenNote : Interactable
    {
        public string title;
        [TextArea] public string[] pages = new string[0];

        public override string Prompt => "E 얼어붙은 기록 읽기";
        public override void Use() => Turn(0);

        void Turn(int i)
        {
            Sfx.Play(Sound.Page, 0.7f);
            var close = PlacePage.Close("덮기");
            if (i + 1 < pages.Length) PlacePage.Open($"{title}  {i + 1}/{pages.Length}", () => pages[i], new PlaceChoice { name = "다음 장", pick = () => Turn(i + 1) }, close);
            else PlacePage.Open($"{title}  {i + 1}/{pages.Length}", () => pages[i], close);
        }
    }
}
