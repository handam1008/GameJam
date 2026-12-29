using UnityEngine;

namespace TinyWorld
{
    public static class Palette
    {
        public static readonly Color Grass = Hex("7DB86A");
        public static readonly Color GrassTip = Hex("C6DE7A");
        public static readonly Color GrassDark = Hex("4E9164");
        public static readonly Color Shadow = Hex("5A4E96");
        public static readonly Color Path = Hex("EBD3A0");
        public static readonly Color SkyTop = Hex("4A78C8");
        public static readonly Color SkyMid = Hex("9CC4E4");
        public static readonly Color Horizon = Hex("FFD2A6");
        public static readonly Color Sun = Hex("FFE6BC");
        public static readonly Color Magic = Hex("B98CFF");
        public static readonly Color Slime = Hex("D9EFC2");
        public static readonly Color Gold = Hex("FFCB5C");
        public static readonly Color Ink = Hex("1E1B3A");
        public static readonly Color Outline = Hex("2B2350");
        public static readonly Color Cream = Hex("FFF4E0");
        public static readonly Color Muted = Hex("B0A8A6");
        public static readonly Color Wood = Hex("9A6540");
        public static readonly Color WoodDark = Hex("6B4232");
        public static readonly Color Stone = Hex("9A93A8");
        public static readonly Color StoneDark = Hex("6C6685");
        public static readonly Color Leaf = Hex("5FAE62");
        public static readonly Color Danger = Hex("FF4B5C");
        public static readonly Color Heal = Hex("7BE495");

        public static readonly Color Fire = Hex("FF6B3D");
        public static readonly Color Water = Hex("3FA9F5");
        public static readonly Color Wind = Hex("6FE3BC");
        public static readonly Color Earth = Hex("D09A52");
        public static readonly Color Ice = Hex("A6E3FF");

        static Color Hex(string hex)
        {
            ColorUtility.TryParseHtmlString("#" + hex, out var color);
            return color;
        }

        public static Color Health(float ratio) =>
            ratio < 0.5f ? Color.Lerp(Danger, Gold, ratio * 2f) : Color.Lerp(Gold, Heal, ratio * 2f - 1f);

        public static Color Alpha(this Color color, float alpha) { color.a = alpha; return color; }

        public static string Paint(this string text, Color color) => $"<color=#{ColorUtility.ToHtmlStringRGB(color)}>{text}</color>";

        public static Color Bright(this Color color, float intensity) =>
            new Color(color.r * intensity, color.g * intensity, color.b * intensity, color.a);
    }
}
