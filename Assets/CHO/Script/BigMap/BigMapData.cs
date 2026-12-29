using UnityEngine;

namespace TinyWorld
{
    /// <summary>이 씬이 열려 있는 동안 게임이 읽는 지도를 큰 맵으로 바꾼다. 다른 씬은 원래 지도를 쓴다.</summary>
    [ExecuteAlways, DefaultExecutionOrder(-1000)]
    public class BigMapData : MonoBehaviour
    {
        public TextAsset map;

        static BigMapData current;

        void OnEnable()
        {
            if (map == null) return;
            current = this;
            WorldLayout.Load(map);
        }

        void OnDisable()
        {
            if (current != this) return;
            current = null;
            WorldLayout.Load();
        }
    }
}
