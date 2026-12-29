using System;
using System.Collections.Generic;
using System.Linq;
using SnailPlus;
using TinyWorld;
using UnityEngine;
using UnityEngine.UI;

namespace BasePlus
{
    public enum SnailType { Fire, Water, Earth, Wind, Ice, Grass, All }

    public static class SnailTypes
    {
        static readonly Color[] Colors =
        {
            Hex(0xFF4B45), Hex(0x3B8CFF), Hex(0xA9713F), Hex(0xB4B9C4), Hex(0x7FDBFF), Hex(0x4FC45A), Hex(0xB07BFF)
        };

        static readonly Sprite[] pictures = new Sprite[Colors.Length];

        static Color Hex(int rgb) => new Color((rgb >> 16 & 255) / 255f, (rgb >> 8 & 255) / 255f, (rgb & 255) / 255f);

        public static Color ColorOf(SnailType type) => Colors[(int)type];
        public static Sprite PictureOf(SnailType type) => pictures[(int)type] != null ? pictures[(int)type] : pictures[(int)type] = Outlined(Resources.Load<Sprite>($"SnailTypes/{type}"));
        // 테두리까지 그려 넣은 그림. 안쪽 그림과 둘레 여백의 픽셀 수
        const int Core = 96, Edge = 10, Thick = 7;
        /// 테두리 여백 때문에 그림을 이만큼 크게 놓아야 안쪽이 제 크기가 된다.
        public const float Frame = (Core + Edge * 2f) / Core;

        /// 작은 그림을 네 번 겹쳐 그리는 Outline은 획이 가는 그림을 뭉갠다. 테두리를 한 번만 매끈하게 그려 둔다.
        static Sprite Outlined(Sprite source)
        {
            if (source == null) return null;
            var small = RenderTexture.GetTemporary(Core, Core, 0, RenderTextureFormat.ARGB32);
            var before = RenderTexture.active;
            Graphics.Blit(source.texture, small);
            RenderTexture.active = small;
            var read = new Texture2D(Core, Core, TextureFormat.RGBA32, false);
            read.ReadPixels(new Rect(0, 0, Core, Core), 0, 0);
            RenderTexture.active = before;
            RenderTexture.ReleaseTemporary(small);
            var inner = read.GetPixels32();
            UnityEngine.Object.Destroy(read);

            int side = Core + Edge * 2;
            float Shape(int x, int y) => (x -= Edge) < 0 || (y -= Edge) < 0 || x >= Core || y >= Core ? 0f : inner[y * Core + x].a / 255f;
            var pixels = new Color[side * side];
            for (int y = 0; y < side; y++)
                for (int x = 0; x < side; x++)
                {
                    float body = Shape(x, y), rim = body;
                    for (int dy = -Thick; dy <= Thick && rim < 1f; dy++)
                        for (int dx = -Thick; dx <= Thick; dx++)
                        {
                            float reach = Mathf.Clamp01(Thick + 0.5f - Mathf.Sqrt(dx * dx + dy * dy));
                            if (reach > rim) rim = Mathf.Max(rim, Mathf.Min(reach, Shape(x + dx, y + dy)));
                        }
                    pixels[y * side + x] = Color.Lerp(Palette.Ink, Color.white, body).Alpha(rim);
                }
            var texture = new Texture2D(side, side, TextureFormat.RGBA32, true) { filterMode = FilterMode.Trilinear, wrapMode = TextureWrapMode.Clamp };
            texture.SetPixels(pixels);
            texture.Apply(true);
            return Sprite.Create(texture, new Rect(0, 0, side, side), Vector2.one * 0.5f);
        }

        public static SnailType Of(SpeciesData species) => Of(species.element);

        public static SnailType Of(Element element)
        {
            switch (element)
            {
                case Element.Fire: return SnailType.Fire;
                case Element.Water: return SnailType.Water;
                case Element.Earth: return SnailType.Earth;
                case Element.Wind: return SnailType.Wind;
                case Element.Ice: return SnailType.Ice;
                case Element.Grass: return SnailType.Grass;
                default: return SnailType.All;
            }
        }
    }

    /// 달팽이 이름이 나오는 곳마다 이름 왼쪽에 타입 아이콘을 붙인다.
    public class TypeTags
    {
        readonly Host host;
        class Label { public Image icon; public Vector2 home, moved; public bool shifted; }

        readonly Dictionary<Text, Label> tags = new Dictionary<Text, Label>();
        readonly HashSet<Text> used = new HashSet<Text>();
        readonly VivariumPanel panel;
        readonly DexPanel dex;
        RectTransform bars;
        Text careName, watchName;

        GameManager Game => host.Game;
        GameUI Ui => host.Ui;

        public TypeTags(Host host)
        {
            this.host = host;
            panel = host.Ui.vivarium;
            dex = host.Ui.dexPage.GetComponent<DexPanel>();
            // 도감 상성표의 글자도 같은 색으로 맞춘다.
            foreach (var text in dex.GetComponentsInChildren<Text>(true))
                foreach (Element element in Enum.GetValues(typeof(Element)))
                    if (element != Element.None && text.text == ElementChart.Name(element)) text.color = SnailTypes.ColorOf(SnailTypes.Of(element));
        }

        public void Late()
        {
            used.Clear();
            if (Game.VivariumOpen) TagVivarium();
            else TagField();
            if (Ui.dexPage.activeInHierarchy) TagDex();
            foreach (var (name, label) in tags)
            {
                if (name == null) continue;
                bool shown = used.Contains(name);
                label.icon.enabled = shown;
                if (!shown) Settle(name.rectTransform, label);
            }
        }

        /// 아이콘을 원래 글자가 시작하던 자리에 두고, 글자는 아이콘만큼 오른쪽으로 민다.
        void Tag(Text name, SnailType type)
        {
            if (name == null || !name.isActiveAndEnabled || name.text == "") return;
            if (!tags.TryGetValue(name, out var label)) tags[name] = label = new Label { icon = Make(name) };
            used.Add(name);
            label.icon.sprite = SnailTypes.PictureOf(type);
            label.icon.color = SnailTypes.ColorOf(type);

            float size = name.fontSize * 1.3f, gap = name.fontSize * 0.3f, width = name.preferredWidth;
            int column = Column(name.alignment), row = Row(name.alignment);
            Settle(name.rectTransform, label);
            label.home = name.rectTransform.anchoredPosition;
            // 가운데 정렬은 아이콘과 글자를 합친 폭이 가운데에 오게 반만 민다.
            label.moved = label.home + Vector2.right * ((size + gap) * (column == 0 ? 1f : column == 1 ? 0.5f : 0f));
            name.rectTransform.anchoredPosition = label.moved;
            label.shifted = true;

            var box = name.rectTransform.rect;
            float left = column == 0 ? box.xMin : column == 1 ? box.center.x - width * 0.5f : box.xMax - width;
            float middle = row == 0 ? box.yMax - name.preferredHeight * 0.5f : row == 1 ? box.center.y : box.yMin + name.preferredHeight * 0.5f;
            var rect = label.icon.rectTransform;
            rect.anchorMin = rect.anchorMax = name.rectTransform.pivot;
            rect.pivot = new Vector2(1f, 0.5f);
            rect.sizeDelta = Vector2.one * (size * SnailTypes.Frame);
            rect.anchoredPosition = new Vector2(left - gap + size * (SnailTypes.Frame - 1f) * 0.5f, middle);
        }

        /// 우리가 민 자리에 그대로 있을 때만 되돌린다. 다른 코드가 새로 옮겼다면 그 자리가 원래 자리다.
        static void Settle(RectTransform rect, Label label)
        {
            if (label.shifted && (rect.anchoredPosition - label.moved).sqrMagnitude < 0.01f) rect.anchoredPosition = label.home;
            label.shifted = false;
        }

        static Image Make(Text name) => PlusUi.Picture("Type", name.transform, Vector2.zero, Vector2.zero, Vector2.zero, null, Color.white);

        static int Column(TextAnchor anchor) => (int)anchor % 3;
        static int Row(TextAnchor anchor) => (int)anchor / 3;

        // ---------- 들판 ----------
        void TagField()
        {
            TagBars();
            TagTarget(Ui.targetBar);
            if (Game.boss == null || !Game.boss.Engaged) TagTarget(Ui.bossBar);
            if (Ui.captureCard.gameObject.activeSelf)
            {
                var kind = Array.Find(Game.database.species, s => Ui.captureName.text.StartsWith(s.displayName + " Lv."));
                if (kind != null) Tag(Ui.captureName, SnailTypes.Of(kind));
            }
        }

        /// 머리 위 이름표가 누구 것인지는 밖에서 알 수 없어, 같은 자리 계산으로 짝을 찾는다.
        void TagBars()
        {
            if (bars == null && (bars = Ui.transform.Find("SnailHpBars") as RectTransform) == null) return;
            if (!bars.gameObject.activeSelf) return;
            var camera = Game.view.GetComponent<Camera>();
            var heads = new List<(Vector2 at, Creature creature)>();
            foreach (var c in Combatant.All.OfType<Creature>())
                if (PlusUi.Project(camera, bars, c.transform.position + Vector3.up * (c.Species.height * c.transform.localScale.y + 0.3f), out var at)) heads.Add((at, c));
            foreach (RectTransform bar in bars)
            {
                if (!bar.gameObject.activeSelf) continue;
                Creature owner = null;
                float nearest = 4f;
                foreach (var (at, creature) in heads)
                {
                    float gap = (at - bar.anchoredPosition).sqrMagnitude;
                    if (gap < nearest) (nearest, owner) = (gap, creature);
                }
                if (owner != null && !PaleLand.Hides(owner)) Tag(bar.Find("Name").GetComponent<Text>(), SnailTypes.Of(owner.Species));
            }
        }

        /// 겨눈 달팽이의 이름 앞 "불" 같은 글자는 아이콘으로 대신한다.
        void TagTarget(UiBar bar)
        {
            if (!bar.isActiveAndEnabled || string.IsNullOrEmpty(bar.label.text)) return;
            var shown = Combatant.All.OfType<Creature>().FirstOrDefault(c => bar.label.text.EndsWith(c.Label));
            if (shown == null) return;
            bar.label.text = shown.Label;
            if (!PaleLand.Hides(shown)) Tag(bar.label, SnailTypes.Of(shown.Species));
        }

        // ---------- 비바리움 ----------
        void TagVivarium()
        {
            var close = Game.tank.Editor.Focused;
            if (close != null) Tag(panel.cardName, SnailTypes.Of(close.species));
            int slot = Array.FindIndex(panel.residents, r => r.mark.enabled);
            if (slot >= 0 && Game.Vivarium.Slots[slot] != null) Tag(panel.detailName, SnailTypes.Of(Game.Vivarium.Slots[slot].species));
            if (panel.box.activeSelf)
            {
                var pointed = Game.Vivarium.Box.Find(c => panel.boxInfo.text.StartsWith(Plus.Book.LabelOf(c) + "   ")) ?? Game.Vivarium.Box.Find(c => panel.boxInfo.text.StartsWith(c.Label + "   "));
                if (pointed != null) Tag(panel.boxInfo, SnailTypes.Of(pointed.species));
            }
            if (careName == null) careName = Ui.transform.Find("CareMode/Name")?.GetComponent<Text>();
            if (watchName == null) watchName = Ui.transform.Find("WatchMode/Caption")?.GetComponent<Text>();
            TagNamed(careName);
            TagNamed(watchName);
        }

        void TagNamed(Text name)
        {
            if (name == null || !name.isActiveAndEnabled) return;
            var snail = Game.Vivarium.Residents.FirstOrDefault(c => name.text == Plus.Book.LabelOf(c));
            if (snail != null) Tag(name, SnailTypes.Of(snail.species));
        }

        void TagDex()
        {
            for (int i = 0; i < dex.kinds.Length; i++)
            {
                var type = SnailTypes.Of(Game.database.species[i]);
                dex.kinds[i].color = SnailTypes.ColorOf(type);
                Tag(dex.kinds[i], type);
            }
            int chosen = Array.FindIndex(dex.marks, m => m.enabled);
            if (chosen < 0 || !Game.Dex.Seen(Game.database.species[chosen])) return;
            Tag(dex.title, SnailTypes.Of(Game.database.species[chosen]));
        }
    }
}
