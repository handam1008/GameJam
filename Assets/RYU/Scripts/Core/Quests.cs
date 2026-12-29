using System;
using System.Collections.Generic;

namespace TinyWorld
{
    public static class Quests
    {
        static readonly (Element element, string place, int level)[] Guardians =
        {
            (Element.Earth, "숲", 22), (Element.Water, "바다", 42), (Element.Wind, "언덕", 72), (Element.Fire, "화산", 82)
        };

        public static Element NextGuardian(ICollection<Element> beaten) =>
            Array.Find(Guardians, g => !beaten.Contains(g.element)).element;

        public static string GuardianName(Element element) => $"{Guardians[Order(element)].place} 수호신";
        public static int GuardianLevel(Element element) => Guardians[Order(element)].level;

        static int Order(Element element) => Array.FindIndex(Guardians, g => g.element == element);
    }
}
