using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace TinyWorld
{
    /// 화면 UI 전체: 타이틀, HUD, 알림, 비바리움 관리, 엔딩
    [DefaultExecutionOrder(-90)]
    public class GameUI : MonoBehaviour
    {
        public static GameUI Instance { get; private set; }

        static Font font;
        public static Font Font => font != null ? font
            : font = Font.CreateDynamicFontFromOSFont(new[] { "Malgun Gothic", "Apple SD Gothic Neo", "Noto Sans CJK KR" }, 32);

        class Slot { public Image panel; public RawImage portrait; public Image hpBack, hp; public Text name, state; public CanvasGroup group; public Object shown; public float pop; }

        static readonly Vector2 Center = Vector2.one * 0.5f, Top = new Vector2(0.5f, 1f), Bottom = new Vector2(0.5f, 0f),
            TopLeft = new Vector2(0f, 1f), BottomLeft = Vector2.zero, BottomRight = new Vector2(1f, 0f), Left = new Vector2(0f, 0.5f), Right = new Vector2(1f, 0.5f);

        RectTransform canvas, title, hud, menu, menuBody, allyCard, promptPill, toastPill, banner, marker, titleLogo;
        Bar playerBar, allyBar, targetBar, bossBar, shieldBar;
        RawImage allyPortrait;
        Text objective, promptKey, promptText, toast, jarName, allyName, skillText, targetTag, bannerTitle, bannerSub, markerText;
        Image fade, hurt, crosshair, skillFill;
        CanvasGroup toastGroup, bannerGroup;
        readonly Slot[] slots = new Slot[Vivarium.Capacity];
        Vivarium shownJar;
        RectTransform captureCard;
        Coroutine bannerRoutine, captureRoutine;
        float toastLeft, hurtAmount;

        void Awake()
        {
            Instance = this;
            var go = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.transform.SetParent(transform);
            go.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            canvas = go.GetComponent<RectTransform>();
            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule)).transform.SetParent(transform);

            BuildHud();
            menu = UiKit.Panel(canvas, "Menu", Center, Vector2.zero, new Vector2(1560f, 880f), Palette.Ink.Alpha(0.95f), Palette.Gold.Alpha(0.7f)).rectTransform;
            menu.gameObject.SetActive(false);
            BuildTitle();
            fade = FullScreen("Fade", null, Color.clear);
        }

        Image FullScreen(string name, Sprite sprite, Color color)
        {
            var image = UiKit.Stretch(canvas, name).gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        // ── 만들기 ───────────────────────────────────────

        void BuildHud()
        {
            hurt = FullScreen("Hurt", UiKit.Vignette, Color.clear);
            hud = UiKit.Stretch(canvas, "Hud");

            var goal = UiKit.Panel(hud, "Objective", TopLeft, new Vector2(32f, -32f), new Vector2(600f, 104f), UiKit.PanelColor);
            UiKit.Image(goal.transform, "Accent", UiKit.Rounded, Left, new Vector2(16f, 0f), new Vector2(8f, 68f), Palette.Gold).pixelsPerUnitMultiplier = 6f;
            UiKit.Label(goal.transform, "지금 할 일", TopLeft, new Vector2(42f, -12f), new Vector2(300f, 26f), 19, TextAnchor.MiddleLeft, true, Palette.Gold);
            objective = UiKit.Label(goal.transform, "", TopLeft, new Vector2(42f, -40f), new Vector2(540f, 56f), 23, TextAnchor.UpperLeft);

            var me = UiKit.Panel(hud, "Player", BottomLeft, new Vector2(32f, 32f), new Vector2(440f, 76f), UiKit.PanelColor);
            UiKit.Label(me.transform, "마법사", TopLeft, new Vector2(20f, -8f), new Vector2(200f, 24f), 19, TextAnchor.MiddleLeft, true, Palette.Gold);
            playerBar = UiKit.Bar(me.transform, "Hp", BottomLeft, new Vector2(14f, 10f), new Vector2(412f, 30f), Palette.Heal, 18);

            var ally = UiKit.Panel(hud, "Ally", BottomLeft, new Vector2(32f, 120f), new Vector2(440f, 116f), UiKit.PanelColor);
            allyCard = ally.rectTransform;
            allyPortrait = UiKit.Portrait(allyCard, null, Left, new Vector2(6f, 0f), 108f);
            allyName = UiKit.Label(allyCard, "", TopLeft, new Vector2(120f, -10f), new Vector2(300f, 28f), 22, TextAnchor.MiddleLeft, true);
            allyBar = UiKit.Bar(allyCard, "Hp", TopLeft, new Vector2(118f, -42f), new Vector2(306f, 26f), Palette.Heal, 16);
            UiKit.Image(allyCard, "SkillBack", UiKit.Rounded, TopLeft, new Vector2(118f, -76f), new Vector2(306f, 28f), Palette.Ink).pixelsPerUnitMultiplier = 1.6f;
            skillFill = UiKit.Image(allyCard, "Skill", UiKit.Rounded, TopLeft, new Vector2(118f, -76f), new Vector2(306f, 28f), Palette.Magic);
            skillFill.pixelsPerUnitMultiplier = 1.6f;
            skillText = UiKit.Label(allyCard, "", TopLeft, new Vector2(118f, -76f), new Vector2(306f, 28f), 17, TextAnchor.MiddleCenter, true);

            targetBar = UiKit.Bar(hud, "Target", Top, new Vector2(0f, -128f), new Vector2(460f, 38f), Palette.Danger, 21);
            targetTag = UiKit.Label(targetBar.root, "", Bottom, new Vector2(0f, -32f), new Vector2(560f, 28f), 19, TextAnchor.MiddleCenter, true, Palette.Gold);
            bossBar = UiKit.Bar(hud, "Boss", Top, new Vector2(0f, -30f), new Vector2(640f, 46f), Palette.Danger, 25);
            shieldBar = UiKit.Bar(hud, "Shield", Top, new Vector2(0f, -82f), new Vector2(640f, 32f), Palette.Fire, 19);

            BuildSlots();

            promptPill = UiKit.Panel(hud, "Prompt", Center, new Vector2(0f, -170f), new Vector2(460f, 60f), UiKit.PanelColor, Palette.Gold.Alpha(0.8f)).rectTransform;
            var key = UiKit.Image(promptPill, "Key", UiKit.Rounded, Left, new Vector2(12f, 0f), new Vector2(64f, 40f), Palette.Gold);
            key.pixelsPerUnitMultiplier = 1.6f;
            promptKey = UiKit.Label(key.transform, "", Center, Vector2.zero, new Vector2(64f, 40f), 24, TextAnchor.MiddleCenter, true, Palette.Ink);
            Destroy(promptKey.GetComponent<Shadow>());
            promptText = UiKit.Label(promptPill, "", Left, new Vector2(92f, 0f), new Vector2(700f, 50f), 25, TextAnchor.MiddleLeft, true);

            toastPill = UiKit.Panel(hud, "Toast", Top, new Vector2(0f, -200f), new Vector2(900f, 58f), UiKit.PanelColor).rectTransform;
            toastGroup = toastPill.gameObject.AddComponent<CanvasGroup>();
            toast = UiKit.Label(toastPill, "", Center, Vector2.zero, new Vector2(1200f, 50f), 26, TextAnchor.MiddleCenter, true);

            banner = UiKit.Rect(hud, "Banner", Center, new Vector2(0f, 190f), new Vector2(1500f, 200f));
            bannerGroup = banner.gameObject.AddComponent<CanvasGroup>();
            bannerGroup.alpha = 0f;
            var strip = UiKit.Image(banner, "Strip", UiKit.Vignette, Center, Vector2.zero, new Vector2(1500f, 170f), Color.clear);
            strip.enabled = false;
            bannerTitle = UiKit.Label(banner, "", Center, new Vector2(0f, 26f), new Vector2(1500f, 100f), 76, TextAnchor.MiddleCenter, true, Palette.Gold);
            Outline(bannerTitle, 4f);
            bannerSub = UiKit.Label(banner, "", Center, new Vector2(0f, -46f), new Vector2(1500f, 44f), 32, TextAnchor.MiddleCenter, true);
            Outline(bannerSub, 2.5f);

            crosshair = UiKit.Image(hud, "Crosshair", UiKit.Circle, Center, Vector2.zero, Vector2.one * 9f, Palette.Cream);
            marker = UiKit.Rect(hud, "Marker", Center, Vector2.zero, new Vector2(120f, 60f));
            var diamond = UiKit.Image(marker, "Diamond", UiKit.Rounded, Center, Vector2.zero, Vector2.one * 24f, Palette.Gold);
            diamond.pixelsPerUnitMultiplier = 5f;
            diamond.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            markerText = UiKit.Label(marker, "", Center, new Vector2(0f, -30f), new Vector2(120f, 26f), 19, TextAnchor.MiddleCenter, true, Palette.Gold);

            Outline(UiKit.Label(hud, "좌클릭 공격   Space 회피   F 축소   R 생물 기술\n1~6 소환   Q 되돌리기   E 상호작용", BottomRight,
                new Vector2(-32f, 32f), new Vector2(620f, 60f), 19, TextAnchor.LowerRight, false, Palette.Cream), 2f);
        }

        static void Outline(Text text, float width)
        {
            var o = text.gameObject.AddComponent<Outline>();
            o.effectColor = Palette.Ink;
            o.effectDistance = new Vector2(width, -width);
        }

        void BuildSlots()
        {
            var shelf = UiKit.Panel(hud, "Shelf", Bottom, new Vector2(0f, 24f), new Vector2(796f, 172f), UiKit.PanelColor, Palette.Gold.Alpha(0.5f));
            jarName = UiKit.Label(shelf.transform, "", Top, new Vector2(0f, -7f), new Vector2(760f, 28f), 20, TextAnchor.MiddleCenter, true, Palette.Gold);
            for (int i = 0; i < slots.Length; i++)
            {
                var panel = UiKit.Panel(shelf.transform, "Slot" + (i + 1), Bottom, new Vector2((i - 2.5f) * 127f, 12f), new Vector2(118f, 122f), UiKit.CardColor);
                var slot = new Slot { panel = panel };
                slot.portrait = UiKit.Portrait(panel.transform, null, Center, new Vector2(0f, 10f), 98f);
                slot.name = UiKit.Label(panel.transform, "", Bottom, new Vector2(0f, 14f), new Vector2(130f, 22f), 16, TextAnchor.MiddleCenter, true);
                slot.state = UiKit.Label(panel.transform, "", TopLeft, new Vector2(8f, -4f), new Vector2(70f, 26f), 19, TextAnchor.MiddleLeft, true, Palette.Gold);
                slot.hpBack = UiKit.Image(panel.transform, "HpBack", UiKit.Rounded, Bottom, new Vector2(0f, 7f), new Vector2(98f, 7f), Palette.Ink);
                slot.hp = UiKit.Image(panel.transform, "Hp", UiKit.Rounded, BottomLeft, new Vector2(10f, 7f), new Vector2(98f, 7f), Palette.Heal);
                slot.hpBack.pixelsPerUnitMultiplier = slot.hp.pixelsPerUnitMultiplier = 7f;
                slots[i] = slot;
            }
        }

        void BuildTitle()
        {
            title = UiKit.Stretch(canvas, "Title");
            var dim = UiKit.Stretch(title, "Dim").gameObject.AddComponent<Image>();
            dim.sprite = UiKit.Vignette;
            dim.color = Palette.Ink.Alpha(0.85f);
            titleLogo = UiKit.Rect(title, "Logo", Center, new Vector2(0f, 210f), new Vector2(1600f, 260f));
            var logo = UiKit.Label(titleLogo, "TINY WORLD", Center, new Vector2(0f, 20f), new Vector2(1600f, 200f), 168, TextAnchor.MiddleCenter, true);
            Outline(logo, 6f);
            var sub = UiKit.Label(titleLogo, "거대한 세상을 줄여, 유리병 속 나만의 작은 세계로", Center, new Vector2(0f, -104f), new Vector2(1500f, 50f), 36, TextAnchor.MiddleCenter, true, Palette.Gold);
            Outline(sub, 2.5f);
            UiKit.Button(title, "모험 시작", Bottom, new Vector2(0f, 250f), new Vector2(380f, 96f), Color.Lerp(Palette.Magic, Palette.Ink, 0.25f), () => GameManager.Instance.StartGame(), true, 38);
            var help = UiKit.Panel(title, "Help", Bottom, new Vector2(0f, 70f), new Vector2(1180f, 112f), UiKit.PanelColor);
            UiKit.Label(help.transform, "WASD 이동     마우스 시점     좌클릭 공격     Space 회피     E 상호작용\nF 축소 마법     1~6 생물 소환     R 생물 기술     Q 생물 되돌리기",
                Center, Vector2.zero, new Vector2(1140f, 100f), 25);
        }

        // ── 갱신 ─────────────────────────────────────────

        void Update()
        {
            var game = GameManager.Instance;
            hud.gameObject.SetActive(game.ShowHud);
            if (game.InTitle) titleLogo.localScale = Vector3.one * (1f + Mathf.Sin(Time.unscaledTime * 1.4f) * 0.012f);

            hurtAmount = Mathf.MoveTowards(hurtAmount, 0f, 2.2f * Time.unscaledDeltaTime);
            float low = game.ShowHud && game.player.HpRatio < 0.3f ? 0.32f + Mathf.Sin(Time.unscaledTime * 6f) * 0.12f : 0f;
            hurt.color = Palette.Danger.Alpha(Mathf.Max(hurtAmount * 0.6f, low));

            toastLeft -= Time.unscaledDeltaTime;
            toastGroup.alpha = Mathf.Clamp01(toastLeft * 3f);
            toastPill.localScale = Vector3.one * Ease.OutBack(Mathf.Clamp01((3.5f - toastLeft) * 5f));
            if (!game.ShowHud) return;

            objective.text = game.Objective;
            playerBar.fill.color = Color.Lerp(Palette.Danger, Palette.Heal, game.player.HpRatio * 1.6f - 0.3f);
            playerBar.Set(game.player.HpRatio, $"{Mathf.CeilToInt(game.player.Hp)} / {game.player.MaxHp:0}");
            UpdatePrompt(game.Prompt);
            UpdateAlly(game.Ally);
            UpdateSlots(game);
            UpdateEnemyBars(game);
            UpdateMarker(game);
        }

        // 안내 문구는 "키  설명" 형식이다.
        void UpdatePrompt(string prompt)
        {
            promptPill.gameObject.SetActive(!string.IsNullOrEmpty(prompt));
            if (string.IsNullOrEmpty(prompt)) return;
            int split = prompt.IndexOf("  ", System.StringComparison.Ordinal);
            promptKey.text = prompt.Substring(0, split);
            promptText.text = prompt.Substring(split + 2);
            promptPill.sizeDelta = new Vector2(promptText.preferredWidth + 124f, 60f);
        }

        void UpdateAlly(Creature ally)
        {
            allyCard.gameObject.SetActive(ally != null);
            if (ally == null) return;
            allyPortrait.texture = Portraits.Of(ally.Species.model);
            allyName.text = ally.Label;
            allyBar.Set(ally.HpRatio, $"{Mathf.CeilToInt(ally.Hp)} / {ally.MaxHp:0}");
            float ready = 1f - ally.SkillLeft / Creature.SkillCooldown;
            skillFill.rectTransform.sizeDelta = new Vector2(Mathf.Max(12f, 306f * ready), 28f);
            skillFill.color = ready >= 1f ? Color.Lerp(ElementChart.Color(ally.Element), Palette.Cream, 0.15f + Mathf.Sin(Time.unscaledTime * 6f) * 0.15f) : Palette.Magic.Alpha(0.5f);
            skillText.text = ready >= 1f ? $"R  {ElementChart.Name(ally.Element)}의 힘 준비 완료" : $"{Mathf.CeilToInt(ally.SkillLeft)}초";
        }

        void UpdateSlots(GameManager game)
        {
            var jar = game.InsideVivarium ? game.room.Current : game.Carried;
            jarName.text = $"{jar.Name}   {jar.Used}/{Vivarium.Capacity}";
            for (int i = 0; i < slots.Length; i++)
            {
                var slot = slots[i];
                int propIndex = i - jar.Creatures.Count;
                var creature = i < jar.Creatures.Count ? jar.Creatures[i] : null;
                var prop = creature == null && propIndex < jar.Props.Count ? jar.Props[propIndex] : null;
                bool egg = jar.Breeding != null && i == jar.Used - 1;
                bool active = creature != null && game.Ally != null && game.Ally.Instance == creature;

                GameObject model = creature != null ? creature.species.model : prop != null ? prop.model : egg ? jar.Breeding.model : null;
                if (slot.shown != model)
                {
                    slot.shown = model;
                    slot.pop = model != null ? 1f : 0f;
                    if (model != null) slot.portrait.texture = Portraits.Of(model);
                }
                slot.pop = Mathf.MoveTowards(slot.pop, 0f, 3f * Time.unscaledDeltaTime);
                slot.panel.transform.localScale = Vector3.one * (1f + Mathf.Sin(slot.pop * Mathf.PI) * 0.22f + (active ? 0.07f : 0f));

                slot.portrait.enabled = model != null;
                slot.portrait.color = creature != null && creature.Fainted ? Palette.StoneDark : egg ? Palette.Magic.Alpha(0.45f) : Color.white;
                slot.hpBack.enabled = slot.hp.enabled = creature != null;
                Element element = creature != null ? creature.species.element : prop != null ? prop.element : Element.None;
                slot.panel.color = model == null ? Palette.Ink.Alpha(0.55f) : Color.Lerp(Palette.Ink, ElementChart.Color(element), active ? 0.75f : 0.4f);
                slot.name.text = creature != null ? creature.species.displayName : prop != null ? prop.displayName : egg ? "알" : "";
                slot.state.text = creature != null ? (i + 1).ToString() : egg ? Mathf.CeilToInt(jar.BreedLeft) + "초" : "";
                if (creature == null) continue;
                slot.hp.rectTransform.sizeDelta = new Vector2(Mathf.Max(6f, 98f * creature.hpRatio), 7f);
                slot.hp.color = creature.hpRatio < 0.3f ? Palette.Danger : Palette.Heal;
            }
        }

        void UpdateEnemyBars(GameManager game)
        {
            var boss = game.boss;
            bool fighting = boss != null && boss.Engaged;
            bossBar.root.gameObject.SetActive(fighting);
            shieldBar.root.gameObject.SetActive(fighting && boss.HasShield);
            if (fighting)
            {
                bossBar.Set(boss.HpRatio, boss.Weakened ? "고대 거인   F로 줄이세요!" : "고대 거인");
                shieldBar.fill.color = ElementChart.Color(boss.ShieldElement);
                shieldBar.Set(boss.ShieldRatio, $"{ElementChart.Name(boss.ShieldElement)} 보호막   {ElementChart.Name(ElementChart.CounterOf(boss.ShieldElement))} 생물로 파괴");
            }

            var target = game.InsideVivarium || !game.CanControl ? null : game.player.AimedEnemy();
            crosshair.color = target != null ? Palette.Danger : Palette.Cream;
            crosshair.rectTransform.sizeDelta = Vector2.one * (target != null ? 14f : 9f);
            bool show = target != null && !(target is Boss);
            targetBar.root.gameObject.SetActive(show);
            if (!show) return;
            bool capturable = target.HpRatio <= Creature.CaptureHpRatio;
            targetBar.fill.color = capturable ? Palette.Magic : ElementChart.Color(target.Element);
            targetBar.Set(target.HpRatio, target.Label);
            targetTag.text = capturable ? "지금 축소할 수 있습니다!" : $"{ElementChart.Name(target.Element)} 속성   약점 {ElementChart.Name(ElementChart.CounterOf(target.Element))}";
        }

        /// 목표 방향 표시. 화면 밖이면 가장자리에 붙는다.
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
            marker.anchoredPosition = Vector2.Scale(p / scale, canvas.rect.size) + Vector2.up * (Mathf.Sin(Time.unscaledTime * 4f) * 5f);
            markerText.text = $"{Vector3.Distance(point.Value, game.player.transform.position):0}m";
        }

        // ── 알림 ─────────────────────────────────────────

        public void HurtFlash() => hurtAmount = 1f;

        public void Toast(string message)
        {
            toast.text = message;
            toastPill.sizeDelta = new Vector2(toast.preferredWidth + 70f, 58f);
            toastLeft = 3.5f;
        }

        /// 큰 사건: 수호자 처치, 관문, 보호막 파괴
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
            yield return Ease.Tween(0.4f, t => banner.localScale = Vector3.one * Ease.OutBack(t));
            yield return new WaitForSecondsRealtime(1.9f);
            yield return Ease.Tween(0.3f, t => bannerGroup.alpha = 1f - t);
        }

        /// 포획 카드가 오른쪽에서 들어왔다 나간다.
        public void ShowCapture(CreatureInstance creature)
        {
            if (captureRoutine != null) StopCoroutine(captureRoutine);
            if (captureCard != null) Destroy(captureCard.gameObject);
            captureRoutine = StartCoroutine(CaptureRoutine(creature));
        }

        IEnumerator CaptureRoutine(CreatureInstance creature)
        {
            Color color = ElementChart.Color(creature.species.element);
            var card = UiKit.Panel(hud, "CaptureCard", Right, Vector2.zero, new Vector2(360f, 420f), Color.Lerp(Palette.Ink, color, 0.35f).Alpha(0.95f), Palette.Gold).rectTransform;
            captureCard = card;
            var glow = UiKit.Image(card, "Glow", UiKit.Circle, Center, new Vector2(0f, 48f), Vector2.one * 230f, color.Alpha(0.55f));
            UiKit.Label(card, "포획 성공!", Top, new Vector2(0f, -16f), new Vector2(340f, 44f), 32, TextAnchor.MiddleCenter, true, Palette.Gold);
            var portrait = UiKit.Portrait(card, creature.species.model, Center, new Vector2(0f, 44f), 250f);
            UiKit.Label(card, creature.species.displayName, Bottom, new Vector2(0f, 72f), new Vector2(340f, 44f), 34, TextAnchor.MiddleCenter, true);
            UiKit.Label(card, $"{ElementChart.Name(creature.species.element)} 속성   잠재력 {creature.potential:0.00}", Bottom, new Vector2(0f, 32f), new Vector2(340f, 32f), 22);
            yield return Ease.Tween(0.45f, t =>
            {
                card.anchoredPosition = new Vector2(Mathf.LerpUnclamped(420f, -36f, Ease.OutBack(t)), 40f);
                portrait.transform.localScale = Vector3.one * Ease.OutBack(Mathf.Clamp01(t * 1.3f - 0.3f));
            });
            yield return Ease.Tween(2.1f, t => glow.transform.localScale = Vector3.one * (1f + Mathf.Sin(t * 14f) * 0.05f));
            yield return Ease.Tween(0.3f, t => card.anchoredPosition = new Vector2(Mathf.Lerp(-36f, 420f, t * t), 40f));
            Destroy(card.gameObject);
        }

        public IEnumerator Fade(float to)
        {
            float from = fade.color.a;
            yield return Ease.Tween(0.35f, t => fade.color = Palette.Ink.Alpha(Mathf.Lerp(from, to, t)));
        }

        public void HideTitle() => StartCoroutine(HideTitleRoutine());

        IEnumerator HideTitleRoutine()
        {
            var group = title.gameObject.AddComponent<CanvasGroup>();
            group.interactable = group.blocksRaycasts = false;
            yield return Ease.Tween(0.5f, t => { group.alpha = 1f - t; title.localScale = Vector3.one * (1f + t * 0.15f); });
            title.gameObject.SetActive(false);
        }

        public void ShowEnding()
        {
            var game = GameManager.Instance;
            var ending = UiKit.Panel(canvas, "Ending", Bottom, new Vector2(0f, 44f), new Vector2(1240f, 310f), Palette.Ink.Alpha(0.88f), Palette.Gold.Alpha(0.8f)).rectTransform;
            UiKit.Label(ending, "당신의 작은 세계가 완성되었습니다", Top, new Vector2(0f, -26f), new Vector2(1200f, 70f), 52, TextAnchor.MiddleCenter, true, Palette.Gold);
            string[] names = { "잡은 생물", "담은 환경물", "태어난 생물", "비바리움", "플레이 시간" };
            string[] values = { game.CreaturesCaught.ToString(), game.PropsCaught.ToString(), game.Births.ToString(), game.Jars.Count.ToString(), $"{(int)game.PlayTime / 60}:{(int)game.PlayTime % 60:00}" };
            for (int i = 0; i < names.Length; i++)
            {
                float x = (i - 2) * 225f;
                UiKit.Label(ending, values[i], Top, new Vector2(x, -104f), new Vector2(220f, 50f), 42, TextAnchor.MiddleCenter, true);
                UiKit.Label(ending, names[i], Top, new Vector2(x, -154f), new Vector2(220f, 30f), 21, TextAnchor.MiddleCenter, false, Palette.Cream.Alpha(0.8f));
            }
            UiKit.Button(ending, "처음부터 다시", Bottom, new Vector2(0f, 26f), new Vector2(300f, 72f), Color.Lerp(Palette.Magic, Palette.Ink, 0.25f), game.Restart, true, 28);
            StartCoroutine(Ease.Tween(0.6f, t => ending.anchoredPosition = new Vector2(0f, Mathf.LerpUnclamped(-340f, 44f, Ease.OutBack(t)))));
        }

        // ── 비바리움 관리 ─────────────────────────────────

        public void OpenMenu(Vivarium jar)
        {
            shownJar = jar;
            menu.gameObject.SetActive(true);
            RefreshMenu();
            StartCoroutine(Ease.Tween(0.22f, t => menu.localScale = Vector3.one * Mathf.LerpUnclamped(0.85f, 1f, Ease.OutBack(t))));
        }

        public void CloseMenu() => menu.gameObject.SetActive(false);

        public void RefreshMenu()
        {
            if (!menu.gameObject.activeSelf) return;
            var game = GameManager.Instance;
            if (menuBody != null) Destroy(menuBody.gameObject);
            menuBody = UiKit.Rect(menu, "Body", Center, Vector2.zero, menu.sizeDelta);

            UiKit.Label(menuBody, "비바리움", TopLeft, new Vector2(48f, -30f), new Vector2(340f, 56f), 44, TextAnchor.MiddleLeft, true, Palette.Gold);
            for (int i = 0; i < game.Jars.Count; i++)
            {
                var jar = game.Jars[i];
                Color theme = ElementChart.Color(jar.Theme);
                var button = UiKit.Button(menuBody, "", TopLeft, new Vector2(48f, -110f - i * 104f), new Vector2(330f, 92f),
                    jar == shownJar ? Color.Lerp(Palette.Ink, theme, 0.6f) : UiKit.CardColor, () => { shownJar = jar; RefreshMenu(); });
                UiKit.Image(button.transform, "Theme", UiKit.Circle, Left, new Vector2(16f, 0f), Vector2.one * 44f, theme);
                UiKit.Label(button.transform, jar.Name, TopLeft, new Vector2(74f, -14f), new Vector2(250f, 32f), 25, TextAnchor.MiddleLeft, true);
                UiKit.Label(button.transform, $"{jar.Used}/{Vivarium.Capacity}칸" + (jar == game.Carried ? "   휴대 중" : ""), TopLeft, new Vector2(74f, -48f), new Vector2(250f, 28f), 20, TextAnchor.MiddleLeft, false, Palette.Gold);
            }

            string effect = shownJar.Theme == Element.None ? "환경물을 넣어 같은 속성 생물을 강화하세요" : $"{ElementChart.Name(shownJar.Theme)} 생물의 체력과 공격 +{Vivarium.ThemeBonus * 100f:0}%";
            UiKit.Label(menuBody, effect, TopLeft, new Vector2(420f, -40f), new Vector2(1000f, 40f), 25, TextAnchor.MiddleLeft);

            int cell = 0;
            foreach (var c in shownJar.Creatures.ToList())
            {
                float bonus = (shownJar.BonusFor(c.species.element) - 1f) * 100f;
                AddCard(cell++, c.species.model, c.species.element, c.Label,
                    $"공격 {shownJar.AttackOf(c):0}   체력 {shownJar.MaxHpOf(c) * c.hpRatio:0}/{shownJar.MaxHpOf(c):0}\n잠재력 {c.potential:0.00}   환경 +{bonus:0}%",
                    to => game.MoveCreature(c, shownJar, to), () => game.Release(c, shownJar));
            }
            foreach (var p in shownJar.Props.ToList())
                AddCard(cell++, p.model, p.element, p.displayName, $"{ElementChart.Name(p.element)} 생물\n체력과 공격 +{p.bonus * 100f:0}%",
                    to => game.MoveProp(p, shownJar, to), () => game.Release(p, shownJar));
            if (shownJar.Breeding != null)
                AddCard(cell++, shownJar.Breeding.model, shownJar.Breeding.element, shownJar.Breeding.displayName + "의 알", "곧 태어납니다", null, null);
            while (cell < Vivarium.Capacity) AddCard(cell++, null, Element.None, "", "빈칸", null, null);

            BuildMenuActions(game);
        }

        void AddCard(int index, GameObject model, Element element, string heading, string detail, System.Func<Vivarium, bool> move, System.Action release)
        {
            var position = new Vector2(420f + index % 3 * 368f, -96f - index / 3 * 316f);
            Color color = ElementChart.Color(element);
            var card = UiKit.Panel(menuBody, "Card", TopLeft, position, new Vector2(354f, 302f), model == null ? Palette.Ink.Alpha(0.5f) : Color.Lerp(Palette.Ink, color, 0.28f), model == null ? Palette.Magic.Alpha(0.2f) : color.Alpha(0.8f)).transform;
            if (model == null)
            {
                UiKit.Label(card, detail, Center, Vector2.zero, new Vector2(300f, 40f), 22, TextAnchor.MiddleCenter, false, Palette.Cream.Alpha(0.35f));
                return;
            }
            UiKit.Image(card, "Glow", UiKit.Circle, Top, new Vector2(0f, -12f), Vector2.one * 132f, color.Alpha(0.35f));
            UiKit.Portrait(card, model, Top, new Vector2(0f, -4f), 146f);
            UiKit.Label(card, heading, Top, new Vector2(0f, -146f), new Vector2(340f, 32f), 25, TextAnchor.MiddleCenter, true);
            UiKit.Label(card, detail, Top, new Vector2(0f, -180f), new Vector2(340f, 56f), 19, TextAnchor.UpperCenter, false, Palette.Cream.Alpha(0.9f));
            if (release == null) return;

            UiKit.Button(card, "놓아주기", BottomRight, new Vector2(-12f, 12f), new Vector2(104f, 42f), Color.Lerp(Palette.Danger, Palette.Ink, 0.45f), () => release(), true, 18);
            float x = 12f;
            foreach (var jar in GameManager.Instance.Jars)
            {
                if (jar == shownJar) continue;
                string label = "→" + (jar.Theme == Element.None ? "첫" : ElementChart.Name(jar.Theme));
                UiKit.Button(card, label, BottomLeft, new Vector2(x, 12f), new Vector2(54f, 42f), Color.Lerp(ElementChart.Color(jar.Theme), Palette.Ink, 0.4f), () => move(jar), !jar.IsFull, 17);
                x += 57f;
            }
        }

        void BuildMenuActions(GameManager game)
        {
            float x = 420f;
            foreach (var species in shownJar.Creatures.Select(c => c.species).Distinct().Where(shownJar.CanBreed).ToList())
            {
                UiKit.Button(menuBody, $"번식  {species.displayName}", BottomLeft, new Vector2(x, 32f), new Vector2(270f, 76f), Color.Lerp(Palette.Fire, Palette.Magic, 0.55f),
                    () => { shownJar.StartBreeding(species); RefreshMenu(); });
                x += 282f;
            }
            if (!game.InsideVivarium)
            {
                UiKit.Button(menuBody, "안으로 들어가기", BottomLeft, new Vector2(48f, 118f), new Vector2(330f, 76f), Color.Lerp(Palette.Magic, Palette.Ink, 0.2f), () => game.EnterVivarium(shownJar), true, 27);
                UiKit.Button(menuBody, "들고 가기", BottomLeft, new Vector2(48f, 32f), new Vector2(330f, 76f), Color.Lerp(Palette.Leaf, Palette.Ink, 0.35f),
                    () => { game.Carry(shownJar); RefreshMenu(); }, shownJar != game.Carried, 27);
            }
            UiKit.Button(menuBody, "닫기", BottomRight, new Vector2(-40f, 32f), new Vector2(170f, 76f), UiKit.CardColor, game.CloseMenu);
        }
    }
}
