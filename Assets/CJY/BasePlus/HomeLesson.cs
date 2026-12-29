using System.Linq;
using SnailPlus;
using TinyWorld;
using UnityEngine;
using UnityEngine.UI;

namespace BasePlus
{
    /// 튜토리얼의 마지막: 비바리움을 펼쳐 풀을 직접 뿌리고 → 달팽이가 기어가 먹는 것을 보고 → 돌보기에서 쓰다듬고 먹여 본다.
    /// 원래 화면과 단추를 그대로 쓰고, 안내 글과 누를 곳의 테두리만 얹는다.
    public class HomeLesson
    {
        const float SeeSeconds = 0.8f, LookSeconds = 0.8f, WalkPace = 1.1f, EatSeconds = 1.8f, EnoughGrass = 0.4f, FrameGap = 6f, FrameWidth = 4f;
        const float FoodGain = 5f, MoodGain = 25f;
        const int Handful = 3;

        readonly Host host;
        readonly RectTransform root, frame, bar, careRoot;
        readonly CanvasGroup board;
        readonly Text title, help, value;
        readonly Image fill;
        CreatureInstance snail;
        Vector3 from, stop, dish, bare;
        float fiber, spread, sown, clock = -1f, walkSeconds, moodFrom, foodFrom, shown, love, careFood;
        int bites;
        bool wasOpen, wasCaring, petted, fed, cared;

        GameManager Game => host.Game;
        VivariumTank Tank => Game.tank;
        VivariumPanel Panel => host.Ui.vivarium;
        bool Caring => careRoot != null && careRoot.gameObject.activeSelf;

        /// 풀을 뿌리고 달팽이가 다 먹었다.
        public bool Planted { get; private set; }
        /// 돌보기까지 해 보고 비바리움을 닫았다.
        public bool Done { get; private set; }

        public HomeLesson(Host host)
        {
            this.host = host;
            var page = host.Ui.craftPage.transform;
            careRoot = host.Ui.vivarium.transform.parent.Find("CareMode") as RectTransform;
            root = PlusUi.Screen("HomeLesson", page.parent);
            root.SetSiblingIndex(page.GetSiblingIndex() + 1);
            var group = root.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = group.interactable = false;

            var top = new Vector2(0.5f, 1f);
            PlusUi.Picture("Back", root, top, new Vector2(0f, -84f), new Vector2(860f, 104f), null, Palette.Ink.Alpha(0.62f));
            title = PlusUi.Label("Title", root, top, new Vector2(0f, -92f), new Vector2(820f, 44f), 32, TextAnchor.MiddleCenter);
            title.color = Palette.Gold;
            help = PlusUi.Label("Help", root, top, new Vector2(0f, -138f), new Vector2(820f, 40f), 24, TextAnchor.MiddleCenter);

            bar = PlusUi.Rect("Mood", root, top, top, new Vector2(0f, -272f), new Vector2(460f, 56f));
            PlusUi.Picture("Back", bar, Vector2.one * 0.5f, Vector2.zero, bar.sizeDelta, null, Palette.Ink.Alpha(0.62f));
            PlusUi.Label("Name", bar, new Vector2(0f, 0.5f), new Vector2(18f, 0f), new Vector2(90f, 40f), 24, TextAnchor.MiddleLeft).text = "만족도";
            PlusUi.Picture("Track", bar, new Vector2(0f, 0.5f), new Vector2(112f, 0f), new Vector2(240f, 14f), null, Palette.Cream.Alpha(0.25f));
            fill = PlusUi.Picture("Fill", bar, new Vector2(0f, 0.5f), new Vector2(112f, 0f), new Vector2(0f, 14f), null, Palette.Heal);
            value = PlusUi.Label("Value", bar, new Vector2(1f, 0.5f), new Vector2(-18f, 0f), new Vector2(80f, 40f), 24, TextAnchor.MiddleRight);
            board = bar.gameObject.AddComponent<CanvasGroup>();
            board.alpha = 0f;

            frame = PlusUi.Rect("Frame", root, Vector2.one * 0.5f, Vector2.one * 0.5f, Vector2.zero, Vector2.zero);
            Side("Left", Vector2.zero, new Vector2(0f, 1f), new Vector2(FrameWidth, 0f));
            Side("Right", new Vector2(1f, 0f), Vector2.one, new Vector2(FrameWidth, 0f));
            Side("Bottom", Vector2.zero, new Vector2(1f, 0f), new Vector2(0f, FrameWidth));
            Side("Top", new Vector2(0f, 1f), Vector2.one, new Vector2(0f, FrameWidth));
            root.gameObject.SetActive(false);
        }

        void Side(string name, Vector2 low, Vector2 high, Vector2 size)
        {
            var line = PlusUi.Picture(name, frame, Vector2.one * 0.5f, Vector2.zero, size, null, Palette.Gold).rectTransform;
            (line.anchorMin, line.anchorMax, line.pivot) = (low, high, Vector2.one * 0.5f);
            (line.anchoredPosition, line.sizeDelta) = (Vector2.zero, size);
        }

        public string FieldHelp => cared ? "" : Planted ? "Tab을 눌러 비바리움을 펼치고\n달팽이를 눌러 돌보기를 해 보세요" : "Tab을 눌러 비바리움을 펼치고\n방금 모은 풀을 놓아 주세요";

        /// 비바리움 화면이 다 그려진 뒤에 부른다.
        public void Late(bool running)
        {
            bool open = running && !Done && !host.Jars.Bare && Game.VivariumOpen;
            root.gameObject.SetActive(open);
            if (!open)
            {
                if (wasOpen) Close();
                return;
            }
            if (!wasOpen) Open();
            if (snail == null || !Game.Vivarium.Residents.Contains(snail)) snail = Game.Vivarium.Residents.LastOrDefault();
            // 돌볼 달팽이를 모두 내보냈으면 더 할 것이 없다.
            if (snail == null) { cared = true; Say("작은 세계가 준비됐습니다", "Tab을 누르면 밖으로 나갑니다"); Point(null); return; }

            if (clock >= 0f) Walk(Time.deltaTime);
            if (Planted) Care();
            else if (clock < 0f) Plant();
            else Point(null);
            ShowMood(Time.deltaTime);
        }

        void Open()
        {
            wasOpen = true;
            bare = BareSoil();
            // 비바리움을 만드느라 풀을 다 썼어도 해 볼 수 있게 한 줌은 채워 준다.
            int lack = Handful - Game.Vivarium.Whole(Mat.Fiber);
            if (!cared && lack > 0) Game.Vivarium.Give(Mat.Fiber, lack);
            fiber = Game.Vivarium.Mats[(int)Mat.Fiber];
            // 처음 고른 도구가 흙이라, 풀을 직접 고르기 전에 흙을 붓지 않게 손을 비워 둔다.
            if (!Planted) Tank.Editor.Select(TankTool.Move);
        }

        void Close()
        {
            wasOpen = wasCaring = false;
            if (clock >= 0f) Settle();
            if (cared) Done = true;
        }

        void Say(string heading, string body)
        {
            title.text = heading;
            help.text = body;
        }

        // ---------- 1. 풀 놓기 ----------
        void Plant()
        {
            var editor = Tank.Editor;
            bool holding = editor.Tool == TankTool.Pour && editor.Material == Mat.Fiber;
            float now = Game.Vivarium.Mats[(int)Mat.Fiber];
            if (holding && now < fiber - 0.001f)
            {
                spread += fiber - now;
                dish = Middle(editor.ring);
            }
            fiber = now;
            if (editor.Focused != null) Say("풀 놓아 주기", "Esc를 누르면 전체 모습으로 돌아갑니다");
            else if (!holding) Say("풀 놓아 주기", "오른쪽 가방에서 풀을 고르세요");
            else Say("풀 놓아 주기", "표시된 빈 흙 위를 누른 채 문질러 풀을 뿌려 주세요");
            if (editor.Focused != null) Point(null);
            else if (!holding) Point(Panel.materialCells[(int)Mat.Fiber].button.transform as RectTransform);
            else Mark(bare);
            // 심긴 풀을 볼 틈을 준 다음 달팽이에게 다가간다.
            if (spread >= EnoughGrass && (sown += Time.deltaTime) >= SeeSeconds) Lead();
        }

        /// 풀이 심길 수 있는 빈 흙이 가장 넓은 자리. 이미 풀이 난 곳에는 심기지 않는다.
        Vector3 BareSoil()
        {
            var sim = Tank.Sim;
            bool Open(float x, float z) => Mathf.Abs(x) < Tank.Inner && Mathf.Abs(z) < Tank.Inner && sim.Sample(sim.grass, x, z) < 0.1f && sim.Sample(sim.top[TankSim.Soil], x, z) > 0.7f && sim.WaterDepth(x, z) < 0.05f;
            var best = Vector3.zero;
            float most = -1f;
            for (float x = -Tank.Inner; x <= Tank.Inner; x += 0.4f)
                for (float z = -Tank.Inner; z <= Tank.Inner; z += 0.4f)
                {
                    int free = 0;
                    for (int i = 0; i < 16; i++) if (Open(x + Mathf.Cos(i * 0.785f) * (i < 8 ? 0.45f : 0.9f), z + Mathf.Sin(i * 0.785f) * (i < 8 ? 0.45f : 0.9f))) free++;
                    // 넓이가 같으면 가운데에 가까운 쪽
                    float worth = free - new Vector2(x, z).magnitude * 0.4f;
                    if (worth <= most) continue;
                    most = worth;
                    best = new Vector3(x, 0f, z);
                }
            best.y = sim.Surface(best.x, best.z);
            return best;
        }

        /// 비바리움 안의 한 자리를 표시한다.
        void Mark(Vector3 spot)
        {
            bool on = PlusUi.Project(Game.view.GetComponent<Camera>(), root, Tank.transform.TransformPoint(spot), out var at);
            frame.gameObject.SetActive(on);
            frame.anchoredPosition = at;
            frame.sizeDelta = Vector2.one * (92f + Mathf.Sin(Time.unscaledTime * 5f) * 8f);
        }

        /// 붓 자국 고리의 가운데가 뿌린 자리다.
        static Vector3 Middle(LineRenderer ring)
        {
            var sum = Vector3.zero;
            for (int i = 0; i < ring.positionCount; i++) sum += ring.GetPosition(i);
            return sum / Mathf.Max(1, ring.positionCount);
        }

        // ---------- 2. 달팽이가 기어가 먹기 ----------
        void Lead()
        {
            clock = 0f;
            bites = 0;
            from = Tank.ViewOf(snail).localPosition;
            stop = Near(dish);
            walkSeconds = Mathf.Clamp(Flat(stop - from).magnitude / WalkPace, 0.6f, 3.5f);
            var record = Plus.Book.Of(snail);
            (moodFrom, foodFrom, shown) = (record.mood, record.food, record.mood);
            Tank.Editor.Focus(snail);
            Say($"{Korean.Subject(Plus.Book.NameOf(snail))} 풀을 찾았습니다", "작은 세계에 자리를 잡고 있습니다");
        }

        static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);

        /// 풀 바로 앞에서 달팽이가 설 수 있는 자리. 헤엄치는 달팽이는 가장 가까운 물가까지만 간다.
        Vector3 Near(Vector3 wish)
        {
            bool swims = snail.species.swims;
            var best = from;
            float nearest = float.MaxValue;
            for (float x = -Tank.Inner; x <= Tank.Inner; x += 0.3f)
                for (float z = -Tank.Inner; z <= Tank.Inner; z += 0.3f)
                {
                    float depth = Tank.Sim.WaterDepth(x, z), away = Flat(new Vector3(x, 0f, z) - wish).magnitude;
                    if (away < 0.7f || (swims ? depth < 0.4f : depth > 0.1f) || Tank.Sim.Sample(Tank.Sim.rock, x, z) > 0.25f) continue;
                    // 같은 거리면 지금 있는 쪽에서 다가간다.
                    float cost = away + Flat(new Vector3(x, 0f, z) - from).magnitude * 0.15f;
                    if (cost >= nearest) continue;
                    nearest = cost;
                    best = new Vector3(x, 0f, z);
                }
            return best;
        }

        void Walk(float dt)
        {
            var view = Tank.ViewOf(snail);
            // 기다리지 않고 바로 돌보기로 들어가면 먹은 것으로 친다.
            if (view == null || Caring) { Settle(); return; }
            clock += dt;
            float walk = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(LookSeconds, LookSeconds + walkSeconds, clock)), eating = (clock - LookSeconds - walkSeconds) / EatSeconds;
            // 높이와 꿈틀거림은 원래 움직임을 그대로 쓰고 자리와 방향만 정한다.
            var at = Vector3.Lerp(Flat(from), Flat(stop), walk);
            at.y = view.localPosition.y;
            view.localPosition = at;
            var way = Flat((walk < 0.98f ? stop : dish) - at);
            if (way.sqrMagnitude > 0.001f) view.localRotation = Quaternion.Slerp(view.localRotation, Quaternion.LookRotation(way), 1f - Mathf.Exp(-7f * dt));
            if (eating <= 0f) return;
            view.GetChild(0).localRotation *= Quaternion.Euler(Mathf.Abs(Mathf.Sin(Mathf.Clamp01(eating) * Mathf.PI * 3f)) * 14f, 0f, 0f);
            while (bites < 3 && eating * 3f > bites) Bite();
            if (eating >= 1.4f) Settle();
        }

        void Bite()
        {
            bites++;
            var record = Plus.Book.Of(snail);
            record.food = Mathf.Min(100f, foodFrom + FoodGain * bites / 3f);
            record.mood = Mathf.Min(100f, moodFrom + MoodGain * bites / 3f);
            Sfx.Play(Sound.Eat, 0.6f, 0f, 1f + bites * 0.08f);
            UiMotion.Punch(bar, 0.08f);
        }

        void Settle()
        {
            while (bites < 3) Bite();
            clock = -1f;
            Planted = true;
            Plus.Book.Touch();
        }

        void ShowMood(float dt)
        {
            board.alpha = Mathf.MoveTowards(board.alpha, clock >= LookSeconds || Planted && !Caring && !cared ? 1f : 0f, dt / 0.25f);
            if (clock < 0f && !Planted) return;
            shown = Mathf.MoveTowards(shown, Plus.Book.Of(snail).mood, 26f * dt);
            fill.rectTransform.sizeDelta = new Vector2(shown * 2.4f, 14f);
            value.text = $"{shown:0}%";
        }

        // ---------- 3. 돌보기 ----------
        void Care()
        {
            if (!Caring)
            {
                wasCaring = false;
                if (cared) { Say("작은 세계가 시작됐습니다", "Tab을 누르면 밖으로 나갑니다"); Point(null); return; }
                bool close = Tank.Editor.Focused != null;
                Say("돌보기", close ? "돌보기를 눌러 달팽이와 친해져 보세요" : "달팽이를 누르면 가까이 볼 수 있습니다");
                Point(close ? Panel.card.transform.Find("CareButton") as RectTransform : null);
                return;
            }
            // 여러 마리면 지금 돌보는 달팽이를 센다.
            if (Tank.Editor.Focused != null) snail = Tank.Editor.Focused;
            var record = Plus.Book.Of(snail);
            if (!wasCaring) { wasCaring = true; (love, careFood) = (record.love, record.food); }
            if (record.food > careFood + 1f) fed = true;
            else if (record.love > love + 0.001f) petted = true;
            // 배가 부르면 먹지 않으므로 쓰다듬기만 해도 된다.
            if (record.food >= 95f) fed = true;
            (love, careFood) = (record.love, record.food);
            cared |= petted && fed;
            if (cared) Say("잘 돌봐 주었습니다", "더 놀아 주어도 좋고, Esc를 누르면 돌아갑니다");
            else Say("돌보기", !petted ? "쓰다듬기를 누르거나 달팽이를 직접 문질러 보세요" : "이번에는 풀을 먹여 보세요");
            // 풀을 다 뿌렸으면 먹일 것이 없어 막히므로 하나를 채워 준다.
            if (!fed && Game.Vivarium.Whole(Mat.Fiber) < 1) Game.Vivarium.Give(Mat.Fiber, 1f);
            Point(careRoot.Find(cared ? "Exit" : !petted ? "쓰다듬기" : "풀 먹이기") as RectTransform);
        }

        /// 누를 곳에 테두리를 두른다.
        void Point(RectTransform target)
        {
            bool on = target != null && target.gameObject.activeInHierarchy;
            frame.gameObject.SetActive(on);
            if (!on) return;
            var corners = new Vector3[4];
            target.GetWorldCorners(corners);
            Vector2 low = root.InverseTransformPoint(corners[0]), high = root.InverseTransformPoint(corners[2]);
            float gap = FrameGap + Mathf.Sin(Time.unscaledTime * 5f) * 3f;
            frame.anchoredPosition = (low + high) * 0.5f - root.rect.center;
            frame.sizeDelta = high - low + Vector2.one * (gap * 2f);
        }
    }
}
