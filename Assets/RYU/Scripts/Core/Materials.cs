using UnityEngine;

namespace TinyWorld
{
    public enum Mat { Soil, Sand, Stone, Water, Honey, Fiber, Wood, Pearl, Glow }

    public static class Materials
    {
        public const int Count = 9;

        static readonly string[] Names = { "흙", "모래", "돌", "물", "꿀", "풀", "나무", "물방울구슬", "빛가루" };

        static readonly string[] Helps =
        {
            "쌓아서 땅을 만듭니다. 젖으면 풀이 자랍니다.",
            "잘 무너지는 완만한 땅입니다. 물가나 사막에 좋습니다.",
            "가파르게 쌓입니다. 둑과 절벽에 좋습니다.",
            "낮은 곳으로 흐르고 고입니다. 주변 흙을 적십니다.",
            "천천히 흐르는 끈적한 액체입니다. 물 밑에 깔립니다.",
            "흙에 뿌리면 풀밭이 됩니다. 젖은 흙에서 번집니다.",
            "나뭇가지로 놓습니다. 물에 뜹니다.",
            "반짝이는 구슬로 놓습니다.",
            "빛나는 구슬로 놓습니다."
        };

        static readonly int[] Worths = { 2, 2, 3, 2, 8, 3, 4, 20, 15 };

        static readonly Color[] Colors =
        {
            Palette.Wood, Palette.Path, Palette.Stone, Palette.Water, Palette.Gold, Palette.Leaf,
            Palette.WoodDark, UnityEngine.Color.Lerp(Palette.Water, Palette.Cream, 0.65f), UnityEngine.Color.Lerp(Palette.Gold, Palette.Cream, 0.45f)
        };

        public static string Name(Mat m) => Names[(int)m];
        public static string Help(Mat m) => Helps[(int)m];
        public static int Worth(Mat m) => Worths[(int)m];
        public static Color Color(Mat m) => Colors[(int)m];
    }
}
