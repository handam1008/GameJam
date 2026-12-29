using UnityEngine;

namespace TinyWorld
{
    /// <summary>단풍잎을 들고 나는 동안 플레이어만 앞으로 미는 바람</summary>
    public class GlideWind : SeaStream
    {
        public Vector3 Push { get; set; }

        protected override Vector3 Flow(Vector3 at) => Push != Vector3.zero && (at - Game.player.transform.position).sqrMagnitude < 0.01f ? Push : Vector3.zero;
    }
}
