using UnityEngine;

namespace TinyWorld
{
    /// 축소 마법의 대상
    public interface IShrinkable
    {
        string Label { get; }
        Vector3 Center { get; }
        Transform transform { get; }

        /// 지금 줄일 수 없으면 false와 플레이어에게 보여줄 이유를 준다.
        bool CanShrink(out string reason);
        void Shrink();
    }
}
