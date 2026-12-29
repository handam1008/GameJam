using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace TinyWorld
{
    public class VivariumPanel : MonoBehaviour
    {
        public Button closeButton;

        [Header("왼쪽: 비바리움에 사는 달팽이")]
        public SnailCell[] residents;
        public GameObject detail;
        public Text detailName;
        public Text detailInfo;
        public Button callButton;
        public Text callLabel;
        public Button breedButton;
        public Text breedLabel;
        public Button storeButton;
        [Tooltip("익어 가는 알")] public SnailCell[] eggs;

        [Header("번식")]
        public GameObject breed;
        public SnailCell[] parents;
        public Text forecast;
        public Button layButton;

        [Header("꾸미기 점수와 분위기")]
        public Text score;
        public HoverTip scoreTip;
        public Button backdropButton;
        public HoverTip backdropTip;
        public Button lampButton;
        public HoverTip lampTip;

        [Header("달팽이를 가까이 볼 때")]
        public GameObject card;
        public Text cardName;
        public UiBar cardExp;
        public Text cardInfo;
        public Text cardStory;

        [Header("보관함")]
        public Button boxButton;
        public Text boxLabel;
        public GameObject box;
        public RectTransform boxGrid;
        public SnailCell boxCell;
        public Text boxInfo;

        [Header("오른쪽: 재료와 환경물")]
        public GameObject bag;
        public ItemCell[] materialCells;
        public ItemCell[] propCells;

        [Header("아래쪽: 도구 (옮기기, 회수, 파기, 빨아들이기, 고르기 순서)")]
        public GameObject tools;
        public Button[] toolButtons;
        public Image[] toolMarks;
        public Button undoButton;

        static readonly string[] Habitats = { "풀밭이", "꽃이", "젖은 땅이", "나무가", "물이", "모래밭이", "바위가" };

        readonly Dictionary<CreatureInstance, SnailCell> stored = new Dictionary<CreatureInstance, SnailCell>();
        readonly CreatureInstance[] pair = new CreatureInstance[2];
        int slot;
        CreatureInstance pointed;
        PropData[] bagProps;

        static GameManager Game => GameManager.Instance;
        static Vivarium Home => Game.Vivarium;
        static TankEditor Editor => Game.tank.Editor;
        CreatureInstance Selected => Home.Slots[slot];

        void Awake()
        {
            closeButton.onClick.AddListener(Game.CloseVivarium);
            for (int i = 0; i < residents.Length; i++)
            {
                int index = i;
                residents[i].button.onClick.AddListener(() => Choose(index));
            }
            callButton.onClick.AddListener(Call);
            breedButton.onClick.AddListener(() => ShowBreed(!breed.activeSelf));
            layButton.onClick.AddListener(Lay);
            for (int i = 0; i < parents.Length; i++)
            {
                int index = i;
                parents[i].button.onClick.AddListener(() => pair[index] = null);
            }
            backdropButton.onClick.AddListener(() => { Game.tank.Mood.NextScene(); ShowMood(backdropTip); });
            lampButton.onClick.AddListener(() => { Game.tank.Mood.NextLamp(); ShowMood(lampTip); });
            storeButton.onClick.AddListener(Store);
            boxButton.onClick.AddListener(() => ShowBox(!box.activeSelf));
            for (int i = 0; i < toolButtons.Length; i++)
            {
                var tool = (TankTool)i;
                toolButtons[i].onClick.AddListener(() => Editor.Select(tool));
            }
            undoButton.onClick.AddListener(() => Editor.Undo());
            BindBag();
        }

        void OnEnable()
        {
            ShowBox(false);
            bool mood = Game.tank.Mood != null;
            backdropButton.gameObject.SetActive(mood);
            lampButton.gameObject.SetActive(mood);
            if (mood) ShowMood(null);
            if (Selected == null) slot = Mathf.Max(0, Array.FindIndex(Home.Slots, c => c != null));
        }

        void BindBag()
        {
            var props = Game.database.props;
            for (int i = 0; i < materialCells.Length; i++)
            {
                var mat = (Mat)i;
                var prop = Array.Find(props, p => p.fromMaterial && p.material == mat);
                materialCells[i].label.text = Materials.Name(mat);
                materialCells[i].tip.title = Materials.Name(mat);
                materialCells[i].tip.body = Materials.Help(mat);
                materialCells[i].button.onClick.AddListener(() => { if (prop != null) Editor.Select(prop); else Editor.Select(mat); });
            }
            bagProps = Array.FindAll(props, p => !p.fromMaterial);
            AddCells();
            for (int i = 0; i < bagProps.Length; i++)
            {
                var prop = bagProps[i];
                propCells[i].portrait.texture = Portraits.Of(prop.model);
                propCells[i].tip.title = prop.displayName;
                propCells[i].tip.body = Describe(prop);
                propCells[i].button.onClick.AddListener(() => Editor.Select(prop));
            }
        }

        // 마을에서 파는 장식까지 담을 만큼 칸을 늘린다
        void AddCells()
        {
            var cells = new List<ItemCell>(propCells);
            while (cells.Count < bagProps.Length)
            {
                var cell = Instantiate(propCells[0], propCells[0].transform.parent);
                cell.name = "Prop" + (cells.Count + 1);
                cells.Add(cell);
            }
            propCells = cells.ToArray();
        }

        void Choose(int index)
        {
            bool again = slot == index;
            slot = index;
            if (breed.activeSelf) { Pair(Selected); return; }
            if (Selected != null && (again || Editor.Focused != null)) Editor.Focus(Selected);
        }

        void ShowMood(HoverTip pointed)
        {
            backdropTip.body = Game.tank.Mood.SceneName;
            lampTip.body = Game.tank.Mood.LampName;
            if (pointed != null) pointed.OnPointerEnter(null);
        }

        void ShowBreed(bool open)
        {
            ShowBox(false);
            breed.SetActive(open);
            if (!open) return;
            pair[0] = Selected;
            pair[1] = Home.Residents.FirstOrDefault(c => Home.Blocked(Selected, c) == null);
        }

        void Pair(CreatureInstance c)
        {
            if (c == null) return;
            int held = Array.IndexOf(pair, c);
            if (held >= 0) pair[held] = null;
            else pair[pair[0] == null ? 0 : 1] = c;
        }

        void Lay()
        {
            if (!Home.Breed(pair[0], pair[1])) return;
            foreach (var c in pair) Fx.Burst(Game.tank.ViewOf(c).position + Vector3.up * 0.8f, Color.Lerp(Palette.Danger, Palette.Cream, 0.45f), 8, 2f);
            Game.tank.Sync();
            Sfx.Play(Sound.Birth, 0.5f, 0f, 1.4f);
            ShowBreed(false);
        }

        void ShowBox(bool open)
        {
            breed.SetActive(false);
            box.SetActive(open);
            pointed = null;
        }

        void Call()
        {
            if (Home.Out == Selected) { Game.RecallAlly(); return; }
            Game.Summon(Selected);
            if (Home.Out == Selected) Game.CloseVivarium();
        }

        void Store()
        {
            if (Home.Out == Selected) Game.RecallAlly();
            Home.Store(slot);
            Game.tank.Sync();
        }

        void Withdraw(CreatureInstance creature)
        {
            int free = Array.IndexOf(Home.Slots, null);
            if (free >= 0) slot = free;
            else if (Home.Out == Selected) Game.RecallAlly();
            Home.Withdraw(creature, slot);
            pointed = null;
            Game.tank.Sync();
        }

        void Update()
        {
            for (int i = 0; i < residents.Length; i++) residents[i].Refresh(Home.Slots[i], i == slot);
            for (int i = 0; i < eggs.Length; i++) eggs[i].ShowEgg(i < Home.Eggs.Count ? Home.Eggs[i] : null, Portraits.Of(Game.database.egg));
            var close = Editor.Focused;
            card.SetActive(close != null);
            boxButton.gameObject.SetActive(close == null);
            score.gameObject.SetActive(close == null);
            if (close != null) breed.SetActive(false);
            bag.SetActive(close == null && !box.activeSelf && !breed.activeSelf);
            tools.SetActive(close == null && !box.activeSelf);
            detail.SetActive(close == null && Selected != null);
            if (close != null)
            {
                slot = Array.IndexOf(Home.Slots, close);
                ShowCard(close);
                return;
            }
            if (Selected != null) ShowDetail();
            boxLabel.text = box.activeSelf ? "보관함 닫기" : $"보관함 {Home.Box.Count}";
            if (box.activeSelf) { ShowStored(); return; }
            if (breed.activeSelf) ShowForecast();
            ShowBag();
            ShowTools();
            ShowScore();
        }

        void ShowForecast()
        {
            for (int i = 0; i < pair.Length; i++)
            {
                if (pair[i] != null && !Home.Residents.Contains(pair[i])) pair[i] = null;
                parents[i].Refresh(pair[i], false);
            }
            string blocked = Home.Blocked(pair[0], pair[1]);
            layButton.interactable = blocked == null;
            forecast.text = blocked;
            if (blocked != null) return;
            var f = Home.Predict(pair[0], pair[1]);
            forecast.text = $"{f.seconds:0}초 뒤에 {(f.mix != null ? f.mix.displayName + " " : "")}태어남\n잠재력 {Vivarium.PotentialText(f.potentialMin)} ~ {Vivarium.PotentialText(f.potentialMax)}\n{Traits.List(f.possible)}".TrimEnd();
        }

        void ShowScore()
        {
            var s = Decor.Score(Home);
            score.text = $"작은 세계 {s.Total * 100f:0}점";
            scoreTip.body = $"높을수록 좋은 알이 나옵니다\n환경물 {s.kinds}/{Decor.KindsGoal}가지   풀과 물 {s.green * 100f:0}/{Decor.GreenGoal * 100f:0}%   달팽이 만족 {s.comfort * 100f:0}%";
        }

        public static string Lack(SpeciesData s) => Home.Comfort(s) >= 1f ? null : $"{Habitats[(int)s.habitat]} 더 필요합니다";

        static string Numbers(CreatureInstance c) => $"체력 {Home.MaxHpOf(c) * c.HpRatio:0}/{Home.MaxHpOf(c):0}   공격 {Home.AttackOf(c):0}";

        void ShowDetail()
        {
            var species = Selected.species;
            detailName.text = Selected.Label;
            detailName.color = Color.Lerp(ElementChart.Color(species.element), Palette.Cream, 0.6f);
            detailInfo.text = $"{Numbers(Selected)}\n{Habitats[(int)species.habitat]} {(Home.Comfort(species) >= 1f ? "충분합니다" : "더 필요합니다")}\n{Traits.List(Selected.traits)}";
            callLabel.text = Home.Out == Selected ? "불러들이기" : "꺼내기";
            callButton.interactable = !Selected.Fainted;
            breedButton.gameObject.SetActive(breed.activeSelf || Home.Residents.Any(c => c != Selected && (c.species.element == species.element || Home.Mix(c.species, species) != null)));
            breedLabel.text = breed.activeSelf ? "닫기" : "번식";
        }

        void ShowCard(CreatureInstance c)
        {
            var species = c.species;
            cardName.text = c.Label;
            cardName.color = Color.Lerp(ElementChart.Color(species.element), Palette.Cream, 0.6f);
            cardExp.Set(c.growth.Ratio);
            cardInfo.text = $"{$"체력 {Home.MaxHpOf(c) * c.HpRatio:0}/{Home.MaxHpOf(c):0}".Paint(Palette.Heal)}   {$"공격 {Home.AttackOf(c):0}".Paint(Palette.Danger)}\n{$"잠재력 {Vivarium.PotentialText(c.potential)}".Paint(Palette.Gold)}\n{"수집".Paint(Palette.Muted)} {string.Join(", ", species.gathers.Select(Materials.Name))}\n{Traits.List(c.traits)}".TrimEnd();
            cardStory.text = species.story;
        }

        void ShowStored()
        {
            foreach (var gone in stored.Keys.Where(c => !Home.Box.Contains(c)).ToList())
            {
                Destroy(stored[gone].gameObject);
                stored.Remove(gone);
            }
            foreach (var creature in Home.Box)
            {
                if (!stored.TryGetValue(creature, out var cell))
                {
                    var c = creature;
                    cell = stored[c] = Instantiate(boxCell, boxGrid);
                    cell.button.onClick.AddListener(() => Withdraw(c));
                    cell.hovered = () => pointed = c;
                }
                cell.Refresh(creature, creature == pointed);
            }
            boxInfo.text = pointed != null ? $"{pointed.Label}   {Numbers(pointed)}"
                : Home.Box.Count == 0 ? "비바리움이 가득 차면 여기로 옵니다" : "누르면 비바리움으로 옮깁니다";
        }

        void ShowBag()
        {
            for (int i = 0; i < materialCells.Length; i++)
            {
                bool placing = Editor.Tool == TankTool.Place && Editor.Prop.fromMaterial && Editor.Prop.material == (Mat)i;
                materialCells[i].Refresh(Mathf.FloorToInt(Home.Mats[i] + 0.001f), placing || Editor.Tool == TankTool.Pour && Editor.Material == (Mat)i);
            }
            for (int i = 0; i < propCells.Length; i++)
            {
                int have = i < bagProps.Length ? Home.CountOf(bagProps[i]) : 0;
                propCells[i].gameObject.SetActive(have > 0);
                if (have > 0) propCells[i].Refresh(have, Editor.Tool == TankTool.Place && Editor.Prop == bagProps[i]);
            }
        }

        void ShowTools()
        {
            for (int i = 0; i < toolMarks.Length; i++) toolMarks[i].enabled = (int)Editor.Tool == i;
            undoButton.interactable = Editor.UndoCount > 0;
        }

        static string Describe(PropData p) =>
            p.pumps ? "고인 물을 계속 흐르게 합니다" : p.growsDry ? "마른 땅에서도 자랍니다" : p.grows ? "젖은 땅에서 자랍니다" : p.floats ? "물에 뜹니다" : p.solids.Length > 0 ? "물길을 막습니다" : "";
    }
}
