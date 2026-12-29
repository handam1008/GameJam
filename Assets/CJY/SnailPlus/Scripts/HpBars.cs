using System.Collections.Generic;
using System.Linq;
using TinyWorld;
using UnityEngine;
using UnityEngine.UI;

namespace SnailPlus
{
    /// 들판에 나온 모든 달팽이 머리 위의 이름과 체력
    public class HpBars
    {
        class Bar
        {
            public RectTransform root;
            public CanvasGroup group;
            public Text name;
            public Image fill, lag;
            public float shown, trailing, alpha;
            public bool visible;
            public int look;
            public int seen;
        }

        const float Far = 32f, FadeFrom = 26f, Near = 9f;
        const float Width = 92f, Height = 8f;

        readonly GameManager game;
        readonly RectTransform screen;
        readonly Camera camera;
        readonly Dictionary<Creature, Bar> bars = new Dictionary<Creature, Bar>();
        readonly List<KeyValuePair<Creature, Bar>> gone = new List<KeyValuePair<Creature, Bar>>();
        readonly Stack<Bar> spare = new Stack<Bar>();

        public HpBars(GameManager game)
        {
            this.game = game;
            camera = game.view.GetComponent<Camera>();
            screen = PlusUi.Screen("SnailHpBars", GameUI.Instance.transform);
            screen.SetAsFirstSibling();
            screen.gameObject.AddComponent<Canvas>();
        }

        Bar Take(Creature creature)
        {
            var bar = spare.Count > 0 ? spare.Pop() : Make();
            bar.shown = bar.trailing = creature.HpRatio;
            bar.alpha = 0f;
            bar.look = creature.GetEntityId().GetHashCode();
            bar.root.gameObject.SetActive(true);
            return bar;
        }

        Bar Make()
        {
            var middle = Vector2.one * 0.5f;
            var root = PlusUi.Rect("Bar", screen, middle, new Vector2(0.5f, 0f), Vector2.zero, new Vector2(Width, Height));
            var bar = new Bar { root = root, group = root.gameObject.AddComponent<CanvasGroup>() };
            PlusUi.Picture("Back", root, middle, Vector2.zero, new Vector2(Width + 4f, Height + 4f), null, Palette.Ink.Alpha(0.75f));
            bar.lag = Strip("Lag", root, Palette.Cream.Alpha(0.8f));
            bar.fill = Strip("Fill", root, Palette.Heal);
            bar.name = PlusUi.Label("Name", root, middle, new Vector2(0f, 20f), new Vector2(260f, 28f), 20, TextAnchor.MiddleCenter);
            bar.group.blocksRaycasts = bar.group.interactable = false;
            return bar;
        }

        static Image Strip(string name, Transform root, Color color)
        {
            var image = PlusUi.Picture(name, root, new Vector2(0f, 0.5f), Vector2.zero, new Vector2(Width, Height), null, color);
            return image;
        }

        public void Tick()
        {
            bool show = game.ShowHud || game.Page == Page.Map;
            screen.gameObject.SetActive(show);
            if (!show) return;

            foreach (var c in Combatant.All)
            {
                if (!(c is Creature creature) || !Wanted(creature, out float distance)) continue;
                if (!bars.TryGetValue(creature, out var bar)) bars[creature] = bar = Take(creature);
                Refresh(bar, creature, distance);
            }
            gone.Clear();
            foreach (var b in bars)
                if (b.Value.seen != Time.frameCount) gone.Add(b);
            foreach (var b in gone)
            {
                b.Value.root.gameObject.SetActive(false);
                spare.Push(b.Value);
                bars.Remove(b.Key);
            }
        }

        bool Wanted(Creature creature, out float distance)
        {
            distance = Vector3.Distance(creature.Center, game.player.Center);
            return !creature.IsDown && !creature.Covered && !creature.Ridden && distance < Far;
        }

        void Refresh(Bar bar, Creature creature, float distance)
        {
            bar.seen = Time.frameCount;
            var head = creature.transform.position + Vector3.up * (creature.Species.height * creature.transform.localScale.y + 0.3f);
            bool front = PlusUi.Project(camera, screen, head, out var at);
            if ((Time.frameCount + bar.look & 7) == 0 || bar.alpha == 0f) bar.visible = Clear(head);
            float goal = front && bar.visible ? Mathf.InverseLerp(Far, FadeFrom, distance) : 0f;
            bar.alpha = Mathf.MoveTowards(bar.alpha, goal, 6f * Time.unscaledDeltaTime);
            bar.group.alpha = front ? bar.alpha : 0f;
            bar.root.anchoredPosition = at;
            bar.root.localScale = Vector3.one * Mathf.Lerp(1f, 0.62f, Mathf.InverseLerp(Near, Far, Vector3.Distance(head, camera.transform.position)));

            var own = creature.Instance;
            bar.name.text = own != null ? Plus.Book.LabelOf(own) : creature.Label;
            bar.name.color = Plus.Config.ColorOf(creature.Species);
            float ratio = creature.HpRatio;
            bar.shown = Mathf.Lerp(bar.shown, ratio, 1f - Mathf.Exp(-18f * Time.unscaledDeltaTime));
            bar.trailing = ratio > bar.trailing ? ratio : Mathf.MoveTowards(bar.trailing, ratio, 0.55f * Time.unscaledDeltaTime);
            bar.fill.color = Palette.Health(ratio);
            bar.fill.rectTransform.sizeDelta = new Vector2(Width * bar.shown, Height);
            bar.lag.rectTransform.sizeDelta = new Vector2(Width * bar.trailing, Height);
        }

        bool Clear(Vector3 head)
        {
            var from = camera.transform.position;
            return !Physics.Linecast(from, head, out var hit, WorldLayout.Solid, QueryTriggerInteraction.Ignore) || hit.collider.GetComponent<Combatant>() != null;
        }
    }
}
