using UnityEngine;

namespace TinyWorld
{
    /// 그물로 잡아 작게 만들 수 있는 대상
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
