using UnityEngine;

namespace TinyWorld
{
    public enum Element { None, Fire, Water, Wind, Earth }

    /// 상성: 물 > 불 > 바람 > 땅 > 물
    public static class ElementChart
    {
        public const float Strong = 2f;
        public const float Weak = 0.5f;

        /// e를 이기는 속성
        public static Element CounterOf(Element e)
        {
            switch (e)
            {
                case Element.Fire: return Element.Water;
                case Element.Water: return Element.Earth;
                case Element.Earth: return Element.Wind;
                case Element.Wind: return Element.Fire;
                default: return Element.None;
            }
        }

        public static float Multiplier(Element attack, Element defend)
        {
            if (attack == Element.None || defend == Element.None) return 1f;
            if (CounterOf(defend) == attack) return Strong;
            if (CounterOf(attack) == defend) return Weak;
            return 1f;
        }

        public static string Name(Element e)
        {
            switch (e)
            {
                case Element.Fire: return "불";
                case Element.Water: return "물";
                case Element.Wind: return "바람";
                case Element.Earth: return "땅";
                default: return "무속성";
            }
        }

        public static Color Color(Element e)
        {
            switch (e)
            {
                case Element.Fire: return Palette.Fire;
                case Element.Water: return Palette.Water;
                case Element.Wind: return Palette.Wind;
                case Element.Earth: return Palette.Earth;
                default: return Palette.Magic;
            }
        }
    }
}
