using UnityEngine;

namespace TinyWorld
{
    /// <summary>촌장: 처음에는 마을을 알려 주고, 그다음부터 마을의 부탁을 한다.</summary>
    public class VillageChief : TownPlace
    {
        [Tooltip("Errands에 적힌 마을 이름")] public string village;
        [TextArea] public string[] hello = new string[0];

        string Key => village + " 촌장 인사";

        protected override void Open()
        {
            if (Game.Places[Key] > 0 || hello.Length == 0) { Errands.Open(title, village); return; }
            PlacePage.Talk(title, hello, new PlaceChoice { name = "부탁 듣기", pick = () => { Game.Places[Key] = 1; Errands.Open(title, village); } }, PlacePage.Close("둘러볼게요"));
        }
    }
}
