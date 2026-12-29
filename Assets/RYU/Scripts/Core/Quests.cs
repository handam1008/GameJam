using System;
using System.Collections.Generic;

namespace TinyWorld
{
    public static class Quests
    {
        const int FirstLevel = 8;
        const int LevelStep = 2;

        static readonly (Element element, string place)[] Guardians =
        {
            (Element.Water, "바다"), (Element.Fire, "화산"), (Element.Wind, "언덕"), (Element.Earth, "숲")
        };

        public static Element NextGuardian(ICollection<Element> beaten) =>
            Array.Find(Guardians, g => !beaten.Contains(g.element)).element;

        public static string GuardianName(Element element) => $"{Guardians[Order(element)].place} 수호신";
        public static int GuardianLevel(Element element) => FirstLevel + LevelStep * Order(element);

        static int Order(Element element) => Array.FindIndex(Guardians, g => g.element == element);
    }
}
