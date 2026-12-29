using System.Collections;
using DG.Tweening;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using Curve = DG.Tweening.Ease;

namespace TinyWorld
{
    [DefaultExecutionOrder(-90)]
    public class GameUI : MonoBehaviour
    {
        public static GameUI Instance { get; private set; }
        public static Font Font => Instance.font;

        public Font font;

        [Header("전체")]
        public Image hurt;
        public Image fade;
        public GameObject hud;

        [Header("HUD")]
        public Text objective;
        [Tooltip("할 일 아래에 붙는 방법과 진행도")] public Text objectiveNote;
        public Text controlHint;
        bool learnedMovement;
        float allyHintLeft;
        Creature previousAlly;

        // 매 프레임 같은 글을 새로 만들지 않도록, 값이 바뀔 때만 글을 다시 만든다.
        int shownLevel = -1, shownNets = -1, shownStrongNets = -1, shownCakes = -1, shownMeters = -1, shownChance = -1, shownGold = -1;
        string chanceLine = "";
        Combatant labelFor;
        string labelSource, labelText;
        Element labelElement;
        public Text playerLevel;
        public UiBar playerBar;
        public UiBar expBar;
        [Tooltip("물에 들어가면 뜨는 산소")] public UiBar airBar;
        public UiBar targetBar;
        public UiBar bossBar;
        public UiBar shieldBar;
        public SlotView[] slots;
        public Image crosshair;
        public RectTransform marker;
        public Text markerText;
        [Tooltip("그물과 꿀떡 개수")] public Text supplies;
        public Text gold;
        [Tooltip("열기, 독 같은 위험")] public Text danger;

        [Header("레벨업")]
        public CanvasGroup levelUp;
        public Text levelUpTitle;
        public Text levelUpGain;

        [Header("펼치는 화면")]
        public GameObject mapPage;
        public GameObject dexPage;
        public GameObject craftPage;
        public GameObject pausePage;
        public GameObject achievementPage;
        public TalkPanel talk;
        public RacePanel race;
        public Button[] closeButtons;

        [Header("알림")]
        public Text prompt;
        public CanvasGroup toastGroup;
        public Text toast;
        public CanvasGroup bannerGroup;
        public Text bannerTitle;
        public Text bannerSub;

        [Header("잡은 달팽이")]
        public CanvasGroup captureCard;
        public RawImage capturePortrait;
        public Text captureName;
        public Text captureNote;

        [Header("업적")]
        public AchievementCard achievementCard;

        [Header("타이틀")]
        public CanvasGroup title;
        public RectTransform titleLogo;
        public Button startButton;
        public Text startLabel;
        [Tooltip("저장을 지우고 처음부터")] public Button resetButton;
        public Button settingsButton;
        public GameObject settingsPage;

        [Header("비바리움")]
        public VivariumPanel vivarium;

        [Header("엔딩")]
        public RectTransform ending;
        public Text endingSummary;
        public Button continueButton;

        const float LowHp = 0.35f;
        static readonly int LowId = Shader.PropertyToID("_Low"), HitId = Shader.PropertyToID("_Hit"), BeatId = Shader.PropertyToID("_Beat"), ClockId = Shader.PropertyToID("_Clock");

        Sequence bannerShow, captureShow, levelUpShow, toastShow;
        Material dangerSkin;
        Vector2 endingHome, crosshairSize, toastHome, captureHome, gainHome, subHome;
        float hurtAmount, low, beat;
        bool aiming;

        void Awake()
        {
            Instance = this;
            endingHome = ending.anchoredPosition;
            toastHome = ((RectTransform)toastGroup.transform).anchoredPosition;
            captureHome = ((RectTransform)captureCard.transform).anchoredPosition;
            gainHome = levelUpGain.rectTransform.anchoredPosition;
            subHome = bannerSub.rectTransform.anchoredPosition;
            hurt.material = dangerSkin = new Material(hurt.material);
            toastGroup.alpha = 0f;
            crosshairSize = crosshair.rectTransform.sizeDelta;

            title.gameObject.SetActive(true);
            settingsPage.SetActive(false);
            hud.SetActive(false);
            vivarium.gameObject.SetActive(false);
            ending.gameObject.SetActive(false);
            captureCard.gameObject.SetActive(false);
            levelUp.gameObject.SetActive(false);
            ShowPage(Page.None);
            bannerGroup.alpha = 0f;
            fade.color = Color.clear;

            if (GameManager.Instance.HasSave) startLabel.text = "이어하기";
            resetButton.gameObject.SetActive(GameManager.Instance.HasSave);
            startButton.onClick.AddListener(() => GameManager.Instance.StartGame());
            resetButton.onClick.AddListener(() => GameManager.Instance.Restart());
            settingsButton.onClick.AddListener(() => ShowSettings(true));
            foreach (var button in closeButtons) button.onClick.AddListener(() => GameManager.Instance.ClosePage());
            continueButton.onClick.AddListener(() => GameManager.Instance.ContinueGame());

            UiMotion.Pop(titleLogo, 0.5f);
            UiMotion.Pop(startButton.transform, 0f, 0.35f);
            UiMotion.Pop(settingsButton.transform, 0f, 0.4f);
            UiMotion.Pop(resetButton.transform, 0f, 0.45f);
        }

        void Update()
        {
            var game = GameManager.Instance;
            ShowHud(game.ShowHud);

            ShowDanger(game);
            if (!game.ShowHud) return;

            ShowObjective(game);
            int level = game.player.Growth.Level;
            if (level != shownLevel) { shownLevel = level; playerLevel.text = $"Lv.{level}"; }
            playerBar.SetHealth(game.player.HpRatio);
            expBar.Set(game.player.Growth.Ratio);
            danger.text = game.Hazards.Status;
            airBar.gameObject.SetActive(game.Hazards.Air < 1f);
            if (airBar.isActiveAndEnabled) airBar.Set(game.Hazards.Air);
            airBar.fill.color = game.Hazards.Air < 0.35f ? Palette.Danger : Palette.Cream;
            ShowSupplies(game.Workshop);
            ShowGold(game.Gold);
            UpdatePrompt(game);
            UpdateControls(game);
            for (int i = 0; i < slots.Length; i++) slots[i].Show(game.Vivarium.Slots[i], game.Ally);
            UpdateEnemyBars(game);
            UpdateMarker(game);
        }

        void ShowHud(bool visible)
        {
            if (hud.activeSelf == visible) return;
            hud.SetActive(visible);
            if (!visible) return;
            hud.transform.DOKill(true);
            hud.transform.DOScale(1.16f, 0.5f).From().SetEase(Curve.OutCubic).SetUpdate(true).SetLink(hud, LinkBehaviour.CompleteOnDisable);
        }

        void ShowDanger(GameManager game)
        {
            float ratio = game.player.HpRatio;
            float wanted = game.ShowHud && ratio < LowHp ? Mathf.Lerp(1f, 0.5f, ratio / LowHp) : 0f;
            low = Mathf.MoveTowards(low, wanted, 1.4f * Time.unscaledDeltaTime);
            hurtAmount = Mathf.MoveTowards(hurtAmount, 0f, 2.4f * Time.unscaledDeltaTime);
            hurt.enabled = low > 0f || hurtAmount > 0f;
            if (!hurt.enabled) return;
            beat = Mathf.Repeat(beat + Time.unscaledDeltaTime * Mathf.Lerp(0.7f, 1.5f, low), 1f);
            dangerSkin.SetFloat(LowId, low);
            dangerSkin.SetFloat(HitId, hurtAmount);
            dangerSkin.SetFloat(BeatId, Mathf.Exp(-Mathf.Abs(beat - 0.15f) * 15f) + 0.65f * Mathf.Exp(-Mathf.Abs(beat - 0.4f) * 13f));
            dangerSkin.SetFloat(ClockId, Time.unscaledTime);
        }

        void ShowObjective(GameManager game)
        {
            objectiveNote.text = game.ObjectiveNote;
            if (objective.text == game.Objective) return;
            objective.text = game.Objective;
            Sfx.Play(Sound.Birth, 0.5f, 0f);
            UiMotion.Pop(objective.transform, 1.45f);
            UiMotion.Appear(objective, 0.2f);
        }

        void ShowSupplies(Workshop workshop)
        {
            int nets = workshop.Count(Craft.Net), strong = workshop.Count(Craft.StrongNet), cakes = workshop.Count(Craft.Cake);
            if (nets == shownNets && strong == shownStrongNets && cakes == shownCakes) return;
            (shownNets, shownStrongNets, shownCakes) = (nets, strong, cakes);
            string line = $"그물 {nets}";
            if (strong > 0) line += $"   튼튼한 그물 {strong}";
            if (cakes > 0) line += $"   꿀떡 {cakes}";
            supplies.text = line;
        }

        void ShowGold(int amount)
        {
            if (amount == shownGold) return;
            if (shownGold >= 0) UiMotion.Pop(gold.transform);
            shownGold = amount;
            gold.text = $"골드 {amount}";
        }

        void UpdateControls(GameManager game)
        {
            if (game.Ally != previousAlly)
            {
                previousAlly = game.Ally;
                allyHintLeft = 4f;
            }
            var keys = UnityEngine.InputSystem.Keyboard.current;
            if (game.CanControl && keys != null && (keys.wKey.isPressed || keys.aKey.isPressed || keys.sKey.isPressed || keys.dKey.isPressed))
                learnedMovement = true;

            string hint = "";
            if (game.CanControl)
            {
                allyHintLeft -= Time.deltaTime;
                if (game.player.Mount != null) hint = "F 내리기";
                else if (game.player.HpRatio < 0.6f && game.Workshop.Count(Craft.Cake) > 0) hint = "G 꿀떡 먹기";
                else if (game.Ally != null && !game.Ally.IsDown && allyHintLeft > 0f) hint = "R 기술   Q 불러들이기";
                else if (!learnedMovement) hint = "WASD 이동   마우스 시점";
                else hint = game.KeyTip;
            }
            controlHint.text = hint;
        }

        void UpdatePrompt(GameManager game)
        {
            var target = game.CatchTarget;
            var landmark = game.NearLandmark;
            var near = game.NearInteractable;
            prompt.color = target is Creature ? Palette.Health(target.CatchChance) : Palette.Cream;
            string shown = target is Creature && !game.Workshop.AnyNet ? "좌클릭 때리기"
                : target is Creature ? ChanceLine(target.CatchChance)
                : landmark != null ? landmark.Prompt
                : near != null ? near.Prompt
                : target != null ? $"우클릭 {target.Label}"
                : game.player.CanRide ? "F 타기" : "";
            if (prompt.text.Length == 0 && shown.Length > 0) UiMotion.Pop(prompt.transform);
            prompt.text = shown;
        }

        string ChanceLine(float chance)
        {
            int percent = (int)System.Math.Round(chance * 100f, System.MidpointRounding.AwayFromZero);
            if (percent != shownChance) { shownChance = percent; chanceLine = $"좌클릭 때리기   우클릭 잡기 {percent}%"; }
            return chanceLine;
        }

        void UpdateEnemyBars(GameManager game)
        {
            var boss = game.boss;
            bool fighting = boss != null && boss.Engaged;
            bossBar.gameObject.SetActive(fighting);
            shieldBar.gameObject.SetActive(fighting && boss.HasShield);
            if (fighting)
            {
                bossBar.SetHealth(boss.HpRatio, boss.Label);
                shieldBar.fill.color = ElementChart.Color(boss.ShieldElement);
                shieldBar.Set(boss.ShieldRatio, $"{ElementChart.Name(ElementChart.CounterOf(boss.ShieldElement))} 달팽이가 필요합니다");
            }

            var target = !game.CanControl ? null : game.player.AimedEnemy();
            crosshair.color = target != null ? Palette.Danger : Palette.Cream;
            if (aiming != (target != null))
            {
                aiming = target != null;
                crosshair.rectTransform.DOKill();
                crosshair.rectTransform.DOSizeDelta(crosshairSize * (aiming ? 1.55f : 1f), 0.22f).SetEase(Curve.OutBack, 4f).SetUpdate(true).SetLink(gameObject);
            }
            Creature guardian = null;
            if (!fighting)
                foreach (var c in Combatant.All)
                    if (c is Creature creature && creature.IsGuardian && creature.Targetable && (creature.IsAggressive || creature.InFight)) { guardian = creature; break; }
            if (guardian != null)
            {
                bossBar.gameObject.SetActive(true);
                bossBar.SetHealth(guardian.HpRatio, LabelOf(guardian));
            }
            Combatant hit = null;
            foreach (var c in Combatant.All)
            {
                if (c.Team != Team.Wild || !c.Targetable || !c.InFight || c is Boss || c == guardian) continue;
                if (hit == null || c.LastHit > hit.LastHit) hit = c;
            }
            target = hit ?? target;
            bool show = target != null && !(target is Boss) && target != guardian;
            targetBar.gameObject.SetActive(show && guardian == null);
            if (show) targetBar.SetHealth(target.HpRatio, LabelOf(target));
        }

        /// 대상이 그대로면 지난번 이름 글을 다시 쓴다. 보스 막대와 대상 막대가 다른 대상을 보이면 예전처럼 매번 새로 만든다.
        string LabelOf(Combatant target)
        {
            if (target != labelFor || !ReferenceEquals(target.Label, labelSource) || target.Element != labelElement)
            {
                labelFor = target;
                labelSource = target.Label;
                labelElement = target.Element;
                labelText = WithElement(target);
            }
            return labelText;
        }

        static string WithElement(Combatant target) =>
            target.Element == Element.None ? target.Label : $"<color=#{ColorUtility.ToHtmlStringRGB(ElementChart.Color(target.Element))}>{ElementChart.Name(target.Element)}</color>  {target.Label}";

        void UpdateMarker(GameManager game)
        {
            Vector3? point = game.CanControl ? game.ObjectivePoint : null;
            bool fighting = game.boss != null && game.boss.Engaged;
            marker.gameObject.SetActive(point != null && !fighting);
            if (point == null) return;
            var cam = Camera.main;
            Vector3 view = cam.WorldToViewportPoint(point.Value + Vector3.up * 1.6f);
            var p = new Vector2(view.x - 0.5f, view.y - 0.5f);
            if (view.z < 0f) p = -p.normalized * 2f;
            float scale = Mathf.Max(1f, Mathf.Max(Mathf.Abs(p.x) / 0.42f, Mathf.Abs(p.y) / 0.33f));
            marker.anchoredPosition = Vector2.Scale(p / scale, ((RectTransform)transform).rect.size) + Vector2.up * (Mathf.Sin(Time.unscaledTime * 4f) * 5f);
            int meters = (int)System.Math.Round(Vector3.Distance(point.Value, game.player.transform.position), System.MidpointRounding.AwayFromZero);
            if (meters != shownMeters) { shownMeters = meters; markerText.text = $"{meters}m"; }
        }

        public void HurtFlash(float amount = 1f) => hurtAmount = Mathf.Max(hurtAmount, amount);

        public void Toast(string message)
        {
            if (race.gameObject.activeSelf) return;
            toast.text = message;
            toastShow?.Kill();
            var box = (RectTransform)toastGroup.transform;
            toastGroup.alpha = 0f;
            box.localScale = Vector3.one * 0.7f;
            box.anchoredPosition = toastHome + Vector2.up * 46f;
            toastShow = Timeline()
                .Append(toastGroup.DOFade(1f, 0.14f))
                .Join(box.DOAnchorPos(toastHome, 0.32f).SetEase(Curve.OutBack, 2f))
                .Join(box.DOScale(1f, 0.32f).SetEase(Curve.OutBack, 2.4f))
                .AppendInterval(2.8f)
                .Append(toastGroup.DOFade(0f, 0.25f))
                .Join(box.DOAnchorPos(toastHome + Vector2.up * 24f, 0.25f).SetEase(Curve.InQuad));
        }

        Sequence Timeline() => DOTween.Sequence().SetUpdate(true).SetLink(gameObject);

        public void Banner(string heading, string subtitle)
        {
            bannerShow?.Kill();
            bannerTitle.text = heading;
            bannerSub.text = subtitle;
            bannerGroup.alpha = 0f;
            bannerTitle.transform.localScale = Vector3.one * 1.5f;
            bannerSub.color = bannerSub.color.Alpha(0f);
            bannerSub.rectTransform.anchoredPosition = subHome + Vector2.down * 26f;
            bannerShow = Timeline()
                .Append(bannerGroup.DOFade(1f, 0.16f))
                .Join(bannerTitle.transform.DOScale(1f, 0.42f).SetEase(Curve.OutBack, 1.6f))
                .Insert(0.2f, bannerSub.DOFade(1f, 0.25f))
                .Insert(0.2f, bannerSub.rectTransform.DOAnchorPos(subHome, 0.35f).SetEase(Curve.OutCubic))
                .AppendInterval(1.9f)
                .Append(bannerGroup.DOFade(0f, 0.3f))
                .Join(bannerTitle.transform.DOScale(1.08f, 0.3f).SetEase(Curve.InQuad));
        }

        public void LevelUp(int level, float hp, float attack)
        {
            levelUpShow?.Kill();
            levelUpTitle.text = $"레벨 {level}";
            levelUpGain.text = $"최대 체력 +{hp:0}   공격 +{attack:0}";
            levelUp.gameObject.SetActive(true);
            levelUp.alpha = 1f;
            var heading = levelUpTitle.transform;
            heading.localScale = Vector3.one * 2.6f;
            heading.localRotation = Quaternion.Euler(0f, 0f, -7f);
            levelUpGain.color = Palette.Cream.Alpha(0f);
            levelUpGain.rectTransform.anchoredPosition = gainHome + Vector2.down * 30f;
            levelUpShow = Timeline()
                .Append(heading.DOScale(1f, 0.26f).SetEase(Curve.InQuad))
                .Join(heading.DOLocalRotate(Vector3.zero, 0.26f).SetEase(Curve.InQuad))
                .Append(heading.DOPunchScale(new Vector3(0.24f, -0.2f, 0f), 0.4f, 7, 0.7f))
                .Insert(0.34f, levelUpGain.DOFade(1f, 0.25f))
                .Insert(0.34f, levelUpGain.rectTransform.DOAnchorPos(gainHome, 0.35f).SetEase(Curve.OutBack))
                .AppendInterval(1.6f)
                .Append(levelUp.DOFade(0f, 0.4f))
                .OnComplete(() => levelUp.gameObject.SetActive(false));
        }

        public void ShowPage(Page page)
        {
            Toggle(mapPage, page == Page.Map);
            Toggle(dexPage, page == Page.Dex);
            Toggle(craftPage, page == Page.Craft);
            Toggle(pausePage, page == Page.Pause);
            Toggle(achievementPage, page == Page.Achievements);
            Toggle(talk.gameObject, page == Page.Talk);
            Toggle(race.gameObject, page == Page.Race);
        }

        static void Toggle(GameObject page, bool open)
        {
            if (page.activeSelf == open) return;
            page.SetActive(open);
            if (open) UiMotion.Enter(page.transform);
        }

        public void ShowCapture(CreatureInstance creature, bool isNew)
        {
            captureShow?.Kill();
            capturePortrait.texture = Portraits.Of(creature.species.model);
            captureName.text = creature.Label;
            string note = isNew ? "도감에 새로 적었습니다" : GameManager.Instance.Vivarium.Box.Contains(creature) ? "보관함으로 갔습니다" : "";
            captureNote.text = $"{note}   {Traits.List(creature.traits)}".Trim();
            captureCard.gameObject.SetActive(true);
            var card = (RectTransform)captureCard.transform;
            var picture = capturePortrait.transform;
            var outside = captureHome + Vector2.right * 260f;
            captureCard.alpha = 0f;
            card.localScale = Vector3.one;
            card.localRotation = Quaternion.Euler(0f, 0f, -12f);
            card.anchoredPosition = outside;
            picture.localScale = Vector3.zero;
            captureShow = Timeline()
                .Append(captureCard.DOFade(1f, 0.15f))
                .Join(card.DOAnchorPos(captureHome, 0.42f).SetEase(Curve.OutBack, 1.3f))
                .Join(card.DOLocalRotate(Vector3.zero, 0.5f).SetEase(Curve.OutBack, 2.5f))
                .Insert(0.18f, picture.DOScale(1f, 0.45f).SetEase(Curve.OutElastic, 1f, 0.55f))
                .AppendInterval(1.4f)
                .Append(captureCard.DOFade(0f, 0.25f))
                .Join(card.DOAnchorPos(outside, 0.3f).SetEase(Curve.InBack))
                .OnComplete(() => captureCard.gameObject.SetActive(false));
        }

        public IEnumerator Fade(float to)
        {
            fade.color = Palette.Ink.Alpha(fade.color.a);
            yield return fade.DOFade(to, 0.35f).SetUpdate(true).SetLink(gameObject).WaitForCompletion();
        }

        public void ShowSettings(bool open)
        {
            Sfx.Play(Sound.Page, 0.5f);
            Toggle(title.gameObject, !open);
            Toggle(settingsPage, open);
        }

        public void HideTitle()
        {
            title.interactable = title.blocksRaycasts = false;
            Timeline()
                .Append(startButton.transform.DOScale(0f, 0.22f).SetEase(Curve.InBack))
                .Join(settingsButton.transform.DOScale(0f, 0.22f).SetEase(Curve.InBack))
                .Join(resetButton.transform.DOScale(0f, 0.22f).SetEase(Curve.InBack))
                .Join(titleLogo.DOScale(1.25f, 0.5f).SetEase(Curve.InBack))
                .Insert(0.2f, title.DOFade(0f, 0.32f))
                .OnComplete(() => title.gameObject.SetActive(false));
        }

        public void ShowEnding()
        {
            var game = GameManager.Instance;
            endingSummary.text = $"달팽이 {game.CreaturesCaught}마리를 잡고 {game.Births}마리가 태어났습니다\n{Mathf.Max(1, (int)game.PlayTime / 60)}분";
            ending.gameObject.SetActive(true);
            ending.anchoredPosition = endingHome + Vector2.down * (ending.sizeDelta.y + 80f);
            ending.DOAnchorPos(endingHome, 0.6f).SetEase(Curve.OutBack).SetUpdate(true).SetLink(gameObject);
            UiMotion.Pop(continueButton.transform, 0f, 0.6f);
        }
    }
}
