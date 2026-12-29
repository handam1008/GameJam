using UnityEngine;

namespace TinyWorld
{
    /// <summary>입을 연 진주조개 속의 물방울구슬.</summary>
    public class ClamPearl : Landmark
    {
        public PearlClam clam;

        public override string Prompt => "E 물방울구슬 꺼내기";

        public override bool Use()
        {
            GameManager.Instance.Gather(Mat.Pearl, point.position, 1);
            Fx.WorldText(point.position + Vector3.up, $"+1 {Materials.Name(Mat.Pearl)}", Materials.Color(Mat.Pearl), 0.12f);
            Sfx.Play(Sound.Orb, 0.7f, 0f, 1.3f);
            clam.Take();
            return true;
        }
    }
}
