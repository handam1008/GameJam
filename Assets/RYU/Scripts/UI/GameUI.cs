using System.Collections;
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
        public UiBar playerBar;
        public GameObject allyCard;
        public RawImage allyPortrait;
        public Text allyName;
        public UiBar allyBar;
        public Image skillFill;
        public Text skillText;
        public UiBar targetBar;
        public Text targetTag;
        public UiBar bossBar;
        public UiBar shieldBar;
        public Text jarName;
        public SlotView[] slots;
        public Image crosshair;
        public RectTransform marker;
        public Text markerText;

        [Header("알림")]
        public GameObject prompt;
        public Text promptKey;
        public Text promptText;
        public CanvasGroup toastGroup;
        public Text toast;
        public CanvasGroup bannerGroup;
        public Text bannerTitle;
        public Text bannerSub;

        [Header("포획 카드")]
        public RectTransform captureCard;
        public Image capturePanel;
        public Image captureGlow;
        public RawImage capturePortrait;
        public Text captureName;
        public Text captureDetail;

        [Header("타이틀")]
        public CanvasGroup title;
        public RectTransform titleLogo;
        public Button startButton;

        [Header("비바리움")]
        public VivariumPanel vivarium;

        [Header("엔딩")]
        public RectTransform ending;
        public Text endingCreatures;
        public Text endingProps;
        public Text endingBirths;
        public Text endingLevel;
        public Text endingTime;
        public Button restartButton;

        Coroutine bannerRoutine, captureRoutine;
        Vector2 captureHome, endingHome, skillSize, crosshairSize;
        float toastLeft, hurtAmount;

        void Awake()
        {
            Instance = this;
            captureHome = captureCard.anchoredPosition;
            endingHome = ending.anchoredPosition;
            skillSize = skillFill.rectTransform.sizeDelta;
            crosshairSize = crosshair.rectTransform.sizeDelta;

            title.gameObject.SetActive(true);
            hud.SetActive(false);
            vivarium.gameObject.SetActive(false);
            ending.gameObject.SetActive(false);
            captureCard.gameObject.SetActive(false);
            bannerGroup.alpha = 0f;
            fade.color = Color.clear;

            startButton.onClick.AddListener(() => GameManager.Instance.StartGame());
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

            objective.text = game.Objective;
            playerBar.fill.color = Color.Lerp(Palette.Danger, Palette.Heal, game.player.HpRatio * 1.6f - 0.3f);
            playerBar.Set(game.player.HpRatio, $"{Mathf.CeilToInt(game.player.Hp)} / {game.player.MaxHp:0}");
            UpdatePrompt(game.Prompt);
            UpdateAlly(game.Ally);
            var home = game.Vivarium;
            jarName.text = $"비바리움 Lv.{home.Level + 1}   달팽이 {home.Creatures.Count}마리" + (home.Breeding != null ? $"   알 {Mathf.CeilToInt(home.BreedLeft)}초" : "");
            for (int i = 0; i < slots.Length; i++) slots[i].Show(home.Quick[i], i, home.Out);
            UpdateEnemyBars(game);
            UpdateMarker(game);
        }

        void UpdatePrompt(string message)
        {
            prompt.SetActive(!string.IsNullOrEmpty(message));
            if (string.IsNullOrEmpty(message)) return;
            int split = message.IndexOf("  ", System.StringComparison.Ordinal);
            promptKey.text = message.Substring(0, split);
            promptText.text = message.Substring(split + 2);
        }

        void UpdateAlly(Creature ally)
        {
            allyCard.SetActive(ally != null);
            if (ally == null) return;
            allyPortrait.enabled = true;
            allyPortrait.texture = Portraits.Of(ally.Species.model);
            allyName.text = ally.Label;
            allyBar.Set(ally.HpRatio, $"{Mathf.CeilToInt(ally.Hp)} / {ally.MaxHp:0}");
            float ready = 1f - ally.SkillLeft / Creature.SkillCooldown;
            skillFill.rectTransform.sizeDelta = new Vector2(Mathf.Max(12f, skillSize.x * ready), skillSize.y);
            skillFill.color = ready >= 1f ? Color.Lerp(ElementChart.Color(ally.Element), Palette.Cream, 0.15f + Mathf.Sin(Time.unscaledTime * 6f) * 0.15f) : Palette.Magic.Alpha(0.5f);
            skillText.text = ready >= 1f ? $"R  {ElementChart.Name(ally.Element)}의 힘 준비 완료" : $"{Mathf.CeilToInt(ally.SkillLeft)}초";
        }

        void UpdateEnemyBars(GameManager game)
        {
            var boss = game.boss;
            bool fighting = boss != null && boss.Engaged;
            bossBar.gameObject.SetActive(fighting);
            shieldBar.gameObject.SetActive(fighting && boss.HasShield);
            if (fighting)
            {
                bossBar.Set(boss.HpRatio, boss.Weakened ? "거대 군소   그물을 던지세요!" : "거대 군소");
                shieldBar.fill.color = ElementChart.Color(boss.ShieldElement);
                shieldBar.Set(boss.ShieldRatio, $"{ElementChart.Name(boss.ShieldElement)} 보호막   {ElementChart.Name(ElementChart.CounterOf(boss.ShieldElement))} 달팽이로 파괴");
            }

            var target = !game.CanControl ? null : game.player.AimedEnemy();
            crosshair.color = target != null ? Palette.Danger : Palette.Cream;
            crosshair.rectTransform.sizeDelta = crosshairSize * (target != null ? 1.55f : 1f);
            bool show = target != null && !(target is Boss);
            targetBar.gameObject.SetActive(show);
            if (!show) return;
            bool capturable = target.HpRatio <= Creature.CaptureHpRatio;
            targetBar.fill.color = capturable ? Palette.Magic : ElementChart.Color(target.Element);
            targetBar.Set(target.HpRatio, target.Label);
            targetTag.text = capturable ? "지금 우클릭으로 잡으세요!" : $"{ElementChart.Name(target.Element)} 속성   약점 {ElementChart.Name(ElementChart.CounterOf(target.Element))}";
        }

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

        public void ShowCapture(CreatureInstance creature)
        {
            if (captureRoutine != null) StopCoroutine(captureRoutine);
            captureRoutine = StartCoroutine(CaptureRoutine(creature));
        }

        IEnumerator CaptureRoutine(CreatureInstance creature)
        {
            Color color = ElementChart.Color(creature.species.element);
            capturePanel.color = Color.Lerp(Palette.Ink, color, 0.35f).Alpha(0.95f);
            captureGlow.color = color.Alpha(0.55f);
            capturePortrait.enabled = true;
            capturePortrait.texture = Portraits.Of(creature.species.model);
            captureName.text = creature.species.displayName;
            captureDetail.text = $"{ElementChart.Name(creature.species.element)} 속성   잠재력 {creature.potential:0.00}";
            captureCard.gameObject.SetActive(true);

            Vector2 hidden = captureHome + Vector2.right * (captureCard.sizeDelta.x + 100f);
            yield return Ease.Tween(0.45f, t =>
            {
                captureCard.anchoredPosition = Vector2.LerpUnclamped(hidden, captureHome, Ease.OutBack(t));
                capturePortrait.transform.localScale = Vector3.one * Ease.OutBack(Mathf.Clamp01(t * 1.3f - 0.3f));
            });
            yield return Ease.Tween(2.1f, t => captureGlow.transform.localScale = Vector3.one * (1f + Mathf.Sin(t * 14f) * 0.05f));
            yield return Ease.Tween(0.3f, t => captureCard.anchoredPosition = Vector2.Lerp(captureHome, hidden, t * t));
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
            endingCreatures.text = game.CreaturesCaught.ToString();
            endingProps.text = game.PropsCaught.ToString();
            endingBirths.text = game.Births.ToString();
            endingLevel.text = $"Lv.{game.Vivarium.Level + 1}";
            endingTime.text = $"{(int)game.PlayTime / 60}:{(int)game.PlayTime % 60:00}";
            ending.gameObject.SetActive(true);
            Vector2 hidden = endingHome + Vector2.down * (ending.sizeDelta.y + 80f);
            StartCoroutine(Ease.Tween(0.6f, t => ending.anchoredPosition = Vector2.LerpUnclamped(hidden, endingHome, Ease.OutBack(t))));
        }
    }
}
