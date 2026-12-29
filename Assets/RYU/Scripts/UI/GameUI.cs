using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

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

        [Header("타이틀")]
        public CanvasGroup title;
        public RectTransform titleLogo;
        public Button startButton;
        public Text startLabel;
        [Tooltip("저장을 지우고 처음부터")] public Button resetButton;

        [Header("비바리움")]
        public VivariumPanel vivarium;

        [Header("엔딩")]
        public RectTransform ending;
        public Text endingSummary;
        public Button restartButton;

        Coroutine bannerRoutine, captureRoutine, levelUpRoutine;
        Vector2 endingHome, crosshairSize;
        float toastLeft, hurtAmount;

        void Awake()
        {
            Instance = this;
            endingHome = ending.anchoredPosition;
            crosshairSize = crosshair.rectTransform.sizeDelta;

            title.gameObject.SetActive(true);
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
            foreach (var button in closeButtons) button.onClick.AddListener(() => GameManager.Instance.ClosePage());
            restartButton.onClick.AddListener(() => GameManager.Instance.Restart());
        }

        void Update()
        {
            var game = GameManager.Instance;
            hud.SetActive(game.ShowHud);
            if (game.InTitle) titleLogo.localScale = Vector3.one * (1f + Mathf.Sin(Time.unscaledTime * 1.4f) * 0.012f);

            hurtAmount = Mathf.MoveTowards(hurtAmount, 0f, 2.2f * Time.unscaledDeltaTime);
            float low = game.ShowHud && game.player.HpRatio < 0.3f ? 0.32f + Mathf.Sin(Time.unscaledTime * 6f) * 0.12f : 0f;
            hurt.color = Palette.Danger.Alpha(Mathf.Max(hurtAmount * 0.6f, low));

            toastLeft -= Time.unscaledDeltaTime;
            toastGroup.alpha = Mathf.Clamp01(toastLeft * 3f);
            toastGroup.transform.localScale = Vector3.one * Ease.OutBack(Mathf.Clamp01((3.5f - toastLeft) * 5f));
            if (!game.ShowHud) return;

            ShowObjective(game);
            playerLevel.text = $"Lv.{game.player.Growth.Level}";
            playerBar.SetHealth(game.player.HpRatio);
            expBar.Set(game.player.Growth.Ratio);
            danger.text = game.Hazards.Status;
            airBar.gameObject.SetActive(game.Hazards.Air < 1f);
            if (airBar.isActiveAndEnabled) airBar.Set(game.Hazards.Air);
            airBar.fill.color = game.Hazards.Air < 0.35f ? Palette.Danger : Palette.Cream;
            ShowSupplies(game.Workshop);
            UpdatePrompt(game);
            UpdateControls(game);
            for (int i = 0; i < slots.Length; i++) slots[i].Show(game.Vivarium.Slots[i], game.Ally);
            UpdateEnemyBars(game);
            UpdateMarker(game);
        }

        void ShowObjective(GameManager game)
        {
            objectiveNote.text = game.ObjectiveNote;
            if (objective.text == game.Objective) return;
            objective.text = game.Objective;
            Sfx.Play(Sound.Birth, 0.5f, 0f);
            StartCoroutine(Ease.Tween(0.45f, t => objective.transform.localScale = Vector3.one * Mathf.LerpUnclamped(1.35f, 1f, Ease.OutBack(t))));
        }

        void ShowSupplies(Workshop workshop)
        {
            string line = $"그물 {workshop.Count(Craft.Net)}";
            if (workshop.Count(Craft.StrongNet) > 0) line += $"   튼튼한 그물 {workshop.Count(Craft.StrongNet)}";
            if (workshop.Count(Craft.Cake) > 0) line += $"   꿀떡 {workshop.Count(Craft.Cake)}";
            supplies.text = line;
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
            prompt.text = target is Creature && !game.Workshop.AnyNet ? "좌클릭 때리기"
                : target is Creature ? $"좌클릭 때리기   우클릭 잡기 {target.CatchChance * 100f:0}%"
                : landmark != null ? landmark.Prompt
                : near != null ? near.Prompt
                : target != null ? $"우클릭 {target.Label}"
                : game.player.CanRide ? "F 타기" : "";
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
            crosshair.rectTransform.sizeDelta = crosshairSize * (target != null ? 1.55f : 1f);
            var guardian = fighting ? null : Combatant.All.OfType<Creature>().FirstOrDefault(c => c.IsGuardian && c.Targetable && (c.IsAggressive || c.InFight));
            if (guardian != null)
            {
                bossBar.gameObject.SetActive(true);
                bossBar.SetHealth(guardian.HpRatio, WithElement(guardian));
            }
            target = Combatant.All.Where(c => c.Team == Team.Wild && c.Targetable && c.InFight && !(c is Boss) && c != guardian)
                .OrderByDescending(c => c.LastHit).FirstOrDefault() ?? target;
            bool show = target != null && !(target is Boss) && target != guardian;
            targetBar.gameObject.SetActive(show && guardian == null);
            if (show) targetBar.SetHealth(target.HpRatio, WithElement(target));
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
            markerText.text = $"{Vector3.Distance(point.Value, game.player.transform.position):0}m";
        }

        public void HurtFlash() => hurtAmount = 1f;

        public void Toast(string message)
        {
            if (race.gameObject.activeSelf) return;
            toast.text = message;
            toastLeft = 3.5f;
        }

        public void Banner(string heading, string subtitle)
        {
            if (bannerRoutine != null) StopCoroutine(bannerRoutine);
            bannerRoutine = StartCoroutine(BannerRoutine(heading, subtitle));
        }

        IEnumerator BannerRoutine(string heading, string subtitle)
        {
            bannerTitle.text = heading;
            bannerSub.text = subtitle;
            bannerGroup.alpha = 1f;
            yield return Ease.Tween(0.4f, t => bannerGroup.transform.localScale = Vector3.one * Ease.OutBack(t));
            yield return new WaitForSecondsRealtime(1.9f);
            yield return Ease.Tween(0.3f, t => bannerGroup.alpha = 1f - t);
        }

        public void LevelUp(int level, float hp, float attack)
        {
            if (levelUpRoutine != null) StopCoroutine(levelUpRoutine);
            levelUpTitle.text = $"레벨 {level}";
            levelUpGain.text = $"최대 체력 +{hp:0}   공격 +{attack:0}";
            levelUpRoutine = StartCoroutine(LevelUpRoutine());
        }

        IEnumerator LevelUpRoutine()
        {
            levelUp.gameObject.SetActive(true);
            levelUp.alpha = 1f;
            levelUpGain.color = Palette.Cream.Alpha(0f);
            yield return Ease.Tween(0.35f, t => levelUpTitle.transform.localScale = Vector3.one * Mathf.LerpUnclamped(2.2f, 1f, Ease.OutBack(t)));
            yield return Ease.Tween(0.25f, t => levelUpGain.color = Palette.Cream.Alpha(t));
            yield return new WaitForSecondsRealtime(1.6f);
            yield return Ease.Tween(0.4f, t => levelUp.alpha = 1f - t);
            levelUp.gameObject.SetActive(false);
        }

        public void ShowPage(Page page)
        {
            mapPage.SetActive(page == Page.Map);
            dexPage.SetActive(page == Page.Dex);
            craftPage.SetActive(page == Page.Craft);
            pausePage.SetActive(page == Page.Pause);
            talk.gameObject.SetActive(page == Page.Talk);
            race.gameObject.SetActive(page == Page.Race);
        }

        public void ShowCapture(CreatureInstance creature, bool isNew)
        {
            if (captureRoutine != null) StopCoroutine(captureRoutine);
            captureRoutine = StartCoroutine(CaptureRoutine(creature, isNew));
        }

        IEnumerator CaptureRoutine(CreatureInstance creature, bool isNew)
        {
            capturePortrait.texture = Portraits.Of(creature.species.model);
            captureName.text = creature.Label;
            string note = isNew ? "도감에 새로 적었습니다" : GameManager.Instance.Vivarium.Box.Contains(creature) ? "보관함으로 갔습니다" : "";
            captureNote.text = $"{note}   {Traits.List(creature.traits)}".Trim();
            captureCard.gameObject.SetActive(true);
            captureCard.alpha = 1f;
            yield return Ease.Tween(0.35f, t => captureCard.transform.localScale = Vector3.one * Ease.OutBack(t));
            yield return new WaitForSecondsRealtime(1.5f);
            yield return Ease.Tween(0.3f, t => captureCard.alpha = 1f - t);
            captureCard.gameObject.SetActive(false);
        }

        public IEnumerator Fade(float to)
        {
            float from = fade.color.a;
            yield return Ease.Tween(0.35f, t => fade.color = Palette.Ink.Alpha(Mathf.Lerp(from, to, t)));
        }

        public void HideTitle() => StartCoroutine(HideTitleRoutine());

        IEnumerator HideTitleRoutine()
        {
            title.interactable = title.blocksRaycasts = false;
            yield return Ease.Tween(0.5f, t => { title.alpha = 1f - t; title.transform.localScale = Vector3.one * (1f + t * 0.15f); });
            title.gameObject.SetActive(false);
        }

        public void ShowEnding()
        {
            var game = GameManager.Instance;
            endingSummary.text = $"달팽이 {game.CreaturesCaught}마리를 잡고 {game.Births}마리가 태어났습니다\n{Mathf.Max(1, (int)game.PlayTime / 60)}분";
            ending.gameObject.SetActive(true);
            Vector2 hidden = endingHome + Vector2.down * (ending.sizeDelta.y + 80f);
            StartCoroutine(Ease.Tween(0.6f, t => ending.anchoredPosition = Vector2.LerpUnclamped(hidden, endingHome, Ease.OutBack(t))));
        }
    }
}
