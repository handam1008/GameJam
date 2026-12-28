using UnityEngine;

namespace TinyWorld
{
    public class Merged : MonoBehaviour
    {
        void Awake() => MeshMerge.Merge(transform);
    }
}
