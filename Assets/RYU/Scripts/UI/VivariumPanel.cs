using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace TinyWorld
{
    public class VivariumPanel : MonoBehaviour
    {
        [Header("왼쪽: 달팽이")]
        public Text level;
        public Button closeButton;
        public RectTransform list;
        public CreatureRow rowPrefab;
        public GameObject emptyNote;
        public GameObject detail;
        public Text detailName;
        public Text detailInfo;
        public Button callButton;
        public Text callLabel;
        public Button breedButton;
        public Text breedLabel;
        public Button[] quickButtons;

        [Header("오른쪽: 가방")]
        public Button materialTab;
        public Button propTab;
        public GameObject materialPage;
        public GameObject propPage;
        public ItemCell[] materialCells;
        public ItemCell[] propCells;

        [Header("아래쪽: 도구 (옮기기, 회수, 파기, 빨아들이기, 고르기 순서)")]
        public Button[] toolButtons;
        public Button undoButton;
        public Text undoLabel;
        public Button smallerButton;
        public Button largerButton;
        public Text brushLabel;
        public Text hint;
        public Text stats;

        static readonly string[] HabitatNames = { "풀밭", "꽃", "젖은 땅", "나무", "물", "모래밭", "바위" };

        readonly Dictionary<CreatureInstance, CreatureRow> rows = new Dictionary<CreatureInstance, CreatureRow>();
        CreatureInstance selected;
        PropData[] bagProps;

        static GameManager Game => GameManager.Instance;
        static Vivarium Home => Game.Vivarium;
        static TankEditor Editor => Game.tank.Editor;

        void Awake()
        {
            closeButton.onClick.AddListener(Game.CloseVivarium);
            callButton.onClick.AddListener(Call);
            breedButton.onClick.AddListener(() => Home.StartBreeding(selected.species));
            for (int i = 0; i < quickButtons.Length; i++)
            {
                int slot = i;
                quickButtons[i].onClick.AddListener(() => Home.AssignQuick(slot, selected));
            }
            materialTab.onClick.AddListener(() => ShowTab(true));
            propTab.onClick.AddListener(() => ShowTab(false));
            for (int i = 0; i < toolButtons.Length; i++)
            {
                var tool = (TankTool)i;
                toolButtons[i].onClick.AddListener(() => Editor.Select(tool));
            }
            undoButton.onClick.AddListener(() => Editor.Undo());
            smallerButton.onClick.AddListener(() => Editor.SetBrush(Editor.Brush - 0.2f));
            largerButton.onClick.AddListener(() => Editor.SetBrush(Editor.Brush + 0.2f));
            BindBag();
            ShowTab(true);
        }

        void BindBag()
        {
            var props = Game.database.props;
            for (int i = 0; i < materialCells.Length; i++)
            {
                var mat = (Mat)i;
                var cell = materialCells[i];
                var prop = Array.Find(props, p => p.fromMaterial && p.material == mat);
                cell.chip.color = Materials.Color(mat);
                cell.title.text = Materials.Name(mat);
                cell.help.text = Materials.Help(mat);
                cell.button.onClick.AddListener(() => { if (prop != null) Editor.Select(prop); else Editor.Select(mat); });
            }
            bagProps = Array.FindAll(props, p => !p.fromMaterial);
            for (int i = 0; i < propCells.Length; i++)
            {
                propCells[i].gameObject.SetActive(i < bagProps.Length);
                if (i >= bagProps.Length) continue;
                var prop = bagProps[i];
                propCells[i].portrait.enabled = true;
                propCells[i].portrait.texture = Portraits.Of(prop.model);
                propCells[i].title.text = prop.displayName;
                propCells[i].help.text = $"{ElementChart.Name(prop.element)}의 땅" + (prop.bonus > 0f ? $"  +{prop.bonus * 100f:0}%" : "");
                propCells[i].button.onClick.AddListener(() => Editor.Select(prop));
            }
        }

        void ShowTab(bool materials)
        {
            materialPage.SetActive(materials);
            propPage.SetActive(!materials);
            Tint(materialTab, materials);
            Tint(propTab, !materials);
        }

        static void Tint(Button button, bool on) => button.image.color = Color.Lerp(Palette.Ink, on ? Palette.Gold : Palette.Magic, on ? 0.55f : 0.2f);

        void Call()
        {
            if (Home.Out == selected) { Game.RecallAlly(); return; }
            Game.Summon(selected);
            if (Home.Out == selected) Game.CloseVivarium();
        }

        void Update()
        {
            foreach (var creature in Home.Creatures)
            {
                if (rows.ContainsKey(creature)) continue;
                var c = creature;
                var row = rows[c] = Instantiate(rowPrefab, list);
                row.Bind(c, () => selected = c);
            }
            if (selected == null && Home.Creatures.Count > 0) selected = Home.Creatures[0];
            foreach (var row in rows) row.Value.Refresh(row.Key, Array.IndexOf(Home.Quick, row.Key), row.Key == selected, row.Key == Home.Out);

            level.text = $"Lv.{Home.Level + 1}   {Home.Creatures.Count}마리   " + (Home.ToNextLevel > 0 ? $"{Home.ToNextLevel}마리 더 모으면 커집니다" : "가장 큰 크기");
            emptyNote.SetActive(Home.Creatures.Count == 0);
            detail.SetActive(selected != null);
            if (selected != null) ShowDetail();
            ShowBag();
            ShowTools();
        }

        void ShowDetail()
        {
            var s = selected.species;
            float comfort = Home.Comfort(s), max = Home.MaxHpOf(selected);
            detailName.text = selected.Label;
            detailInfo.text = $"체력 {max * selected.HpRatio:0}/{max:0}   공격 {Home.AttackOf(selected):0}   잠재력 {selected.potential:0.00}\n"
                + $"{ElementChart.Name(s.element)} 속성   강화 +{(Home.BonusFor(s.element) - 1f) * 100f:0}%\n"
                + $"좋아하는 환경  {HabitatNames[(int)s.habitat]}   만족도 {comfort * 100f:0}%\n"
                + $"모으는 재료  {string.Join(", ", Array.ConvertAll(s.gathers, Materials.Name))}   속도 ×{1f + comfort:0.0}";
            callLabel.text = Home.Out == selected ? "불러들이기" : "꺼내기";
            callButton.interactable = !selected.Fainted;
            breedButton.interactable = Home.CanBreed(s);
            breedLabel.text = Home.Breeding == s ? $"알 {Mathf.CeilToInt(Home.BreedLeft)}초" : "번식";
            for (int i = 0; i < quickButtons.Length; i++) Tint(quickButtons[i], Home.Quick[i] == selected);
        }

        void ShowBag()
        {
            for (int i = 0; i < materialCells.Length; i++)
            {
                bool placing = Editor.Tool == TankTool.Place && Editor.Prop.fromMaterial && Editor.Prop.material == (Mat)i;
                materialCells[i].Refresh(Mathf.FloorToInt(Home.Mats[i] + 0.001f), placing || Editor.Tool == TankTool.Pour && Editor.Material == (Mat)i);
            }
            for (int i = 0; i < bagProps.Length; i++)
                propCells[i].Refresh(Home.CountOf(bagProps[i]), Editor.Tool == TankTool.Place && Editor.Prop == bagProps[i]);
        }

        void ShowTools()
        {
            for (int i = 0; i < toolButtons.Length; i++) Tint(toolButtons[i], (int)Editor.Tool == i);
            undoButton.interactable = Editor.UndoCount > 0;
            undoLabel.text = $"되돌리기 Z ({Editor.UndoCount})";
            brushLabel.text = $"붓 크기\n{Editor.Brush:0.0}";
            hint.text = Hint();
            var t = Home.Stats;
            stats.text = $"물 {t.water * 100f:0}%   풀밭 {t.grass * 100f:0}%   젖은 땅 {t.wet * 100f:0}%   모래밭 {t.sand * 100f:0}%   나무 {t.trees}   꽃 {t.flowers}   바위 {t.rocks}";
        }

        static string Hint()
        {
            switch (Editor.Tool)
            {
                case TankTool.Move: return "옮기기   놓은 환경물을 끌어서 옮깁니다";
                case TankTool.Collect: return "회수   환경물을 클릭하면 가방으로 돌아옵니다";
                case TankTool.Dig: return "파기   땅을 파서 흙, 모래, 돌을 되찾습니다";
                case TankTool.Suck: return "빨아들이기   물과 꿀을 되찾습니다";
                case TankTool.Smooth: return "고르기   울퉁불퉁한 땅을 부드럽게 폅니다";
                case TankTool.Pour: return $"{Materials.Name(Editor.Material)}   {Materials.Help(Editor.Material)} 누르고 있으면 계속 나옵니다";
            }
            var p = Editor.Prop;
            string trait = p.pumps ? "고인 물을 끌어올려 계속 흐르게 합니다" : p.growsDry ? "마른 땅에서도 자랍니다" : p.grows ? "젖은 땅에서 자랍니다" : p.floats ? "물에 뜹니다" : p.solids.Length > 0 ? "물길을 막습니다" : "";
            return $"{p.displayName} ×{Home.CountOf(p)}   클릭해서 놓습니다. {trait}";
        }
    }
}
