using UnityEngine;
using UnityEngine.Events;

namespace TinyWorld
{
    /// <summary>고리 길처럼 점수를 따로 재는 놀이를 여는 자리</summary>
    public class PlayHost : TownPlace
    {
        public PlayKeeper keeper;
        public UnityEvent begin = new UnityEvent();

        public override string Prompt => "E 이야기하기";
        public override Transform Shape => keeper.model;

        protected override void Open() => keeper.Invite("", begin.Invoke);
    }
}
