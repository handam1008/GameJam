using UnityEngine;
using UnityEngine.Events;

namespace TinyWorld
{
    public class PlayHost : TownPlace
    {
        [TextArea] public string rule;
        public UnityEvent begin = new UnityEvent();

        protected override void Open() => PlacePage.Open(title, () => rule,
            new PlaceChoice { name = "시작하기", pick = () => { Game.ClosePage(); begin.Invoke(); } },
            PlacePage.Close("그만두기"));
    }
}
