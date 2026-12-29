using System.Linq;
using SnailPlus;
using TinyWorld;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace BasePlus
{
    /// 새 게임의 첫걸음: 풀과 나무 캐기 → 그물 만들기 → 한 마리 잡기 → 두 번째 비바리움 만들기.
    /// 단계는 가진 것을 보고 정해서, 도중에 그물을 다 써도 알맞은 단계로 돌아간다.
    public class Tutorial
    {
        public enum Step { Fiber, Wood, Net, Catch, Jar }

        const float SkipSeconds = 0.8f, NearEnough = 6f;
        static readonly string[] Titles = { "풀 캐기", "나무 캐기", "그물 만들기", "달팽이 잡기", "비바리움 만들기" };

        readonly Host host;
        readonly RectTransform panel, intro;
        readonly Transform quest;
        readonly Text title, help;
        readonly Text[] list;
        readonly Image skipFill;
        readonly RectTransform marker;
        readonly Text markerText;
        readonly Button pauseSkip;
        readonly GlowSpot glow;
        float heldFiber, heldWood, skipHeld, lookLeft;
        bool starting, asked;
        Mat wanted;
        Vector3? goal;

        GameManager Game => host.Game;
        Vivarium Bag => Game.Vivarium;
        static int Need(Mat mat) => Workshop.Recipes[(int)Craft.Net].costs.First(c => c.mat == mat).count;

        public bool Running { get; private set; }
        /// 지금 필요한 재료가 있는 곳
        public Vector3? GoalPoint => goal;

        public Step Now => Game.CreaturesCaught > 0 ? Step.Jar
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

            panel = PlusUi.Rect("Tutorial", host.Hud, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(28f, -24f), new Vector2(560f, 329f));
            PlusUi.Picture("Back", panel, new Vector2(0f, 1f), Vector2.zero, panel.sizeDelta, null, Palette.Ink.Alpha(0.45f));
            title = PlusUi.Label("Title", panel, new Vector2(0f, 1f), new Vector2(22f, -14f), new Vector2(516f, 44f), 32, TextAnchor.MiddleLeft);
            title.color = Palette.Gold;
            help = PlusUi.Label("Help", panel, new Vector2(0f, 1f), new Vector2(22f, -62f), new Vector2(516f, 62f), 22, TextAnchor.UpperLeft);
            list = Titles.Select((_, i) => PlusUi.Label($"Step{i + 1}", panel, new Vector2(0f, 1f), new Vector2(22f, -134f - i * 29f), new Vector2(516f, 28f), 20, TextAnchor.MiddleLeft)).ToArray();
            var skip = PlusUi.Label("Skip", panel, new Vector2(1f, 0f), new Vector2(-18f, 10f), new Vector2(260f, 30f), 20, TextAnchor.MiddleRight);
            skip.text = "T 길게 눌러 건너뛰기";
            skip.color = Palette.Cream.Alpha(0.75f);
            skipFill = PlusUi.Picture("SkipFill", panel, new Vector2(1f, 0f), new Vector2(-18f, 6f), new Vector2(0f, 4f), null, Palette.Gold);

            marker = PlusUi.Rect("TutorialMarker", host.Hud, Vector2.one * 0.5f, Vector2.one * 0.5f, Vector2.zero, new Vector2(120f, 60f));
            PlusUi.Picture("Dot", marker, Vector2.one * 0.5f, Vector2.zero, Vector2.one * 14f, null, Glow.Blue).rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            markerText = PlusUi.Label("Distance", marker, Vector2.one * 0.5f, new Vector2(0f, -22f), new Vector2(120f, 26f), 20, TextAnchor.MiddleCenter);
            glow = host.Glow.Add(Vector3.zero, 1.5f, 8f, () => Running && goal != null);

            intro = Intro();
            pauseSkip = PlusUi.TextButton("SkipTutorial", host.Ui.pausePage.transform, Vector2.one * 0.5f, new Vector2(0f, -260f), new Vector2(300f, 56f), "튜토리얼 건너뛰기", 26, () => { Finish(true); Game.ClosePage(); });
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
            PlusUi.Label("Body", screen, middle, new Vector2(0f, 20f), new Vector2(1200f, 100f), 28, TextAnchor.MiddleCenter).text = "재료를 캐서 그물을 만들고 첫 달팽이를 잡은 다음\n새 비바리움까지 만들어 봅시다";
            PlusUi.TextButton("Begin", screen, middle, new Vector2(-150f, -110f), new Vector2(220f, 64f), "시작하기", 32, () => Game.ClosePage());
            PlusUi.TextButton("Skip", screen, middle, new Vector2(150f, -110f), new Vector2(220f, 64f), "건너뛰기", 32, () => { Finish(true); Game.ClosePage(); });
            screen.gameObject.SetActive(false);
            return screen;
        }

        public void Update()
        {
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
            if (Game.CreaturesCaught > 0)
            {
                if (host.Jars.Made > 0) { Finish(false); return; }
                if (heldFiber + heldWood > 0f)
                {
                    GiveBack();
                    GameUI.Instance.Banner("첫 달팽이를 잡았습니다", "이제 새 비바리움을 만들어 봅시다");
                    host.Write();
                }
            }
            var keyboard = Keyboard.current;
            skipHeld = keyboard != null && keyboard.tKey.isPressed ? skipHeld + Time.unscaledDeltaTime : 0f;
            if (skipHeld >= SkipSeconds) Finish(true);
        }

        public void Finish(bool skipped)
        {
            if (!Running) return;
            Running = false;
            GiveBack();
            if (skipped) GameUI.Instance.Toast("튜토리얼을 건너뛰었습니다");
            else
            {
                GameUI.Instance.Banner("새 비바리움을 만들었습니다", "거점 책상에 놓였습니다. 다가가서 E로 바꿔 멥니다");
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

        public void Save(BaseSave data)
        {
            data.tutorial = Running;
            (data.heldFiber, data.heldWood) = (heldFiber, heldWood);
        }

        public void Late()
        {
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
            if (missing == null) { goal = null; lookLeft = 0f; return; }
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
            panel.gameObject.SetActive(Running);
            // 원래의 할 일 상자는 같은 자리에 있어서 튜토리얼 동안 감춘다.
            quest.gameObject.SetActive(!Running);
            bool point = Running && goal != null && Game.CanControl;
            marker.gameObject.SetActive(point);
            if (!Running) return;
            var step = Now;
            title.text = $"{(int)step + 1}/{Titles.Length}   {Titles[(int)step]}";
            help.text = Help(step);
            for (int i = 0; i < list.Length; i++)
            {
                bool done = i < (int)step;
                list[i].text = $"{(done ? "<color=#7BE495>완료</color>" : i == (int)step ? "<color=#FFCB5C>지금</color>" : "다음")}   {Titles[i]}";
                list[i].color = Palette.Cream.Alpha(i == (int)step ? 1f : 0.6f);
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
                case Step.Fiber: return $"WASD로 움직이고, E를 누르고 있으면 땅을 캡니다\n풀   {Bag.Whole(Mat.Fiber)} / {Need(Mat.Fiber)}";
                case Step.Wood: return $"{Lead()}\n나무   {Bag.Whole(Mat.Wood)} / {Need(Mat.Wood)}";
                case Step.Net: return "C를 눌러 제작 화면을 열고 그물을 만드세요";
                case Step.Jar:
                    string have = string.Join("   ", JarStore.Cost.Select(c => $"{Materials.Name(c.mat)} {Bag.Whole(c.mat)}/{c.count}"));
                    return $"{(host.Jars.CanCraft ? "C를 눌러 제작 화면에서 비바리움을 만드세요" : goal != null ? Lead() : "풀밭에서 E를 누르고 있으면 흙과 풀이 나옵니다")}\n{have}";
                default: return $"좌클릭으로 때려 약하게 만든 다음 우클릭으로 잡으세요\n남은 그물   {Game.Workshop.Count(Craft.Net) + Game.Workshop.Count(Craft.StrongNet)}";
            }
        }
    }
}
