using System.Linq;
using SnailPlus;
using TinyWorld;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace BasePlus
{
    /// 새 게임의 첫걸음. 1부는 조작(ControlLesson), 2부는 수집: 풀과 나무 캐기 → 그물 만들기 → 한 마리 잡기 → 첫 비바리움 만들기 → 안에 풀 놓기 → 돌보기.
    /// 단계는 가진 것을 보고 정해서, 도중에 그물을 다 써도 알맞은 단계로 돌아간다.
    public class Tutorial
    {
        public enum Step { Fiber, Wood, Net, Catch, Jar, Plant, Care }

        const float SkipSeconds = 0.8f, NearEnough = 6f;
        static readonly string[] Titles = { "풀 캐기", "나무 캐기", "그물 만들기", "달팽이 잡기", "비바리움 만들기", "풀 놓아 주기", "돌보기" };

        readonly Host host;
        readonly RectTransform panel, intro;
        readonly Transform quest;
        readonly Text title, help, skip;
        readonly Text[] list;
        readonly Image skipFill;
        readonly RectTransform marker;
        readonly Text markerText;
        readonly Button pauseSkip;
        readonly GlowSpot glow;
        float heldFiber, heldWood, skipHeld, lookLeft;
        readonly FirstHome home;
        readonly HomeLesson lesson;
        readonly ControlLesson controls;
        readonly Text part;
        bool starting, asked, settled;
        Mat wanted;
        Vector3? goal;

        GameManager Game => host.Game;
        Vivarium Bag => Game.Vivarium;
        static int Need(Mat mat) => Workshop.Recipes[(int)Craft.Net].costs.First(c => c.mat == mat).count;

        public bool Running { get; private set; }
        /// 지금 필요한 재료가 있는 곳
        public Vector3? GoalPoint => goal;

        public Step Now => Game.CreaturesCaught > 0 ? host.Jars.Bare ? Step.Jar : lesson.Planted ? Step.Care : Step.Plant
            : Game.Workshop.AnyNet ? Step.Catch
            : Bag.Whole(Mat.Fiber) < Need(Mat.Fiber) ? Step.Fiber
            : Bag.Whole(Mat.Wood) < Need(Mat.Wood) ? Step.Wood : Step.Net;

        public Tutorial(Host host, BaseSave data)
        {
            this.host = host;
            quest = host.Ui.objective.transform.parent;
            starting = !Game.HasSave;
            Running = starting || data.tutorial;
            (heldFiber, heldWood) = (data.heldFiber, data.heldWood);

            controls = new ControlLesson(Game, !Running || data.controls || Game.CreaturesCaught > 0);

            panel = PlusUi.Rect("Tutorial", host.Hud, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(28f, -24f), new Vector2(560f, 415f));
            PlusUi.Picture("Back", panel, new Vector2(0f, 1f), Vector2.zero, panel.sizeDelta, null, Palette.Ink.Alpha(0.45f));
            part = PlusUi.Label("Part", panel, new Vector2(0f, 1f), new Vector2(22f, -12f), new Vector2(516f, 28f), 20, TextAnchor.MiddleLeft);
            title = PlusUi.Label("Title", panel, new Vector2(0f, 1f), new Vector2(22f, -42f), new Vector2(516f, 44f), 32, TextAnchor.MiddleLeft);
            title.color = Palette.Gold;
            help = PlusUi.Label("Help", panel, new Vector2(0f, 1f), new Vector2(22f, -90f), new Vector2(516f, 62f), 22, TextAnchor.UpperLeft);
            list = Titles.Select((_, i) => PlusUi.Label($"Step{i + 1}", panel, new Vector2(0f, 1f), new Vector2(22f, -162f - i * 29f), new Vector2(516f, 28f), 20, TextAnchor.MiddleLeft)).ToArray();
            skip = PlusUi.Label("Skip", panel, new Vector2(1f, 0f), new Vector2(-18f, 10f), new Vector2(260f, 30f), 20, TextAnchor.MiddleRight);
            skip.color = Palette.Cream.Alpha(0.75f);
            skipFill = PlusUi.Picture("SkipFill", panel, new Vector2(1f, 0f), new Vector2(-18f, 6f), new Vector2(0f, 4f), null, Palette.Gold);

            marker = PlusUi.Rect("TutorialMarker", host.Hud, Vector2.one * 0.5f, Vector2.one * 0.5f, Vector2.zero, new Vector2(120f, 60f));
            PlusUi.Picture("Dot", marker, Vector2.one * 0.5f, Vector2.zero, Vector2.one * 14f, null, Glow.Blue).rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            markerText = PlusUi.Label("Distance", marker, Vector2.one * 0.5f, new Vector2(0f, -22f), new Vector2(120f, 26f), 20, TextAnchor.MiddleCenter);
            glow = host.Glow.Add(Vector3.zero, 1.5f, 8f, () => Running && goal != null);

            intro = Intro();
            home = new FirstHome(host);
            lesson = new HomeLesson(host);
            pauseSkip = PlusUi.TextButton("SkipTutorial", host.Ui.pausePage.transform, Vector2.one * 0.5f, new Vector2(0f, -400f), new Vector2(300f, 56f), "튜토리얼 건너뛰기", 26, () => { Finish(true); Game.ClosePage(); });
            Show();
        }

        RectTransform Intro()
        {
            var ui = host.Ui;
            var screen = PlusUi.Screen("TutorialIntro", ui.craftPage.transform.parent);
            screen.SetSiblingIndex(ui.craftPage.transform.GetSiblingIndex() + 1);
            var dim = screen.gameObject.AddComponent<Image>();
            dim.color = Palette.Ink.Alpha(0.6f);
            var middle = Vector2.one * 0.5f;
            var heading = PlusUi.Label("Heading", screen, middle, new Vector2(0f, 120f), new Vector2(1200f, 80f), 54, TextAnchor.MiddleCenter);
            heading.text = "작은 세계에 온 것을 환영합니다";
            heading.color = Palette.Gold;
            PlusUi.Label("Body", screen, middle, new Vector2(0f, 20f), new Vector2(1200f, 100f), 28, TextAnchor.MiddleCenter).text = "<color=#FFCB5C>1부 조작</color>   움직이고 구르고 때리는 법을 익힙니다\n<color=#FFCB5C>2부 수집</color>   재료를 모아 달팽이를 잡고 첫 비바리움을 만듭니다";
            PlusUi.TextButton("Begin", screen, middle, new Vector2(-150f, -110f), new Vector2(220f, 64f), "시작하기", 32, () => Game.ClosePage());
            PlusUi.TextButton("Skip", screen, middle, new Vector2(150f, -110f), new Vector2(220f, 64f), "건너뛰기", 32, () => { Finish(true); Game.ClosePage(); });
            screen.gameObject.SetActive(false);
            return screen;
        }

        public void Update()
        {
            home.Update();
            controls.Watch();
            if (!Running || !Game.CanControl) { skipHeld = 0f; return; }
            if (starting)
            {
                // 처음 주는 재료로 바로 그물을 만들 수 있어서, 캐 보는 동안만 맡아 둔다.
                starting = false;
                heldFiber = Bag.Mats[(int)Mat.Fiber];
                heldWood = Bag.Mats[(int)Mat.Wood];
                Bag.Give(Mat.Fiber, -heldFiber);
                Bag.Give(Mat.Wood, -heldWood);
                host.Write();
            }
            if (!asked)
            {
                asked = true;
                if (!Game.HasSave) { Game.TogglePage(Host.IntroPage); return; }
            }
            // 처음 물에 들어가면 수영 편이 끝나거나 물에서 나올 때까지 기다린다.
            if (host.Swim.Active || host.Swim.Holding) { skipHeld = 0f; return; }
            if (controls.Tick(Time.deltaTime)) BeginCollecting();
            if (Game.CreaturesCaught > 0)
            {
                controls.Finish();
                if (!host.Jars.Bare)
                {
                    // 만든 비바리움에 달팽이가 들어가는 모습을 보고, 안에서 풀을 놓고 돌봐 준 다음 끝낸다.
                    if (!settled) { settled = true; if (home.Begin()) return; }
                    if (lesson.Done || !Bag.Residents.Any()) { Finish(false); return; }
                }
                else if (heldFiber + heldWood > 0f)
                {
                    GiveBack();
                    GameUI.Instance.Banner("첫 달팽이를 잡았습니다", "이제 등에 멜 첫 비바리움을 만들어 봅시다");
                    host.Write();
                }
            }
            var keyboard = Keyboard.current;
            skipHeld = keyboard != null && keyboard.tKey.isPressed ? skipHeld + Time.unscaledDeltaTime : 0f;
            if (skipHeld < SkipSeconds) return;
            // 조작 편에서는 조작 편만 건너뛴다.
            if (controls.Finished) { Finish(true); return; }
            skipHeld = 0f;
            controls.Finish();
            BeginCollecting();
        }

        void BeginCollecting()
        {
            GameUI.Instance.Banner("2부 수집", "재료를 모아 그물을 만들고 달팽이를 잡아 봅시다");
            Sfx.Play(Sound.Fanfare, 0.5f, 0f, 1.2f);
            host.Write();
        }

        public void Finish(bool skipped)
        {
            if (!Running) return;
            Running = false;
            controls.Finish();
            GiveBack();
            // 건너뛰면 만든 것으로 친다.
            host.Jars.Wear();
            if (skipped) GameUI.Instance.Toast("튜토리얼을 건너뛰었습니다");
            else
            {
                GameUI.Instance.Banner("작은 세계가 시작됐습니다", "Tab으로 언제든 꾸미고 돌볼 수 있습니다");
                Sfx.Play(Sound.Fanfare, 0.8f, 0f);
            }
            host.Write();
        }

        void GiveBack()
        {
            Bag.Give(Mat.Fiber, heldFiber);
            Bag.Give(Mat.Wood, heldWood);
            heldFiber = heldWood = 0f;
        }

        /// 비바리움 안에서 풀 놓기나 돌보기를 알려 주는 중이다.
        public bool Teaching => lesson.Showing;

        public void Dispose() => controls.Dispose();

        public void Save(BaseSave data)
        {
            data.tutorial = Running;
            data.controls = controls.Finished;
            (data.heldFiber, data.heldWood) = (heldFiber, heldWood);
        }

        public void Late()
        {
            home.Late();
            lesson.Late(Running);
            intro.gameObject.SetActive(Game.Page == Host.IntroPage);
            pauseSkip.gameObject.SetActive(Running);
            FindGoal();
            Show();
        }

        /// 들판에서 담아 와야 하는 재료 중 모자란 것. 땅에서 캐는 흙과 풀은 뺀다.
        Mat? Missing()
        {
            var step = Now;
            if (step == Step.Wood) return Mat.Wood;
            if (step != Step.Jar) return null;
            foreach (var (mat, count) in JarStore.Cost)
                if (mat != Mat.Soil && mat != Mat.Fiber && Bag.Whole(mat) < count) return mat;
            return null;
        }

        /// 그 재료를 주는 것 중 가장 가까운 것
        void FindGoal()
        {
            var missing = Running ? Missing() : null;
            if (missing == null || !controls.Finished) { goal = null; lookLeft = 0f; return; }
            if (missing != wanted) lookLeft = 0f;
            wanted = missing.Value;
            if ((lookLeft -= Time.deltaTime) > 0f) return;
            lookLeft = 0.25f;
            var here = Game.player.transform.position;
            var best = ShrinkableProp.All.Where(p => Gives(Game.database.PropNamed(p.name))).OrderBy(p => (p.transform.position - here).sqrMagnitude).FirstOrDefault();
            goal = best != null ? best.transform.position : host.Harvest.Nearest(here, Gives);
            if (goal != null) glow.at = goal.Value;
        }

        bool Gives(PropData prop) => prop != null && (prop.gift == wanted && prop.giftCount > 0 || prop.fromMaterial && prop.material == wanted);

        void Show()
        {
            panel.gameObject.SetActive(Running && !host.Swim.Active);
            // 원래의 할 일 상자는 같은 자리에 있어서 튜토리얼 동안 감춘다.
            quest.gameObject.SetActive(!Running && !host.Swim.Active);
            bool point = Running && goal != null && Game.CanControl;
            marker.gameObject.SetActive(point);
            if (!Running) return;
            bool collecting = controls.Finished;
            var names = collecting ? Titles : ControlLesson.Titles;
            int now = collecting ? (int)Now : controls.Now, past = !collecting && controls.Passed ? now + 1 : now;
            part.text = collecting ? "2부 수집" : "1부 조작";
            skip.text = collecting ? "T 길게 눌러 건너뛰기" : "T 길게 눌러 조작 편 건너뛰기";
            title.text = $"{now + 1}/{names.Length}   {names[now]}";
            help.text = collecting ? Help(Now) : $"{controls.Help}\n{controls.Progress}";
            for (int i = 0; i < list.Length; i++)
            {
                list[i].gameObject.SetActive(i < names.Length);
                if (i >= names.Length) continue;
                list[i].text = $"{(i < past ? "<color=#7BE495>완료</color>" : i == now ? "<color=#FFCB5C>지금</color>" : "다음")}   {names[i]}";
                list[i].color = Palette.Cream.Alpha(i == now ? 1f : 0.6f);
            }
            skipFill.rectTransform.sizeDelta = new Vector2(210f * Mathf.Clamp01(skipHeld / SkipSeconds), 4f);
            if (!point) return;
            marker.anchoredPosition = host.Pins.OnScreen(goal.Value + Vector3.up * 2f);
            markerText.text = $"{Vector3.Distance(goal.Value, Game.player.transform.position):0}m";
        }

        string Lead()
        {
            bool near = goal != null && Vector3.Distance(goal.Value, Game.player.transform.position) < NearEnough;
            return near ? "나무를 바라보고 우클릭으로 담으세요" : "파란 빛이 서 있는 나무로 가세요";
        }

        string Help(Step step)
        {
            switch (step)
            {
                case Step.Fiber: return $"풀밭에 서서 E를 누르고 있으면 땅을 캡니다\n풀   {Bag.Whole(Mat.Fiber)} / {Need(Mat.Fiber)}";
                case Step.Wood: return $"{Lead()}\n나무   {Bag.Whole(Mat.Wood)} / {Need(Mat.Wood)}";
                case Step.Net: return "C를 눌러 제작 화면을 열고 그물을 만드세요";
                case Step.Jar:
                    string have = string.Join("   ", JarStore.Cost.Select(c => $"{Materials.Name(c.mat)} {Bag.Whole(c.mat)}/{c.count}"));
                    return $"{(host.Jars.CanCraft ? "C를 눌러 제작 화면에서 비바리움을 만드세요" : goal != null ? Lead() : "풀밭에서 E를 누르고 있으면 흙과 풀이 나옵니다")}\n{have}";
                case Step.Plant:
                case Step.Care: return lesson.FieldHelp;
                default: return $"좌클릭으로 때려 약하게 만든 다음 우클릭으로 잡으세요\n남은 그물   {Game.Workshop.Count(Craft.Net) + Game.Workshop.Count(Craft.StrongNet)}";
            }
        }
    }
}
