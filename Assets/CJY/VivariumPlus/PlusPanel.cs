using System;
using System.Collections.Generic;
using System.Linq;
using TinyWorld;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace VivariumPlus
{
    /// <summary>
    /// 비바리움 화면에 탭, 고른 것 다듬기, 교배 화면을 더한다.
    /// 새 글자와 버튼은 RYU의 UI 프리팹에 있는 것을 복제하므로 원본 모양을 바꾸면 함께 바뀐다.
    /// </summary>
    public class PlusPanel
    {
        class TextButton
        {
            public Button button;
            public Text label;
            public Image line;
            public void Mark(bool on) => line.color = on ? Palette.Gold : Palette.Cream.Alpha(0.25f);
        }

        static readonly string[] TabNames = { "땅과 물", "식물", "구조물", "분위기" };

        readonly PlusHost host;
        readonly GameUI ui;
        readonly VivariumPanel panel;
        readonly TextButton[] tabs = new TextButton[4];
        readonly List<TextButton> scenes = new List<TextButton>(), lamps = new List<TextButton>();
        readonly List<SnailCell> picks = new List<SnailCell>();
        readonly CreatureInstance[] parents = new CreatureInstance[2];
        readonly RectTransform materials, props, hidden, mood, adjust, breed;
        readonly Text empty, adjustName, genesText, score, pairText, forecastText, blockedText;
        readonly TextButton breedOpen, breedStart;
        PropData[] bagProps;
        int tab;

        static GameManager Game => GameManager.Instance;
        static Vivarium Home => Game.Vivarium;
        static TankEditor Basic => Game.tank.Editor;
        bool Breeding => breed.gameObject.activeSelf;

        public PlusPanel(PlusHost host, GameUI ui)
        {
            this.host = host;
            this.ui = ui;
            panel = ui.vivarium;
            var root = (RectTransform)panel.transform;
            var bag = (RectTransform)panel.bag.transform;
            materials = (RectTransform)panel.materialCells[0].transform.parent;
            props = (RectTransform)panel.propCells[0].transform.parent;
            materials.anchoredPosition += Vector2.down * 26f;
            props.anchoredPosition = materials.anchoredPosition;

            hidden = Group("Hidden", root, Vector2.zero, Vector2.zero, Vector2.zero);
            hidden.gameObject.SetActive(false);

            // 원래 번식 버튼은 VivariumPanel이 매 프레임 켜고 끈다. 보이지 않는 복제본을 대신 쥐여 준다.
            var place = (RectTransform)panel.breedButton.transform;
            breedOpen = MakeButton(panel.breedButton.transform.parent, "교배", new Vector2(0f, 1f), place.anchoredPosition, place.sizeDelta, ToggleBreed);
            panel.breedButton.transform.SetParent(hidden, false);

            for (int i = 0; i < tabs.Length; i++)
            {
                int index = i;
                tabs[i] = MakeButton(bag, TabNames[i], Vector2.one, new Vector2(-(tabs.Length - 1 - i) * 98f, 24f), new Vector2(92f, 38f), () => ShowTab(index), 20);
            }
            empty = MakeText("Empty", bag, "아직 없습니다. 밖에서 담아 오세요", 20, TextAnchor.UpperRight, Vector2.one, new Vector2(0f, -40f), new Vector2(368f, 40f));

            mood = Group("Mood", bag, Vector2.one, new Vector2(0f, -36f), new Vector2(368f, 520f));
            MakeText("Scenes", mood, "배경", 22, TextAnchor.UpperLeft, new Vector2(0f, 1f), Vector2.zero, new Vector2(170f, 32f));
            MakeText("Lamps", mood, "조명", 22, TextAnchor.UpperLeft, new Vector2(0f, 1f), new Vector2(200f, 0f), new Vector2(150f, 32f));
            for (int i = 0; i < Mood.SceneCount; i++)
            {
                int index = i;
                scenes.Add(MakeButton(mood, Mood.SceneName(i), new Vector2(0f, 1f), new Vector2(0f, -44f - i * 54f), new Vector2(150f, 42f), () => host.Mood.Choose(index)));
            }
            for (int i = 0; i < Mood.LampCount; i++)
            {
                int index = i;
                lamps.Add(MakeButton(mood, Mood.LampName(i), new Vector2(0f, 1f), new Vector2(200f, -44f - i * 54f), new Vector2(110f, 42f), () => host.Mood.ChooseLamp(index)));
            }

            adjust = Group("Adjust", (RectTransform)panel.tools.transform, new Vector2(0.5f, 1f), new Vector2(0f, 96f), new Vector2(900f, 84f));
            adjustName = MakeText("Name", adjust, "", 22, TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), Vector2.zero, new Vector2(900f, 32f));
            var actions = new (string, Action)[]
            {
                ("돌리기 E", () => host.Editor.Turn(15f)), ("작게", () => host.Editor.Resize(0.9f)), ("크게", () => host.Editor.Resize(1.1f)),
                ("묻기 G", () => host.Editor.Lift(-0.1f)), ("올리기 T", () => host.Editor.Lift(0.1f)),
                ("하나 더 V", () => host.Editor.DuplicateSelected()), ("회수 X", () => host.Editor.CollectSelected())
            };
            for (int i = 0; i < actions.Length; i++)
            {
                var action = actions[i].Item2;
                MakeButton(adjust, actions[i].Item1, new Vector2(0.5f, 1f), new Vector2((i - 3) * 122f, -36f), new Vector2(112f, 42f), () => action(), 20);
            }
            var help = panel.tools.transform.Find("KeyHelp");
            if (help != null && help.TryGetComponent(out Text keys)) keys.text = "우클릭 끌기 시점      휠 확대      Shift+휠 크기      Q E 돌리기      T G 높이      V 하나 더      X 회수";

            genesText = MakeText("Genes", panel.detail.transform.parent, "", 20, TextAnchor.UpperLeft, new Vector2(0f, 1f), new Vector2(16f, -472f), new Vector2(380f, 130f));
            score = MakeText("Score", root, "", 20, TextAnchor.UpperCenter, new Vector2(0.5f, 1f), new Vector2(0f, -26f), new Vector2(900f, 64f));

            var box = (RectTransform)panel.box.transform;
            breed = Group("Breed", root, box.anchorMin, box.anchoredPosition, box.sizeDelta);
            breed.pivot = box.pivot;
            breed.anchoredPosition = box.anchoredPosition;
            MakeText("Title", breed, "교배할 두 마리를 고르세요", 24, TextAnchor.UpperLeft, new Vector2(0f, 1f), new Vector2(8f, 0f), new Vector2(604f, 40f));
            for (int i = 0; i < Vivarium.Capacity; i++)
            {
                int index = i;
                var cell = Object.Instantiate(panel.residents[0], breed);
                Place((RectTransform)cell.transform, new Vector2(0f, 1f), new Vector2(i * 101f, -46f), ((RectTransform)cell.transform).sizeDelta);
                cell.transform.localScale = Vector3.one;
                cell.button.onClick.AddListener(() => Pick(Home.Slots[index]));
                picks.Add(cell);
            }
            pairText = MakeText("Pair", breed, "", 28, TextAnchor.UpperLeft, new Vector2(0f, 1f), new Vector2(8f, -180f), new Vector2(604f, 44f));
            forecastText = MakeText("Forecast", breed, "", 21, TextAnchor.UpperLeft, new Vector2(0f, 1f), new Vector2(8f, -232f), new Vector2(604f, 330f));
            forecastText.lineSpacing = 1.3f;
            breedStart = MakeButton(breed, "알 낳기", new Vector2(0f, 1f), new Vector2(8f, -580f), new Vector2(150f, 48f), StartBreeding, 26);
            blockedText = MakeText("Blocked", breed, "", 21, TextAnchor.MiddleLeft, new Vector2(0f, 1f), new Vector2(180f, -580f), new Vector2(430f, 48f));
            breed.gameObject.SetActive(false);
        }

        static void Place(RectTransform t, Vector2 anchor, Vector2 position, Vector2 size)
        {
            t.anchorMin = t.anchorMax = t.pivot = anchor;
            t.anchoredPosition = position;
            t.sizeDelta = size;
        }

        static RectTransform Group(string name, Transform parent, Vector2 anchor, Vector2 position, Vector2 size)
        {
            var t = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            t.gameObject.layer = parent.gameObject.layer;
            t.SetParent(parent, false);
            Place(t, anchor, position, size);
            return t;
        }

        Text MakeText(string name, Transform parent, string content, int size, TextAnchor align, Vector2 anchor, Vector2 position, Vector2 area)
        {
            var text = Object.Instantiate(panel.detailInfo, parent);
            text.name = name;
            text.text = content;
            text.fontSize = size;
            text.alignment = align;
            text.raycastTarget = false;
            text.supportRichText = true;
            Place(text.rectTransform, anchor, position, area);
            return text;
        }

        TextButton MakeButton(Transform parent, string label, Vector2 anchor, Vector2 position, Vector2 size, Action click, int fontSize = 22)
        {
            var button = Object.Instantiate(panel.storeButton, parent);
            button.name = label;
            var made = new TextButton { button = button, label = button.GetComponentInChildren<Text>(true), line = button.transform.Find("Line").GetComponent<Image>() };
            made.label.text = label;
            made.label.fontSize = fontSize;
            Place((RectTransform)button.transform, anchor, position, size);
            made.line.rectTransform.sizeDelta = new Vector2(size.x - 16f, 2f);
            button.onClick.AddListener(() => click());
            return made;
        }

        public void Opened()
        {
            bagProps ??= Array.FindAll(Game.database.props, p => !p.fromMaterial);
            breed.gameObject.SetActive(false);
            ShowTab(tab);
        }

        void ShowTab(int index)
        {
            tab = index;
            var group = (DecorGroup)index;
            materials.gameObject.SetActive(group == DecorGroup.Ground);
            mood.gameObject.SetActive(group == DecorGroup.Mood);
            // VivariumPanel이 개수에 따라 칸을 켜고 끄므로, 다른 탭의 칸은 꺼진 부모 아래로 옮겨 둔다.
            for (int i = 0; i < panel.propCells.Length; i++)
            {
                bool here = i < bagProps.Length && Decor.GroupOf(bagProps[i]) == group;
                panel.propCells[i].transform.SetParent(here ? props : hidden, false);
                panel.propCells[i].transform.SetAsLastSibling();
            }
        }

        void ToggleBreed()
        {
            if (Breeding) { CloseBreed(true); return; }
            parents[0] = SelectedResident;
            parents[1] = parents[0] == null ? null : Home.Residents.FirstOrDefault(c => host.Blocked(parents[0], c) == null);
            panel.box.SetActive(false);
            panel.bag.SetActive(false);
            panel.tools.SetActive(false);
            breed.gameObject.SetActive(true);
        }

        void CloseBreed(bool showBag)
        {
            breed.gameObject.SetActive(false);
            panel.bag.SetActive(showBag);
            panel.tools.SetActive(showBag);
        }

        CreatureInstance SelectedResident
        {
            get
            {
                int i = Array.FindIndex(panel.residents, r => r.mark.enabled);
                return i < 0 ? null : Home.Slots[i];
            }
        }

        void Pick(CreatureInstance creature)
        {
            if (creature == null) return;
            if (parents[0] == creature) { parents[0] = parents[1]; parents[1] = null; }
            else if (parents[1] == creature) parents[1] = null;
            else if (parents[0] == null) parents[0] = creature;
            else parents[1] = creature;
        }

        void StartBreeding()
        {
            if (host.Breed(parents[0], parents[1])) CloseBreed(true);
        }

        public void Update()
        {
            if (Breeding && panel.box.activeSelf) CloseBreed(false);
            host.Editor.Locked = Breeding || panel.box.activeSelf;
        }

        public void LateUpdate()
        {
            for (int i = 0; i < ui.slots.Length; i++) Tint(ui.slots[i].portrait, Home.Slots[i]);
            if (!Game.VivariumOpen) return;
            for (int i = 0; i < panel.residents.Length; i++) Tint(panel.residents[i].portrait, Home.Slots[i]);

            for (int i = 0; i < tabs.Length; i++) tabs[i].Mark(i == tab);
            for (int i = 0; i < scenes.Count; i++) scenes[i].Mark(i == host.Mood.SceneIndex);
            for (int i = 0; i < lamps.Count; i++) lamps[i].Mark(i == host.Mood.LampIndex);
            bool propTab = tab == (int)DecorGroup.Plants || tab == (int)DecorGroup.Structures;
            empty.enabled = propTab && !bagProps.Any(p => (int)Decor.GroupOf(p) == tab && Home.CountOf(p) > 0);

            var selected = host.Editor.Selected;
            adjust.gameObject.SetActive(selected != null);
            if (selected != null)
            {
                float lift = (selected as DecorProp)?.lift ?? 0f;
                adjustName.text = $"{selected.data.displayName}   크기 {selected.scale * 100f:0}%" + (lift != 0f ? $"   높이 {lift:+0.0;-0.0}" : "");
            }
            ShowScore();
            ShowGenes(SelectedResident);
            breedOpen.label.text = host.HasEgg ? $"알 {Mathf.CeilToInt(host.EggLeft)}초" : Breeding ? "닫기" : "교배";
            breedOpen.Mark(Breeding);
            if (Breeding) ShowBreeding();
        }

        void Tint(RawImage portrait, CreatureInstance creature)
        {
            if (creature != null && !creature.Fainted) portrait.color = host.GenesOf(creature).tint;
        }

        void ShowScore()
        {
            var s = Decor.Score(Home);
            string next = s.kinds < Decor.KindsGoal ? "자연물 종류를 늘려 보세요"
                : s.comfort < 1f ? "달팽이가 좋아하는 환경을 늘려 보세요"
                : s.green < Decor.GreenGoal ? "풀과 물을 늘려 보세요" : "더할 나위 없습니다";
            score.text = $"작은 세계 {s.Total * 100f:0}점\n<size=17>자연물 {Mathf.Min(s.kinds, Decor.KindsGoal)}/{Decor.KindsGoal}종     풀과 물 {s.green * 100f:0}%     달팽이 만족 {s.comfort * 100f:0}%     {next}</size>";
        }

        void ShowGenes(CreatureInstance c)
        {
            genesText.enabled = c != null;
            if (c == null) return;
            var g = host.GenesOf(c);
            string traits = g.traits == Trait.None ? "특성 없음" : string.Join("\n", Traits.In(g.traits).Select(t => $"{Traits.Name(t)}   <size=17>{Traits.Help(t)}</size>"));
            genesText.text = $"만족 {Home.Comfort(c.species) * 100f:0}%   잠재력 {Vivarium.PotentialText(c.potential)}\n{traits}" + (g.rest > 0f ? $"\n쉬는 중 {Mathf.CeilToInt(g.rest)}초" : "");
        }

        void ShowBreeding()
        {
            for (int i = 0; i < parents.Length; i++)
                if (parents[i] != null && !Home.Residents.Contains(parents[i])) parents[i] = null;
            for (int i = 0; i < picks.Count; i++)
            {
                var c = Home.Slots[i];
                picks[i].Refresh(c, c != null && parents.Contains(c));
                Tint(picks[i].portrait, c);
                bool fits = c == null || parents[0] == null || c == parents[0] || c.species.element == parents[0].species.element || Home.Mix(c.species, parents[0].species) != null;
                if (!fits) picks[i].portrait.color = picks[i].portrait.color.Alpha(0.35f);
            }
            CreatureInstance a = parents[0], b = parents[1];
            pairText.text = a == null ? "" : b == null ? a.species.displayName : $"{a.species.displayName}  x  {b.species.displayName}";
            string blocked = host.Blocked(a, b);
            breedStart.button.interactable = blocked == null;
            blockedText.text = blocked ?? "";
            bool pair = a != null && b != null && (a.species.element == b.species.element || Home.Mix(a.species, b.species) != null);
            forecastText.text = pair ? Describe(host.Predict(a, b)) : "같은 속성끼리 또는 도감에 등록된 조합으로 교배할 수 있습니다.";
        }

        static string Describe(Forecast f)
        {
            string kind = f.species.Length == 1 ? $"{f.species[0].displayName}" : $"{f.species[0].displayName} 50%, {f.species[1].displayName} 50%";
            string traits = f.possible == Trait.None ? "없음" : string.Join(", ", Traits.In(f.possible).Select(t =>
                $"{Traits.Name(t)} {((f.shared & t) != 0 ? VivariumPlus.Breeding.InheritBoth : VivariumPlus.Breeding.InheritOne) * 100f:0}%"));
            return $"태어날 종   {kind}\n잠재력   {Vivarium.PotentialText(f.potentialMin)} ~ {Vivarium.PotentialText(f.potentialMax)}\n물려받을 특성   {traits}\n돌연변이 {f.mutation * 100f:0}%     저절로 빛남 {f.shiny * 100f:0}%\n부화   {f.seconds:0}초\n환경   {f.quality * 100f:0}%   <size=18>높을수록 강하고 빨리 태어납니다</size>";
        }
    }
}
