using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TinyWorld
{
    [DefaultExecutionOrder(100)]
    public class SnailRace : NpcJob
    {
        const int Rivals = 5, Cheers = 3, FewestEvents = 3, MostEvents = 5;
        static readonly int[] Bets = { 10, 50, 100, 300 };

        public RaceStage stage;
        [Tooltip("1등, 2등, 3등이 건 골드의 몇 배를 받는지")] public float[] payouts = { 2f, 1.5f, 1f };
        [Tooltip("경주하는 동안 숨기는 장식 달팽이")] public GameObject[] decorations;

        Racer mine;
        Coroutine events;
        int cheers, finished, bet;
        bool open, started;

        static GameManager Game => GameManager.Instance;
        static GameUI Ui => GameUI.Instance;

        public override List<TalkOption> Options
        {
            get
            {
                var options = new List<TalkOption>();
                var slots = Game.Vivarium.Slots;
                for (int i = 0; i < slots.Length; i++)
                {
                    var snail = slots[i];
                    if (snail != null && !snail.Fainted) options.Add(new TalkOption { number = i + 1, label = snail.Label, question = $"얼마를 걸래? 지금 {Game.Gold}골드 있어.", next = Stakes(snail) });
                }
                return options;
            }
        }

        List<TalkOption> Stakes(CreatureInstance snail)
        {
            var amounts = Bets.Where(b => b < Game.Gold).ToList();
            if (Game.Gold > 0) amounts.Add(Game.Gold);
            amounts.Add(0);
            return amounts.Select((amount, i) => new TalkOption
            {
                number = i + 1,
                label = amount == 0 ? "안 걸고 보기" : amount == Game.Gold ? $"전부 ({amount}골드)" : $"{amount}골드",
                pick = () => Begin(snail, amount)
            }).ToList();
        }

        public int Payout(int gold, int place) => place > 0 && place <= payouts.Length ? Mathf.FloorToInt(gold * payouts[place - 1]) : 0;

        void Begin(CreatureInstance snail, int gold)
        {
            Game.TogglePage(Page.Race);
            if (Game.Page != Page.Race) return;
            Game.RecallAlly();
            Game.Gold -= bet = gold;
            Game.Achievements.Add(Feats.Race);
            open = true;
            started = false;
            cheers = Cheers;
            finished = 0;
            Ui.race.Show(stage, cheers, bet);
            StartCoroutine(Hold(snail));
        }

        IEnumerator Hold(CreatureInstance snail)
        {
            yield return Ui.Fade(1f);
            SetDecorations(false);
            stage.Gather(Game.database.species.Where(s => s != snail.species).OrderBy(_ => Random.value).Take(Rivals).ToList(), snail);
            mine = stage.Racers.Find(r => r.Mine);
            stage.lens.Follow(mine);
            yield return Ui.Fade(0f);

            for (int count = 3; count > 0; count--)
            {
                Ui.Banner(count.ToString(), "");
                Sfx.Play(Sound.Orb, 0.8f, 0f);
                yield return new WaitForSeconds(0.9f);
            }
            Ui.Banner("출발!", "");
            Sfx.Play(Sound.Fanfare, 0.6f, 0f);
            started = true;
            events = StartCoroutine(Surprise());

            yield return new WaitUntil(() => Settled);
            if (mine.Out) yield return new WaitForSeconds(2f);
            ShowResult();
            yield return new WaitForSeconds(4f);
            yield return Ui.Fade(1f);
            Close();
            Game.ClosePage();
            yield return Ui.Fade(0f);
        }

        bool Settled => mine.Finished || mine.Out;

        IEnumerator Surprise()
        {
            var picked = RaceEvent.All.OrderBy(_ => Random.value).Take(Random.Range(FewestEvents, MostEvents + 1)).ToList();
            for (int i = 0; i < picked.Count; i++)
            {
                float mark = stage.track.Length * (0.1f + 0.7f * (i + Random.Range(0f, 0.6f)) / picked.Count);
                yield return new WaitUntil(() => stage.Front >= mark);
                if (Settled || stage.Free.Count < 3) yield break;
                yield return picked[i].Play(stage);
            }
        }

        void Update()
        {
            if (!open) return;
            if (Game.Page != Page.Race) { Leave(); return; }
            if (!started) return;
            float front = stage.Front;
            foreach (var racer in stage.Racers)
            {
                if (racer.Out) continue;
                racer.Run(front - racer.Progress);
                if (!racer.Finished && racer.Progress >= stage.track.Length) racer.Finish(++finished);
            }
            if (cheers == 0 || mine.Finished || !mine.isActiveAndEnabled || mine.Cheering || !Keyboard.current.spaceKey.wasPressedThisFrame) return;
            cheers--;
            mine.Cheer();
            Sfx.Play(Sound.LevelUp, 0.6f);
        }

        void LateUpdate()
        {
            if (open) Ui.race.Show(stage, cheers, bet);
        }

        void ShowResult()
        {
            stage.Quiet = true;
            int won = Payout(bet, mine.Place);
            Game.Gold += won;
            if (mine.Place == 1 && !mine.Out)
            {
                Game.Achievements.Add(Feats.RaceWin);
                if (bet > 0) Game.Achievements.Add(Feats.RaceBetWin);
            }
            string text = bet == 0 ? "골드는 걸지 않았습니다" : won > 0 ? $"{won}골드를 받았습니다" : $"걸었던 {bet}골드를 잃었습니다";
            Ui.Banner(mine.Out ? "탈락!" : $"{mine.Place}등!", text);
            bool happy = mine.Finished && mine.Place <= payouts.Length;
            Sfx.Play(happy ? Sound.Fanfare : Sound.Deny, 0.9f, 0f);
            if (happy) Fx.Confetti(mine.Top, 50);
        }

        void Leave()
        {
            StopAllCoroutines();
            Close();
            StartCoroutine(Ui.Fade(0f));
        }

        void Close()
        {
            open = false;
            if (events != null) StopCoroutine(events);
            if (stage.Racers.Count == 0) return;
            stage.Clear();
            stage.lens.Release();
            SetDecorations(true);
        }

        void SetDecorations(bool on)
        {
            foreach (var decoration in decorations) decoration.SetActive(on);
        }
    }
}
