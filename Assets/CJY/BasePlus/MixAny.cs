using SnailPlus;
using TinyWorld;
using UnityEngine;

namespace BasePlus
{
    /// 속성이 달라도 교배할 수 있게 한다. 정해진 조합이 있으면 그 달팽이가, 없으면 부모 중 하나와 같은 달팽이가 태어난다.
    public class MixAny
    {
        readonly Host host;
        readonly System.Func<SpeciesData, SpeciesData, SpeciesData> made;
        int eggs;
        bool first;

        Vivarium Home => host.Game.Vivarium;

        public MixAny(Host host)
        {
            this.host = host;
            made = Home.Mix;
            Home.Mix = Of;
            Roll();
        }

        void Roll()
        {
            eggs = Home.Eggs.Count;
            first = Random.value < 0.5f;
        }

        /// 같은 속성끼리는 원래 게임이 알아서 부모 중 하나를 고른다.
        SpeciesData Of(SpeciesData a, SpeciesData b) => made(a, b) ?? (a.element == b.element ? null : string.CompareOrdinal(a.name, b.name) < 0 == first ? a : b);

        static readonly System.Reflection.FieldInfo Pair = typeof(VivariumPanel).GetField("pair", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);

        public void Late()
        {
            if (Home.Eggs.Count != eggs) Roll();
            var panel = host.Ui.vivarium;
            if (!host.Game.VivariumOpen || !panel.breed.activeInHierarchy || !panel.layButton.interactable) return;
            var pair = (CreatureInstance[])Pair.GetValue(panel);
            if (pair[0] == null || pair[1] == null) return;
            SpeciesData a = pair[0].species, b = pair[1].species;
            if (a.element == b.element || made(a, b) != null) return;
            // 어느 쪽이 나올지는 낳을 때까지 알려 주지 않는다.
            panel.forecast.text = panel.forecast.text.Replace($"{Of(a, b).displayName} 태어남", $"{Korean.Or(a.displayName)} {b.displayName} 태어남");
        }
    }
}
