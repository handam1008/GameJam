using System.Collections.Generic;
using UnityEngine;

namespace TinyWorld
{
    /// <summary>몸을 밀어 옮기는 물살. 플레이어와 달팽이 모두 같은 힘을 받는다.</summary>
    public abstract class SeaStream : MonoBehaviour
    {
        static readonly List<SeaStream> all = new List<SeaStream>();

        /// <summary>이 자리에서 물살이 미는 속도(m/s)</summary>
        public static Vector3 At(Vector3 at)
        {
            Vector3 sum = Vector3.zero;
            foreach (var stream in all) sum += stream.Flow(at);
            return sum;
        }

        protected abstract Vector3 Flow(Vector3 at);

        void OnEnable() => all.Add(this);
        void OnDisable() => all.Remove(this);

        protected static GameManager Game => GameManager.Instance;
    }
}
