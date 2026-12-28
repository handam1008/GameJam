using UnityEngine;

namespace TinyWorld
{
    public interface IShrinkable
    {
        string Label { get; }
        Vector3 Center { get; }
        Transform transform { get; }
        float CatchChance { get; }

        bool CanShrink(out string reason);
        void Shrink();
    }
}
