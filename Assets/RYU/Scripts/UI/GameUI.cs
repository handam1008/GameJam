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
        public Text playerLevel;
        public UiBar playerBar;
        public UiBar expBar;
        public UiBar targetBar;
        public UiBar bossBar;
        public UiBar shieldBar;
        public SlotView[] slots;
        public Image crosshair;
        public RectTransform marker;
        public Text markerText;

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

        [Header("비바리움")]
        public VivariumPanel vivarium;

        [Header("엔딩")]
        public RectTransform ending;
        public Text endingSummary;
        public Button restartButton;

        Coroutine bannerRoutine, captureRoutine;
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
            playerLevel.text = $"Lv.{game.player.Growth.Level}";
            playerBar.fill.color = game.player.HpRatio < 0.3f ? Palette.Danger : Palette.Heal;
            playerBar.Set(game.player.HpRatio);
            expBar.Set(game.player.Growth.Exp / (float)game.player.Growth.Need);
            UpdatePrompt(game.CatchTarget);
            for (int i = 0; i < slots.Length; i++) slots[i].Show(game.Vivarium.Slots[i], game.Ally);
            UpdateEnemyBars(game);
            UpdateMarker(game);
        }

        void UpdatePrompt(IShrinkable target)
        {
            prompt.enabled = target != null;
            if (target == null) return;
            prompt.text = target is Creature ? $"우클릭 {target.CatchChance * 100f:0}%" : $"우클릭 {target.Label}";
            prompt.color = target is Creature ? Palette.Chance(target.CatchChance) : Palette.Cream;
        }

        void UpdateEnemyBars(GameManager game)
        {
            var boss = game.boss;
            bool fighting = boss != null && boss.Engaged;
            bossBar.gameObject.SetActive(fighting);
            shieldBar.gameObject.SetActive(fighting && boss.HasShield);
            if (fighting)
            {
                bossBar.Set(boss.HpRatio, boss.Label);
                shieldBar.fill.color = ElementChart.Color(boss.ShieldElement);
                shieldBar.Set(boss.ShieldRatio, $"{ElementChart.Name(ElementChart.CounterOf(boss.ShieldElement))} 달팽이가 필요합니다");
            }

            var target = !game.CanControl ? null : game.player.AimedEnemy();
            crosshair.color = target != null ? Palette.Danger : Palette.Cream;
            crosshair.rectTransform.sizeDelta = crosshairSize * (target != null ? 1.55f : 1f);
            bool show = target != null && !(target is Boss);
            targetBar.gameObject.SetActive(show);
            if (!show) return;
            targetBar.fill.color = ElementChart.Color(target.Element);
            targetBar.Set(target.HpRatio, target.Label);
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
            capturePortrait.texture = Portraits.Of(creature.species.model);
            captureName.text = creature.species.displayName;
            captureNote.enabled = GameManager.Instance.Vivarium.Box.Contains(creature);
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
