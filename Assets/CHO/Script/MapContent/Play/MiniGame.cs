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

        public PlayKeeper keeper;
        [Tooltip("하겠다고 하면 나타나고 끝나면 사라지는 것")] public Transform[] props = new Transform[0];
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

        public override string Prompt => "E 이야기하기";
        public override Transform Shape => keeper.model;

        protected virtual void Awake()
        {
            foreach (var prop in props) prop.gameObject.SetActive(false);
        }

        /// <summary>놀이에 쓰는 것이 나타난다. 자리로 데려가야 하면 이어서 데려간다</summary>
        protected virtual IEnumerator Ready() { yield return new WaitForSeconds(PopIn.Show(props)); }
        protected abstract void Begin();
        protected abstract void Clear();
        /// <summary>끝난 뒤 돌아오는 길</summary>
        protected virtual IEnumerator Leave() { yield break; }

        protected override void Open()
        {
            int best = Game.Places[BestKey];
            keeper.Invite((best > 0 ? $"지금까지 가장 좋은 기록은 {best}{unit}! " : "") + Goal, Go);
        }

        string Goal
        {
            get
            {
                int medal = Game.Places[MedalKey];
                return medal < 3 ? $"{medals[medal]}은 {goals[medal]}{unit}부터야." : "금메달까지 다 땄네!";
            }
        }

        void Go() => StartCoroutine(Play());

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
            PopIn.Hide(props);
            Now = null;
            reach = usualReach;
            int medal = goals.Count(g => score >= g), had = Game.Places[MedalKey];
            string words = medal > 0 ? $"{score}{unit}! {medals[medal - 1]}이야!" : $"{score}{unit}! 아깝다.";
            if (score > Game.Places[BestKey])
            {
                Game.Places[BestKey] = score;
                words += " 새 기록이야!";
            }
            string gift = Gifts(medal, had);
            if (gift != "") words += "\n선물이야. " + gift + "!";
            int pay = Prize(medal, had);
            if (pay > 0)
            {
                words += $"\n{pay}골드{(gift != "" ? "도" : "를")} 줄게!";
                Game.Earn(pay, Game.player.Center + Vector3.up);
            }
            if (medal > had) Game.Places[MedalKey] = medal;
            if (medal > 0) Fx.Confetti(Game.player.Center, 20 + medal * 20);
            while (!Game.CanControl) yield return null;
            if (medal > 0) keeper.Hop(4);
            keeper.Ask(new[] { words, Goal + " 한 번 더 할래?" }, "한 번 더!", Go);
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
