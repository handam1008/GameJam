using UnityEngine;

namespace TinyWorld
{
    /// <summary>밧줄의 한쪽 끝</summary>
    public class RopeEnd : Interactable
    {
        public ClimbRope rope;
        public bool top;

        public override bool Ready => rope.Free && (top || rope.Down);
        public override string Prompt => !rope.Down ? "E 밧줄 내리기" : top ? "E 밧줄 타고 내려가기" : "E 밧줄 타고 오르기";
        public override void Use() => rope.Use(top);
    }
}
