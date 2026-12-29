using UnityEngine;

namespace TinyWorld
{
    public enum Element { None, Fire, Water, Wind, Earth, Ice, Grass }

    public static class ElementChart
    {
        public const float Strong = 2f;
        public const float Weak = 0.5f;

        public static Element CounterOf(Element e)
        {
            switch (e)
            {
                case Element.Fire: return Element.Water;
                case Element.Water: return Element.Earth;
                case Element.Earth: return Element.Wind;
                case Element.Wind: return Element.Fire;
                case Element.Ice: return Element.Fire;
                case Element.Grass: return Element.Ice;
                default: return Element.None;
            }
        }

        public static float Multiplier(Element attack, Element defend)
        {
            if (attack == Element.None || defend == Element.None) return 1f;
            if (Beats(attack, defend)) return Strong;
            if (Beats(defend, attack)) return Weak;
            return 1f;
        }

        static bool Beats(Element attack, Element defend) =>
            CounterOf(defend) == attack || attack == Element.Grass && defend == Element.Water;

        public static string Name(Element e)
        {
            switch (e)
            {
                case Element.Fire: return "불";
                case Element.Water: return "물";
                case Element.Wind: return "바람";
                case Element.Earth: return "땅";
                case Element.Ice: return "얼음";
                case Element.Grass: return "풀";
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
                case Element.Ice: return Palette.Ice;
                case Element.Grass: return Palette.Leaf;
                default: return Palette.Magic;
            }
        }
    }
}
