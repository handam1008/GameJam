using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace TinyWorld
{
    /// <summary>E로 시작하는 짧은 놀이. 점수에 따라 메달을 주고, 처음 딴 메달마다 선물이 따로 있다.</summary>
    public abstract class MiniGame : TownPlace
    {
        static readonly string[] medals = { "동메달", "은메달", "금메달" };

        [TextArea] public string rule;
        public string unit = "개";
        [Tooltip("동, 은, 금에 필요한 점수")] public int[] goals = { 10, 20, 30 };
        [Tooltip("처음 딴 메달의 선물")] public Cost[] bronze = new Cost[0], silver = new Cost[0], gold = new Cost[0];
        [Tooltip("두 번째부터 메달마다 받는 재료")] public Mat small = Mat.Fiber;

        float usualReach;

        /// <summary>지금 하고 있는 놀이</summary>
        public static MiniGame Now { get; private set; }

        protected bool Playing { get; private set; }

        string BestKey => "기록 " + title;
        string MedalKey => "메달 " + title;

        /// <summary>시작하기 전에 자리로 데려간다</summary>
        protected virtual IEnumerator Ready() { yield break; }
        protected abstract void Begin();
        protected abstract void Clear();
        /// <summary>끝난 뒤 돌아오는 길</summary>
        protected virtual IEnumerator Leave() { yield break; }

        protected override void Open()
        {
            int best = Game.Places[BestKey];
            Ask(rule + (best > 0 ? $"\n가장 좋은 기록 {best}{unit}" : ""), "시작하기");
        }

        void Ask(string words, string go)
        {
            int medal = Game.Places[MedalKey];
            string next = medal < 3 ? $"{medals[medal]}까지 {goals[medal]}{unit}" : "금메달을 땄어요";
            PlacePage.Open(title, () => words,
                new PlaceChoice { name = go, help = next, pick = () => { Game.ClosePage(); StartCoroutine(Play()); } },
                PlacePage.Close("그만두기"));
        }

        IEnumerator Play()
        {
            Now = this;
            usualReach = reach;
            reach = 0f;
            yield return Ready();
            for (int i = 3; i > 0; i--)
            {
                PlayBoard.Show(i.ToString(), title);
                Sfx.Play(Sound.Click, 0.8f, 0f, 1f);
                yield return new WaitForSeconds(0.65f);
            }
            Sfx.Play(Sound.Click, 0.9f, 0f, 1.6f);
            Playing = true;
            Begin();
        }

        protected void Finish(int score)
        {
            if (!Playing) return;
            Playing = false;
            Clear();
            StartCoroutine(Result(score));
        }

        IEnumerator Result(int score)
        {
            PlayBoard.Show($"{score}{unit}", "끝!");
            Sfx.Play(Sound.Fanfare, 0.7f, 0f, score >= goals[0] ? 1f : 0.8f);
            yield return new WaitForSeconds(1.1f);
            yield return Leave();
            PlayBoard.Hide();
            Now = null;
            reach = usualReach;
            int medal = goals.Count(g => score >= g), had = Game.Places[MedalKey];
            string words = medal > 0 ? $"{score}{unit}! {medals[medal - 1]}이에요." : $"{score}{unit}! {goals[0]}{unit}부터 동메달이에요.";
            if (score > Game.Places[BestKey])
            {
                Game.Places[BestKey] = score;
                words += " 새 기록이에요.";
            }
            string gift = Gifts(medal, had);
            if (gift != "") words += "\n" + gift + "를 받았어요.";
            int pay = Prize(medal, had);
            if (pay > 0)
            {
                words += $"\n{pay}골드를 벌었어요.";
                Game.Earn(pay, Game.player.Center + Vector3.up);
            }
            if (medal > had) Game.Places[MedalKey] = medal;
            if (medal > 0) Fx.Confetti(Game.player.Center, 20 + medal * 20);
            while (!Game.CanControl) yield return null;
            Ask(words, "다시 하기");
        }

        public static int Prize(int medal, int had)
        {
            int pay = medal * 10;
            for (int i = had; i < medal; i++) pay += (i + 1) * 50;
            return pay;
        }

        string Gifts(int medal, int had)
        {
            var given = new Dictionary<Mat, int>();
            void Add(Mat mat, int count) => given[mat] = (given.TryGetValue(mat, out int n) ? n : 0) + count;
            var firsts = new[] { bronze, silver, gold };
            for (int i = had; i < medal; i++) foreach (var c in firsts[i]) Add(c.mat, c.count);
            if (medal > 0 && medal <= had) Add(small, medal * 2);
            foreach (var g in given) Game.Vivarium.Give(g.Key, g.Value);
            return string.Join(", ", given.Select(g => $"{Materials.Name(g.Key)} {g.Value}개"));
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            if (Now == this) Now = null;
        }
    }
}
