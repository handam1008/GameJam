using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace TinyPalworld
{
    /// <summary>HUD와 비바리움 화면. 전부 코드로 생성합니다(프로토타입용).</summary>
    public class GameUI : MonoBehaviour
    {
        const string Ink = "#24352E", Cream = "#FFF8E7", Green = "#4E9A57", Sand = "#EADFC4", Dim = "#6E7B70";

        Font font;
        Sprite round;
        RectTransform canvas, hud, popups, panel, content;
        Text goalText, matText, weaponText, netText, prompt, toast, targetName, bannerTitle, bannerSub, compass;
        Image hpFill, targetFill, hurt, cross;
        RectTransform targetBox, bannerBox;
        readonly Text[] slotText = new Text[Db.QuickSlots];
        readonly Image[] slotFill = new Image[Db.QuickSlots], slotBack = new Image[Db.QuickSlots];
        readonly List<Action> live = new List<Action>(); // 열려 있는 화면에서 매 프레임 갱신할 항목
        readonly List<(Text t, Vector3 pos, float born)> pops = new List<(Text, Vector3, float)>();
        float toastT, bannerT;

        // ---------- 생성 도우미 ----------
        static Color C(string hex, float a = 1) { var c = Shapes.Hex(hex); c.a = a; return c; }

        RectTransform Rect(Transform parent, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size, string name = "Rect")
        {
            var r = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            r.SetParent(parent, false);
            r.anchorMin = r.anchorMax = anchor; r.pivot = pivot; r.anchoredPosition = pos; r.sizeDelta = size;
            return r;
        }

        Image Box(Transform parent, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size, Color color, bool ray = false)
        {
            var i = Rect(parent, anchor, pivot, pos, size, "Box").gameObject.AddComponent<Image>();
            i.sprite = round; i.type = Image.Type.Sliced; i.color = color; i.raycastTarget = ray;
            return i;
        }

        Text Label(Transform parent, string s, int size, Color color, TextAnchor align, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 box, bool shadow = false)
        {
            var t = Rect(parent, anchor, pivot, pos, box, "Text").gameObject.AddComponent<Text>();
            t.font = font; t.text = s; t.fontSize = size; t.color = color; t.alignment = align; t.raycastTarget = false; t.supportRichText = true;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            if (shadow) { var o = t.gameObject.AddComponent<Outline>(); o.effectColor = new Color(0.08f, 0.14f, 0.12f, 0.85f); o.effectDistance = new Vector2(1.6f, -1.6f); }
            return t;
        }

        static readonly Vector2 TL = new Vector2(0, 1), TR = Vector2.one, BL = Vector2.zero, BR = new Vector2(1, 0), MC = new Vector2(.5f, .5f), TC = new Vector2(.5f, 1), BC = new Vector2(.5f, 0);

        Button Btn(Transform parent, string s, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size, Action click, bool enabled = true, string hex = Green, int fontSize = 22)
        {
            var bg = Box(parent, anchor, pivot, pos, size, enabled ? C(hex) : C("#B9BDB0"), true);
            var b = bg.gameObject.AddComponent<Button>();
            b.interactable = enabled;
            b.onClick.AddListener(() => { Sfx.Play("click"); click(); });
            Label(bg.transform, s, fontSize, enabled ? C(hex == Sand ? Ink : Cream) : C(Dim), TextAnchor.MiddleCenter, MC, MC, Vector2.zero, size);
            return b;
        }

        Image Bar(Transform parent, Vector2 pos, Vector2 size, string hex, Vector2 anchor)
        {
            var back = Box(parent, anchor, anchor, pos, size, new Color(0.1f, 0.15f, 0.13f, 0.75f));
            var f = Rect(back.transform, BL, BL, Vector2.zero, Vector2.zero, "Fill").gameObject.AddComponent<Image>();
            f.color = C(hex); f.raycastTarget = false;
            f.rectTransform.anchorMax = Vector2.one;
            f.rectTransform.offsetMin = new Vector2(3, 3); f.rectTransform.offsetMax = new Vector2(-3, -3);
            return f;
        }

        static void Fill(Image f, float k)
        {
            f.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(k), 1);
            f.enabled = k > 0.02f;
        }

        static string HpHex(float k) => k > 0.5f ? "#6CC95E" : k > 0.25f ? "#F2B84B" : "#E8604C";

        static Sprite RoundSprite()
        {
            const int n = 32; const float r = 11;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float dx = Mathf.Max(0, Mathf.Abs(x + 0.5f - n / 2f) - (n / 2f - r)), dy = Mathf.Max(0, Mathf.Abs(y + 0.5f - n / 2f) - (n / 2f - r));
                    tex.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(r - Mathf.Sqrt(dx * dx + dy * dy) + 0.5f)));
                }
            tex.Apply();
            return Sprite.Create(tex, new UnityEngine.Rect(0, 0, n, n), Vector2.one * 0.5f, 100, 0, SpriteMeshType.FullRect, Vector4.one * 12);
        }

        // ---------- HUD ----------
        public void Build()
        {
            font = Font.CreateDynamicFontFromOSFont(new[] { "Malgun Gothic", "Apple SD Gothic Neo", "Noto Sans CJK KR" }, 24);
            round = RoundSprite();
            var c = gameObject.AddComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            var sc = gameObject.AddComponent<CanvasScaler>();
            sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = new Vector2(1920, 1080); sc.matchWidthOrHeight = 0.5f;
            gameObject.AddComponent<GraphicRaycaster>();
            canvas = (RectTransform)transform;
            if (!EventSystem.current)
            {
                var es = new GameObject("EventSystem", typeof(EventSystem));
                es.AddComponent<InputSystemUIInputModule>().AssignDefaultActions();
            }

            hud = Full("HUD"); popups = Full("Popups");
            var dark = new Color(0.1f, 0.16f, 0.14f, 0.72f);

            // 목표
            var g = Box(hud, TL, TL, new Vector2(28, -28), new Vector2(620, 104), dark);
            Label(g.transform, "목표", 20, C("#FFE066"), TextAnchor.UpperLeft, TL, TL, new Vector2(20, -10), new Vector2(200, 28));
            goalText = Label(g.transform, "", 22, C(Cream), TextAnchor.UpperLeft, TL, TL, new Vector2(20, -38), new Vector2(584, 60));
            // 재료
            var m = Box(hud, TR, TR, new Vector2(-28, -28), new Vector2(230, 338), dark);
            matText = Label(m.transform, "", 22, C(Cream), TextAnchor.UpperLeft, TL, TL, new Vector2(20, -14), new Vector2(195, 310));
            matText.lineSpacing = 1.12f;
            // 나침반
            compass = Label(hud, "", 24, C(Cream), TextAnchor.UpperCenter, TC, TC, new Vector2(0, -24), new Vector2(500, 30), true);
            // 체력 / 무기
            hpFill = Bar(hud, new Vector2(28, 28), new Vector2(420, 34), "#6CC95E", BL);
            weaponText = Label(hud, "", 26, C(Cream), TextAnchor.LowerLeft, BL, BL, new Vector2(32, 72), new Vector2(520, 36), true);
            netText = Label(hud, "", 26, C("#FFE066"), TextAnchor.LowerLeft, BL, BL, new Vector2(32, 108), new Vector2(420, 36), true);
            // 파티
            for (int i = 0; i < Db.QuickSlots; i++)
            {
                slotBack[i] = Box(hud, BR, BR, new Vector2(-28, 28 + (Db.QuickSlots - 1 - i) * 84), new Vector2(330, 74), dark);
                slotText[i] = Label(slotBack[i].transform, "", 22, C(Cream), TextAnchor.UpperLeft, TL, TL, new Vector2(16, -9), new Vector2(300, 30));
                slotFill[i] = Bar(slotBack[i].transform, new Vector2(14, 10), new Vector2(302, 16), "#6CC95E", BL);
            }
            // 조준 대상
            targetBox = Rect(hud, TC, TC, new Vector2(0, -66), new Vector2(520, 70));
            targetName = Label(targetBox, "", 24, C(Cream), TextAnchor.UpperCenter, TC, TC, Vector2.zero, new Vector2(700, 32), true);
            targetFill = Bar(targetBox, new Vector2(0, -36), new Vector2(360, 18), "#E8604C", TC);
            cross = Box(hud, MC, MC, Vector2.zero, new Vector2(10, 10), C(Cream));
            prompt = Label(hud, "", 28, C("#FFE066"), TextAnchor.MiddleCenter, BC, BC, new Vector2(0, 190), new Vector2(900, 40), true);
            Label(hud, "WASD 이동 · Shift 달리기 · Space 점프 · 좌클릭 공격 · 우클릭 그물 · E 채집 · 1~3 소환 · F 공격 지시 · 휠 무기 · <b>Tab 비바리움</b>", 19, C(Cream, 0.9f), TextAnchor.LowerCenter, BC, BC, new Vector2(0, 24), new Vector2(1180, 28), true);

            var hurtRect = Full("Hurt");
            hurt = hurtRect.gameObject.AddComponent<Image>(); hurt.color = Color.clear; hurt.raycastTarget = false;

            panel = Full("Panel");
            toast = Label(canvas, "", 26, C(Cream), TextAnchor.MiddleCenter, BC, BC, new Vector2(0, 240), new Vector2(1200, 40), true);
            bannerBox = Rect(canvas, MC, MC, new Vector2(0, 200), new Vector2(1000, 160));
            bannerTitle = Label(bannerBox, "", 58, C("#FFE066"), TextAnchor.MiddleCenter, MC, MC, new Vector2(0, 30), new Vector2(1000, 80), true);
            bannerSub = Label(bannerBox, "", 28, C(Cream), TextAnchor.MiddleCenter, MC, MC, new Vector2(0, -32), new Vector2(1000, 40), true);
            bannerBox.gameObject.SetActive(false);
            OnMode();
        }

        RectTransform Full(string name)
        {
            var r = Rect(canvas, BL, MC, Vector2.zero, Vector2.zero, name);
            r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero;
            return r;
        }

        public void Toast(string s) { toast.text = s; toastT = 3.2f; }
        public void Hurt() => hurt.color = new Color(0.9f, 0.15f, 0.1f, 0.35f);
        public void Banner(string title, string sub) { bannerTitle.text = title; bannerSub.text = sub; bannerT = 3.5f; }

        public void Popup(Vector3 world, string s, string hex)
        {
            var t = Label(popups, s, 28, C(hex), TextAnchor.MiddleCenter, BL, MC, Vector2.zero, new Vector2(500, 40), true);
            pops.Add((t, world, Time.unscaledTime));
        }


        void LateUpdate()
        {
            var g = Game.I; var p = g.player;
            float dt = Time.unscaledDeltaTime;
            goalText.text = g.GoalText;
            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < Db.MatCount; i++) sb.Append($"<color={Db.MatHex[i]}>●</color> {Db.MatNames[i]}  <b>{Mathf.FloorToInt(g.mats[i] + 0.001f)}</b>\n");
            matText.text = sb.ToString();
            Fill(hpFill, p.hp / Player.MaxHp); hpFill.color = C(HpHex(p.hp / Player.MaxHp));
            weaponText.text = $"{Db.Weapons[g.weapon].name}  <size=20>공격 {Db.Weapons[g.weapon].damage}</size>";
            netText.text = $"그물 {g.nets}";

            for (int i = 0; i < Db.QuickSlots; i++)
            {
                var pal = g.quick[i];
                bool on = pal != null && g.ally && g.ally.pal == pal;
                slotBack[i].color = on ? new Color(0.2f, 0.45f, 0.35f, 0.9f) : new Color(0.1f, 0.16f, 0.14f, 0.72f);
                slotText[i].text = pal == null ? $"<b>{i + 1}</b>  <color=#9FB0A5>비어 있음</color>" : $"<b>{i + 1}</b>  {pal.species.name} Lv.{pal.level}{(pal.down ? "  <color=#FF9C8A>회복 중</color>" : on ? "  <color=#FFE066>동행</color>" : "")}";
                slotFill[i].transform.parent.gameObject.SetActive(pal != null);
                if (pal != null) { Fill(slotFill[i], pal.hp / pal.MaxHp); slotFill[i].color = C(HpHex(pal.hp / pal.MaxHp)); }
            }

            var a = p.aimed;
            targetBox.gameObject.SetActive(a);
            cross.color = a ? C("#FFE066") : C(Cream, 0.85f);
            if (a)
            {
                float ch = a.CatchChance();
                string hex = ch > 0.6f ? "#8BE07A" : ch > 0.3f ? "#FFD84D" : "#FF9C8A";
                targetName.text = $"{(g.dex.Contains(a.pal.species.id) ? "" : "<color=#FFE066>NEW</color> ")}{a.pal.species.name} Lv.{a.pal.level}   <color={hex}>포획 {ch * 100:0}%</color>";
                Fill(targetFill, a.pal.hp / a.pal.MaxHp);
            }
            prompt.text = p.interact;

            string[] dirs = { "북", "북동", "동", "남동", "남", "남서", "서", "북서" };
            compass.text = $"{Db.BiomeNames[(int)World.BiomeAt(p.transform.position)]}   |   {dirs[Mathf.RoundToInt(Mathf.Repeat(p.yaw, 360) / 45f) % 8]}쪽을 보는 중";

            toastT -= dt;
            toast.color = C(Cream, Mathf.Clamp01(toastT * 2));
            toast.gameObject.SetActive(toastT > 0);
            bannerT -= dt;
            bannerBox.gameObject.SetActive(bannerT > 0);
            bannerBox.localScale = Vector3.one * Mathf.Lerp(1, 1.25f, Mathf.Clamp01((bannerT - 3.2f) / 0.3f));
            hurt.color = Color.Lerp(hurt.color, Color.clear, 6 * dt);

            for (int i = pops.Count - 1; i >= 0; i--)
            {
                var (t, pos, born) = pops[i];
                float k = (Time.unscaledTime - born) / 1.1f;
                var sp = p.cam.WorldToScreenPoint(pos + Vector3.up * k * 1.2f);
                if (k >= 1) { Destroy(t.gameObject); pops.RemoveAt(i); continue; }
                t.enabled = sp.z > 0;
                t.rectTransform.anchoredPosition = new Vector2(sp.x / Mathf.Max(1, p.cam.pixelWidth) * canvas.rect.width, sp.y / Mathf.Max(1, p.cam.pixelHeight) * canvas.rect.height);
                var c = t.color; c.a = Mathf.Clamp01((1 - k) * 2.5f); t.color = c;
                t.transform.localScale = Vector3.one * Mathf.Lerp(1.5f, 1, k * 6);
            }
            foreach (var act in live) act();
        }

        // ---------- 비바리움(=인벤토리) 화면 ----------
        int rightTab;
        Pal selected;
        readonly Dictionary<string, float> scrolls = new Dictionary<string, float>();
        static readonly Tool[] ToolOrder = { Tool.Move, Tool.Collect, Tool.Dig, Tool.Suck, Tool.Smooth };
        static readonly string[] ToolNames = { "옮기기", "회수", "파기", "빨아들이기", "고르기" };

        public void OnMode()
        {
            var mode = Game.I.mode;
            hud.gameObject.SetActive(mode == Mode.Play);
            panel.gameObject.SetActive(mode == Mode.Panel);
            Rebuild();
        }

        static void Clear(Transform t) { foreach (Transform c in t) { c.gameObject.SetActive(false); Destroy(c.gameObject); } }

        public void Rebuild()
        {
            live.Clear();
            Clear(panel);
            if (Game.I.mode != Mode.Panel) return;
            if (selected == null || !Game.I.pals.Contains(selected)) selected = Game.I.pals.Count > 0 ? Game.I.pals[0] : null;
            BuildPals(Side(false));
            BuildBag(Side(true));
            BuildTools();
        }

        Transform Side(bool right)
        {
            var r = Rect(panel, right ? BR : BL, right ? BR : BL, new Vector2(right ? -20 : 20, 20), new Vector2(430, 0), right ? "Right" : "Left");
            r.anchorMin = new Vector2(right ? 1 : 0, 0); r.anchorMax = new Vector2(right ? 1 : 0, 1);
            r.offsetMin = new Vector2(r.offsetMin.x, 20); r.offsetMax = new Vector2(r.offsetMax.x, -20);
            var i = r.gameObject.AddComponent<Image>();
            i.sprite = round; i.type = Image.Type.Sliced; i.color = C(Cream, 0.96f);
            return r;
        }

        RectTransform Scroll(Transform w, string key, float top, float bottom, Vector2 cell, float gap)
        {
            var view = Rect(w, BL, TL, Vector2.zero, Vector2.zero, "View");
            view.anchorMin = Vector2.zero; view.anchorMax = Vector2.one;
            view.offsetMin = new Vector2(18, bottom); view.offsetMax = new Vector2(-18, -top);
            view.gameObject.AddComponent<RectMask2D>();
            view.gameObject.AddComponent<Image>().color = Color.clear;
            content = Rect(view, TL, TL, new Vector2(0, scrolls.TryGetValue(key, out var y) ? y : 0), new Vector2(394, 100), "Content");
            var grid = content.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = cell; grid.spacing = new Vector2(gap, gap);
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var s = view.gameObject.AddComponent<ScrollRect>();
            s.content = content; s.viewport = view; s.horizontal = false; s.scrollSensitivity = 30; s.movementType = ScrollRect.MovementType.Clamped;
            var c = content;
            s.onValueChanged.AddListener(_ => scrolls[key] = c.anchoredPosition.y);
            return content;
        }

        Button Cell(Transform parent, Action click)
        {
            var bg = Box(parent, TL, TL, Vector2.zero, Vector2.zero, C("#F1E6C8"), true);
            var b = bg.gameObject.AddComponent<Button>();
            b.onClick.AddListener(() => { Sfx.Play("click"); click(); });
            return b;
        }

        void Icon(Transform parent, Texture tex, Vector2 anchor, Vector2 pos, float size)
        {
            var i = Rect(parent, anchor, anchor, pos, new Vector2(size, size), "Icon").gameObject.AddComponent<RawImage>();
            i.texture = tex; i.raycastTarget = false;
        }

        static string Status(Pal pal)
        {
            var g = Game.I;
            if (g.ally && g.ally.pal == pal) return "<color=#C2701F>밖에 나와 있음</color>";
            if (pal.down) return "<color=#C0392B>쓰러짐 · 회복 중</color>";
            return pal.hp < pal.MaxHp ? "회복 중" : "재료 모으는 중";
        }

        // 왼쪽: 비바리움에 사는 생물
        void BuildPals(Transform w)
        {
            var g = Game.I;
            int next = g.vivarium.level + 1 < Db.VivariumLevels.Length ? Db.VivariumLevels[g.vivarium.level + 1] : 0;
            Label(w, "내 비바리움", 32, C(Ink), TextAnchor.MiddleLeft, TL, TL, new Vector2(20, -14), new Vector2(260, 42));
            Label(w, $"Lv.{g.vivarium.level + 1} · 생물 {g.pals.Count}마리{(next > 0 ? $" · {next - g.pals.Count}마리 더 모으면 커짐" : " · 최대 크기")}", 18, C(Dim), TextAnchor.MiddleLeft, TL, TL, new Vector2(20, -56), new Vector2(390, 26));
            Btn(w, "닫기 Tab", TR, TR, new Vector2(-18, -16), new Vector2(112, 40), () => g.SetMode(Mode.Play), true, Sand, 19);

            for (int i = 0; i < Db.QuickSlots; i++)
            {
                int k = i; var pal = g.quick[i];
                var c = Box(w, TL, TL, new Vector2(18 + i * 134, -92), new Vector2(126, 92), C(pal != null && pal == selected ? "#CDE8B5" : "#E3F0D8"), true);
                c.gameObject.AddComponent<Button>().onClick.AddListener(() => { if (g.quick[k] == null) { if (selected != null) g.AssignQuick(k, selected); } else selected = g.quick[k]; Rebuild(); });
                if (pal != null) Icon(c.transform, Icons.Creature(pal.species.id), MC, new Vector2(0, 8), 62);
                Label(c.transform, $"<b>{i + 1}</b>", 20, C(Ink), TextAnchor.UpperLeft, TL, TL, new Vector2(9, -5), new Vector2(40, 26));
                Label(c.transform, pal != null ? pal.species.name : "빈 칸", 15, C(pal != null ? Ink : Dim), TextAnchor.LowerCenter, BC, BC, new Vector2(0, 4), new Vector2(120, 20));
            }

            var list = Scroll(w, "pals", 196, 246, new Vector2(394, 66), 8);
            foreach (var q in g.pals)
            {
                var pal = q;
                var row = Cell(list, () => { selected = pal; Rebuild(); }).transform;
                if (pal == selected) row.GetComponent<Image>().color = C("#CDE8B5");
                Icon(row, Icons.Creature(pal.species.id), new Vector2(0, .5f), new Vector2(8, 0), 52);
                int slot = Array.IndexOf(g.quick, pal);
                Label(row, $"{pal.species.name} <size=16>Lv.{pal.level}{(slot >= 0 ? $"  [{slot + 1}]" : "")}</size>", 21, C(Ink), TextAnchor.MiddleLeft, TL, TL, new Vector2(70, -6), new Vector2(200, 28));
                var st = Label(row, "", 16, C(Dim), TextAnchor.MiddleRight, TR, TR, new Vector2(-12, -7), new Vector2(180, 26));
                var bar = Bar(row, new Vector2(70, 10), new Vector2(312, 14), "#6CC95E", BL);
                live.Add(() => { float k = pal.hp / pal.MaxHp; Fill(bar, k); bar.color = C(HpHex(k)); st.text = Status(pal); });
            }
            if (g.pals.Count == 0) Label(w, "아직 생물이 없습니다.\n밖에서 우클릭으로 그물을 던져 잡아 보세요.", 20, C(Dim), TextAnchor.MiddleCenter, MC, MC, Vector2.zero, new Vector2(390, 70));

            if (selected == null) return;
            var sel = selected; var s = sel.species;
            var d = Box(w, BL, BL, new Vector2(18, 18), new Vector2(394, 216), C("#F1E6C8")).transform;
            Label(d, $"{s.name} <size=18>Lv.{sel.level}</size>", 25, C(Ink), TextAnchor.MiddleLeft, TL, TL, new Vector2(16, -8), new Vector2(350, 34));
            var info = Label(d, "", 18, C(Ink), TextAnchor.UpperLeft, TL, TL, new Vector2(16, -44), new Vector2(366, 80));
            string mats = string.Join(", ", Array.ConvertAll(s.gathers, m => Db.MatNames[(int)m]));
            live.Add(() =>
            {
                float c = g.vivarium.Comfort(s);
                info.text = $"체력 {sel.hp:0}/{sel.MaxHp:0} · 공격 {sel.Atk:0} · {mats} 수집\n좋아하는 환경: <b>{s.habitat}</b>\n만족도 <color={(c > 0.7f ? "#2F8F3F" : c > 0.3f ? "#A8701A" : "#C0392B")}><b>{c * 100:0}%</b></color> → 수집 속도 ×{1 + c:0.0}";
            });
            var call = Btn(d, "", BL, BL, new Vector2(14, 14), new Vector2(176, 52), () => { if (g.Summon(sel)) g.SetMode(Mode.Play); }, true, "#D9803F", 22);
            var ct = call.GetComponentInChildren<Text>();
            live.Add(() => { ct.text = g.ally && g.ally.pal == sel ? "불러들이기" : "꺼내기"; call.interactable = !sel.down; call.image.color = C(sel.down ? "#B9BDB0" : "#D9803F"); });
            for (int i = 0; i < Db.QuickSlots; i++)
            {
                int k = i;
                Btn(d, $"{i + 1}번", BL, BL, new Vector2(200 + i * 62, 14), new Vector2(56, 52), () => { g.AssignQuick(k, sel); Rebuild(); }, true, g.quick[i] == sel ? Green : "#DCCFAB", 18)
                    .GetComponentInChildren<Text>().color = C(g.quick[i] == sel ? Cream : Ink);
            }
            Label(d, "빠른 소환 등록", 14, C(Dim), TextAnchor.LowerLeft, BL, BL, new Vector2(202, 69), new Vector2(180, 18));
        }

        // 오른쪽: 가방(재료, 자연물), 제작, 도감
        void BuildBag(Transform w)
        {
            string[] tabs = { "재료", "자연물", "제작", "도감" };
            for (int i = 0; i < 4; i++)
            {
                int k = i;
                Btn(w, tabs[i], TL, TL, new Vector2(18 + i * 100, -18), new Vector2(94, 46), () => { rightTab = k; Rebuild(); }, true, rightTab == i ? Green : Sand, 21);
            }
            if (rightTab == 0) TabMats(w); else if (rightTab == 1) TabProps(w); else if (rightTab == 2) TabCraft(w); else TabDex(w);
        }

        void TabMats(Transform w)
        {
            var g = Game.I; var v = g.vivarium;
            var list = Scroll(w, "mats", 78, 18, new Vector2(394, 84), 8);
            for (int i = 0; i < Db.MatCount; i++)
            {
                int k = i;
                int prop = Array.FindIndex(Db.Props, p => p.fromMat == (Mat)k); // 나무·구슬류는 물체로 놓음
                var row = Cell(list, () => { if (prop >= 0) v.Select(Tool.Prop, prop); else v.Select(Tool.Pour, k); });
                var img = row.GetComponent<Image>();
                var chip = Box(row.transform, new Vector2(0, .5f), new Vector2(0, .5f), new Vector2(14, 0), new Vector2(48, 48), C(Db.MatHex[i]));
                chip.gameObject.AddComponent<Outline>().effectColor = C(Ink, 0.25f);
                Label(row.transform, Db.MatNames[i], 23, C(Ink), TextAnchor.MiddleLeft, TL, TL, new Vector2(76, -8), new Vector2(200, 30));
                var n = Label(row.transform, "", 24, C(Ink), TextAnchor.MiddleRight, TR, TR, new Vector2(-16, -8), new Vector2(110, 30));
                Label(row.transform, Db.MatHelp[i], 15, C(Dim), TextAnchor.UpperLeft, TL, TL, new Vector2(76, -40), new Vector2(308, 40));
                live.Add(() =>
                {
                    n.text = $"<b>{Mathf.FloorToInt(g.mats[k] + 0.001f)}</b>";
                    bool on = prop >= 0 ? v.tool == Tool.Prop && v.selProp == prop : v.tool == Tool.Pour && v.selMat == k;
                    img.color = C(on ? "#BFE3A3" : "#F1E6C8");
                });
            }
        }

        void TabProps(Transform w)
        {
            var g = Game.I; var v = g.vivarium;
            var list = Scroll(w, "props", 78, 18, new Vector2(125, 142), 9);
            for (int i = 0; i < Db.Props.Length; i++)
            {
                int k = i; var d = Db.Props[i];
                if (d.fromMat != null) continue;
                var c = Cell(list, () => v.Select(Tool.Prop, k));
                var img = c.GetComponent<Image>();
                Icon(c.transform, Icons.Prop(d.id), TC, new Vector2(0, -8), 88);
                Label(c.transform, d.name, 18, C(Ink), TextAnchor.LowerCenter, BC, BC, new Vector2(0, 24), new Vector2(120, 24));
                var n = Label(c.transform, "", 16, C(Dim), TextAnchor.LowerCenter, BC, BC, new Vector2(0, 5), new Vector2(120, 20));
                var group = c.gameObject.AddComponent<CanvasGroup>();
                live.Add(() =>
                {
                    int have = g.CountProp(k);
                    n.text = have > 0 ? $"<b>×{have}</b>" : Db.BiomeNames[(int)d.biome] + "에서 채집";
                    group.alpha = have > 0 ? 1 : 0.55f;
                    img.color = C(v.tool == Tool.Prop && v.selProp == k ? "#BFE3A3" : "#F1E6C8");
                });
            }
        }

        void TabCraft(Transform w)
        {
            var g = Game.I;
            var list = Scroll(w, "craft", 78, 18, new Vector2(394, 122), 10);
            var net = Box(list, TL, TL, Vector2.zero, Vector2.zero, C("#F1E6C8")).transform;
            Label(net, $"포획 그물 ×{Db.NetsPerCraft}", 23, C(Ink), TextAnchor.MiddleLeft, TL, TL, new Vector2(16, -10), new Vector2(240, 32));
            var have = Label(net, "", 17, C(Dim), TextAnchor.MiddleLeft, TL, TL, new Vector2(16, -44), new Vector2(240, 24));
            live.Add(() => have.text = $"보유 {g.nets}개");
            Label(net, Db.CostText(Db.NetCost), 18, C(Ink), TextAnchor.MiddleLeft, TL, TL, new Vector2(16, -80), new Vector2(240, 26));
            CraftBtn(net, "만들기", () => g.CanPay(Db.NetCost), () => g.CraftNets());
            for (int i = 1; i < Db.Weapons.Length; i++)
            {
                int k = i; var d = Db.Weapons[i];
                var card = Box(list, TL, TL, Vector2.zero, Vector2.zero, C("#F1E6C8")).transform;
                Label(card, d.name, 23, C(Ink), TextAnchor.MiddleLeft, TL, TL, new Vector2(16, -10), new Vector2(240, 32));
                Label(card, $"공격 {d.damage} · {d.cooldown:0.0#}초 · {(d.ranged ? "원거리" : "근접")}", 17, C(Dim), TextAnchor.MiddleLeft, TL, TL, new Vector2(16, -44), new Vector2(250, 24));
                Label(card, Db.CostText(d.cost), 18, C(Ink), TextAnchor.MiddleLeft, TL, TL, new Vector2(16, -80), new Vector2(270, 26));
                if (g.weapons.Contains(i)) Btn(card, g.weapon == i ? "장착 중" : "장착", new Vector2(1, .5f), new Vector2(1, .5f), new Vector2(-14, 0), new Vector2(112, 50), () => { g.Equip(k); Rebuild(); }, g.weapon != i, Green, 19);
                else CraftBtn(card, "제작", () => g.CanPay(d.cost), () => { g.CraftWeapon(k); Rebuild(); });
            }
        }

        void CraftBtn(Transform card, string s, Func<bool> can, Action act)
        {
            var b = Btn(card, s, new Vector2(1, .5f), new Vector2(1, .5f), new Vector2(-14, 0), new Vector2(112, 50), act, true, Green, 19);
            var label = b.GetComponentInChildren<Text>();
            live.Add(() => { bool ok = can(); b.interactable = ok; b.image.color = C(ok ? Green : "#B9BDB0"); label.text = ok ? s : "재료 부족"; });
        }

        void TabDex(Transform w)
        {
            var g = Game.I;
            var list = Scroll(w, "dex", 78, 18, new Vector2(394, 92), 8);
            foreach (var s in Db.AllSpecies)
            {
                bool known = g.dex.Contains(s.id);
                var card = Box(list, TL, TL, Vector2.zero, Vector2.zero, C("#F1E6C8")).transform;
                if (known) Icon(card, Icons.Creature(s.id), new Vector2(0, .5f), new Vector2(10, 0), 72);
                else Label(card, "?", 40, C(Dim), TextAnchor.MiddleCenter, new Vector2(0, .5f), new Vector2(0, .5f), new Vector2(10, 0), new Vector2(72, 72));
                Label(card, known ? s.name : "???", 22, C(known ? Ink : Dim), TextAnchor.MiddleLeft, TL, TL, new Vector2(94, -8), new Vector2(280, 30));
                Label(card, $"서식지: {Db.BiomeNames[(int)s.biome]}\n{(known ? "좋아하는 환경: " + s.habitat : "아직 만나지 못한 생물")}", 16, C(Dim), TextAnchor.UpperLeft, TL, TL, new Vector2(94, -40), new Vector2(290, 46));
            }
        }

        // 아래쪽: 도구
        void BuildTools()
        {
            var g = Game.I; var v = g.vivarium;
            var bar = Box(panel, BC, BC, new Vector2(0, 20), new Vector2(980, 138), C(Cream, 0.96f), true).transform;
            for (int i = 0; i < ToolOrder.Length; i++)
            {
                var t = ToolOrder[i];
                var b = Btn(bar, ToolNames[i], TL, TL, new Vector2(16 + i * 124, -14), new Vector2(116, 56), () => v.Select(t), true, Sand, 20);
                live.Add(() => b.image.color = C(v.tool == t ? "#A9D98C" : Sand));
            }
            var u = Btn(bar, "", TL, TL, new Vector2(16 + 5 * 124, -14), new Vector2(132, 56), v.UndoLast, true, Sand, 19);
            var ut = u.GetComponentInChildren<Text>();
            live.Add(() => ut.text = $"되돌리기 Z ({v.UndoCount})");
            Btn(bar, "−", TL, TL, new Vector2(782, -14), new Vector2(46, 56), () => v.SetBrush(v.brush - 0.2f), true, Sand, 28);
            Btn(bar, "+", TL, TL, new Vector2(918, -14), new Vector2(46, 56), () => v.SetBrush(v.brush + 0.2f), true, Sand, 28);
            var size = Label(bar, "", 17, C(Ink), TextAnchor.MiddleCenter, TL, TL, new Vector2(828, -14), new Vector2(90, 56));
            var hint = Label(bar, "", 20, C(Ink), TextAnchor.MiddleLeft, BL, BL, new Vector2(20, 34), new Vector2(940, 28));
            Label(bar, "우클릭 드래그·WASD 시점 회전 · 휠 확대 · Shift+휠 크기 조절 · R 회전", 16, C(Dim), TextAnchor.MiddleLeft, BL, BL, new Vector2(20, 9), new Vector2(940, 24));
            live.Add(() =>
            {
                size.text = $"브러시\n{v.brush:0.0}";
                switch (v.tool)
                {
                    case Tool.Move: hint.text = "<b>옮기기</b>  놓은 자연물을 끌어서 옮깁니다."; break;
                    case Tool.Collect: hint.text = "<b>회수</b>  자연물을 클릭하면 가방으로 돌아옵니다."; break;
                    case Tool.Dig: hint.text = "<b>파기</b>  땅을 파서 흙·모래·돌을 되찾습니다."; break;
                    case Tool.Suck: hint.text = "<b>빨아들이기</b>  물과 꿀을 되찾습니다."; break;
                    case Tool.Smooth: hint.text = "<b>고르기</b>  울퉁불퉁한 땅을 부드럽게 폅니다."; break;
                    case Tool.Pour: hint.text = $"<b>{Db.MatNames[v.selMat]}</b>  {Db.MatHelp[v.selMat]} (누르고 있기)"; break;
                    default: hint.text = $"<b>{Db.Props[v.selProp].name}</b> ×{g.CountProp(v.selProp)}  클릭해서 놓습니다.{(Db.Props[v.selProp].id == "spring" ? " 고인 물을 끌어올려 계속 흐르게 합니다." : Db.Props[v.selProp].grows ? " 젖은 땅에서 자랍니다." : Db.Props[v.selProp].floats ? " 물에 뜹니다." : Db.Props[v.selProp].solid != null ? " 물길을 막습니다." : "")}"; break;
                }
            });
            var env = Box(panel, TC, TC, new Vector2(0, -20), new Vector2(640, 40), C(Ink, 0.7f)).transform;
            var et = Label(env, "", 19, C(Cream), TextAnchor.MiddleCenter, MC, MC, Vector2.zero, new Vector2(630, 36));
            live.Add(() => et.text = $"물 {v.waterCover * 100:0}%   풀밭 {v.grassCover * 100:0}%   젖은 땅 {v.wetCover * 100:0}%   모래밭 {v.sandCover * 100:0}%   나무 {v.trees}   꽃 {v.flowers}   바위 {v.rocks}");
        }
    }
}
