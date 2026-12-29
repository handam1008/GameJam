using System;
using System.Collections.Generic;

namespace TinyWorld
{
    public static class Quests
    {
        static readonly (Element element, string place, int level)[] Guardians =
        {
            (Element.Water, "바다", 22), (Element.Wind, "언덕", 32), (Element.Earth, "숲", 52), (Element.Fire, "화산", 82)
        };

        public static Element NextGuardian(ICollection<Element> beaten) =>
            Array.Find(Guardians, g => !beaten.Contains(g.element)).element;

        public static string GuardianName(Element element) => $"{Guardians[Order(element)].place} 수호신";
        public static int GuardianLevel(Element element) => Guardians[Order(element)].level;

        static int Order(Element element) => Array.FindIndex(Guardians, g => g.element == element);
    }
}
