using UnityEngine;

namespace TinyWorld
{
    /// <summary>드러난 청자고둥 옆의 물방울구슬.</summary>
    public class ConePearl : Landmark
    {
        public ConeSnail snail;

        public override string Prompt => "E 물방울구슬 줍기";

        public override bool Use()
        {
            GameManager.Instance.Gather(Mat.Pearl, point.position, 1);
            Fx.WorldText(point.position + Vector3.up, $"+1 {Materials.Name(Mat.Pearl)}", Materials.Color(Mat.Pearl), 0.12f);
            Sfx.Play(Sound.Orb, 0.7f, 0f, 1.3f);
            snail.Taken();
            return true;
        }
    }
}
