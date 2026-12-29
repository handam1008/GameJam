using System;
using System.Linq;
using SnailPlus;
using TinyWorld;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace BasePlus
{
    /// 물에 처음 들어갔을 때 한 번만 나오는 수영 편: 헤엄치기 → 잠수하기 → 떠오르기.
    /// 하던 튜토리얼이 있으면 그 자리를 잠깐 빌려 쓰고, 물에서 나오면 돌려준다. 다시 들어가면 하던 단계부터 이어진다.
    public class SwimLesson
    {
        static readonly string[] Titles = { "헤엄치기", "잠수하기", "떠오르기" };
        const int Swim = 0, Dive = 1, Rise = 2;
        const float SwimMeters = 6f, DiveSeconds = 1.5f, RestSeconds = 0.6f, SkipSeconds = 0.8f;
        /// 물가에서 오르락내리락해도 화면이 깜박이지 않게, 물에서 나와도 잠깐 남겨 둔다.
        const float LingerSeconds = 2f;
        /// 몸이 다 잠길 만한 깊이
        const float DeepEnough = 2.2f;

        readonly Host host;
        readonly RectTransform panel;
        readonly Text title, help;
        readonly Text[] list;
        readonly Image skipFill;
        float done, rest, linger, skipHeld;
        bool sunk, holding;
        Vector3 spot;
        int now;

        GameManager Game => host.Game;

        public bool Finished { get; private set; }
        public bool Active => !Finished && linger > 0f;
        /// 수영 편을 건너뛰느라 누른 T를 떼기 전까지, 다른 튜토리얼까지 건너뛰면 안 된다.
        public bool Holding => holding;

        public SwimLesson(Host host, BaseSave data)
        {
            this.host = host;
            Finished = data.swim;
            var corner = new Vector2(0f, 1f);
            panel = PlusUi.Rect("SwimLesson", host.Hud, corner, corner, new Vector2(28f, -24f), new Vector2(560f, 300f));
            PlusUi.Picture("Back", panel, corner, Vector2.zero, panel.sizeDelta, null, Palette.Ink.Alpha(0.45f));
            PlusUi.Label("Part", panel, corner, new Vector2(22f, -12f), new Vector2(516f, 28f), 20, TextAnchor.MiddleLeft).text = "수영";
            title = PlusUi.Label("Title", panel, corner, new Vector2(22f, -42f), new Vector2(516f, 44f), 32, TextAnchor.MiddleLeft);
            title.color = Palette.Gold;
            help = PlusUi.Label("Help", panel, corner, new Vector2(22f, -90f), new Vector2(516f, 62f), 22, TextAnchor.UpperLeft);
            list = Titles.Select((_, i) => PlusUi.Label($"Step{i + 1}", panel, corner, new Vector2(22f, -162f - i * 29f), new Vector2(516f, 28f), 20, TextAnchor.MiddleLeft)).ToArray();
            var skip = PlusUi.Label("Skip", panel, new Vector2(1f, 0f), new Vector2(-18f, 10f), new Vector2(300f, 30f), 20, TextAnchor.MiddleRight);
            skip.color = Palette.Cream.Alpha(0.75f);
            skip.text = "T 길게 눌러 수영 편 건너뛰기";
            skipFill = PlusUi.Picture("SkipFill", panel, new Vector2(1f, 0f), new Vector2(-18f, 6f), new Vector2(0f, 4f), null, Palette.Gold);
            panel.gameObject.SetActive(false);
        }

        /// 용암도 헤엄치는 것으로 치고 늪은 독이라, 배우기 좋은 물에서만 연다.
        bool InWater()
        {
            var player = Game.player;
            var at = player.transform.position;
            return player.Swimming && player.Mount == null
                && WorldLayout.SurfaceAt(at.x, at.z) != Surface.Lava && WorldLayout.RegionAt(at.x, at.z).key != "swamp";
        }

        public void Update()
        {
            var keyboard = Keyboard.current;
            bool skipKey = keyboard != null && keyboard.tKey.isPressed;
            holding &= skipKey;
            if (Finished) return;
            var here = Game.player.transform.position;
            var step = here - spot;
            spot = here;
            if (!Game.CanControl) { skipHeld = 0f; return; }

            bool wet = InWater();
            linger = wet ? LingerSeconds : linger - Time.deltaTime;
            if (!Active) { skipHeld = 0f; return; }

            skipHeld = skipKey ? skipHeld + Time.unscaledDeltaTime : 0f;
            if (skipHeld >= SkipSeconds)
            {
                holding = true;
                Finish();
                return;
            }
            if (rest > 0f)
            {
                if ((rest -= Time.deltaTime) > 0f) return;
                done = rest = 0f;
                sunk = false;
                if (++now < Titles.Length) return;
                Finish();
                GameUI.Instance.Banner("수영을 익혔습니다", "숨 막대가 바닥나기 전에 물 위로 올라오세요");
                Sfx.Play(Sound.Fanfare, 0.5f, 0f, 1.2f);
                return;
            }
            if (!wet) return;
            if (Learn(step)) Pass();
        }

        bool Learn(Vector3 step)
        {
            bool under = Game.player.Submerged;
            switch (now)
            {
                case Swim:
                    step.y = 0f;
                    // 순간 이동한 거리는 세지 않는다.
                    if (step.magnitude < 2f) done += step.magnitude;
                    return done >= SwimMeters;
                case Dive:
                    if (under) done += Time.deltaTime;
                    return done >= DiveSeconds;
                default:
                    sunk |= under;
                    return sunk && !under;
            }
        }

        void Pass()
        {
            rest = RestSeconds;
            Sfx.Play(Sound.Orb, 0.6f, 0f, 1f + now * 0.1f);
        }

        void Finish()
        {
            now = Mathf.Min(now, Titles.Length - 1);
            Finished = true;
            host.Write();
        }

        public void Save(BaseSave data) => data.swim = Finished;

        public void Late()
        {
            panel.gameObject.SetActive(Active);
            if (!Active) return;
            int past = rest > 0f ? now + 1 : now;
            title.text = $"{now + 1}/{Titles.Length}   {Titles[now]}";
            help.text = Help();
            for (int i = 0; i < list.Length; i++)
            {
                list[i].text = $"{(i < past ? "<color=#7BE495>완료</color>" : i == now ? "<color=#FFCB5C>지금</color>" : "다음")}   {Titles[i]}";
                list[i].color = Palette.Cream.Alpha(i == now ? 1f : 0.6f);
            }
            skipFill.rectTransform.sizeDelta = new Vector2(270f * Mathf.Clamp01(skipHeld / SkipSeconds), 4f);
        }

        bool Deep()
        {
            var at = Game.player.transform.position;
            return WorldLayout.Height(at.x, at.z) < WorldLayout.WaterLevel - DeepEnough;
        }

        string Help()
        {
            if (now == Swim) return $"물에서는 몸이 저절로 뜹니다. W A S D로 헤엄치세요\n{Mathf.Min(Mathf.Floor(done), SwimMeters):0} / {SwimMeters:0}m";
            bool dive = now == Dive || !sunk && rest <= 0f && !Game.player.Submerged;
            if (dive && !Deep()) return "여기는 얕아서 잠수할 수 없습니다\n더 깊은 곳으로 헤엄쳐 가세요";
            if (now == Dive) return "왼쪽 Ctrl을 누르고 있으면 잠수합니다\n화면 가운데 막대가 남은 숨입니다";
            return dive ? "왼쪽 Ctrl로 잠수했다가\nSpace를 눌러 떠올라 보세요" : "Space를 누르고 있으면 떠오릅니다\n물 위로 올라오면 숨이 다시 찹니다";
        }
    }
}
