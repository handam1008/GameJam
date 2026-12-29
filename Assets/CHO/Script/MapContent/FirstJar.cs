using System;
using System.Collections;
using UnityEngine;

namespace TinyWorld
{
    /// <summary>옛 온실의 첫 유리병 세계. 재료를 넣을 때마다 작은 세계가 되살아나고 옛이야기를 한 토막 들려준다.</summary>
    public class FirstJar : TownPlace
    {
        const float GrowSeconds = 1.4f;

        [Serializable]
        public class Stage
        {
            [Tooltip("넣는 줄에 뜨는 이름")] public string name;
            public Cost[] costs;
            [TextArea] public string story;
            [Tooltip("넣으면 병 안에 생기는 것")] public Transform thing;
        }

        [TextArea] public string opening;
        public Stage[] stages = new Stage[0];
        [Tooltip("다 되살리면 받는 알")] public SpeciesData egg;
        [Tooltip("다 되살리면 켜지는 빛")] public GameObject glow;

        float grown = 1f;

        string Key => title;
        int Step => Game.Places[Key];

        void Awake()
        {
            for (int i = 0; i < stages.Length; i++) stages[i].thing.gameObject.SetActive(i < Step);
            glow.SetActive(Step >= stages.Length);
        }

        void Update()
        {
            if (grown >= 1f) return;
            grown = Mathf.Min(1f, grown + Time.deltaTime / GrowSeconds);
            stages[Step - 1].thing.localScale = Vector3.one * Ease.OutBack(grown);
        }

        protected override void Open() => Tell(Step == 0 ? opening : stages[Step - 1].story);

        void Tell(string words)
        {
            if (Step >= stages.Length)
            {
                PlacePage.Open(title, () => words, PlacePage.Close("닫기"));
                return;
            }
            var stage = stages[Step];
            PlacePage.Open(title, () => words,
                new PlaceChoice { name = stage.name, help = "병 안에 넣어요", side = () => Price(stage.costs), can = () => Has(stage.costs), pick = () => Put(stage) },
                PlacePage.Close("다음에 할게요"));
        }

        void Put(Stage stage)
        {
            Pay(stage.costs);
            Game.Places[Key] = Step + 1;
            stage.thing.gameObject.SetActive(true);
            stage.thing.localScale = Vector3.zero;
            grown = 0f;
            Fx.Burst(transform.position + Vector3.up * 1.8f, Palette.Gold, 26, 5f);
            string words = stage.story;
            if (Step >= stages.Length)
            {
                glow.SetActive(true);
                var child = new CreatureInstance { species = egg, potential = 1.4f, traits = Trait.Big };
                bool room = Game.Vivarium.AddEgg(child);
                if (!room) Game.Vivarium.Add(child);
                words += room ? "\n\n이끼 아래에서 알 하나를 찾아 비바리움에 넣었어요." : $"\n\n새 친구가 따라왔어요: {egg.displayName}";
                Fx.Confetti(transform.position + Vector3.up * 3f, 50);
                Sfx.Play(Sound.Fanfare, 0.9f, 0f);
            }
            // 작은 세계가 자라는 모습을 보여 준 뒤에 이야기를 들려준다
            Game.ClosePage();
            StartCoroutine(TellSoon(words));
        }

        IEnumerator TellSoon(string words)
        {
            yield return new WaitForSeconds(GrowSeconds + 0.5f);
            if (Game.CanControl && Near(Game.player.transform.position)) Tell(words);
        }
    }
}
