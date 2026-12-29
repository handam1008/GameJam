using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace TinyWorld
{
    public class MapView : MonoBehaviour, IScrollHandler, IDragHandler
    {
        class Pin
        {
            public MapIcon icon;
            public Vector3 position;
            public string name;
            public Landmark landmark;
            public WildZone guardian;
        }

        static readonly float[] RegionOffsets = { 36f, -36f, 0f, 68f, -68f };
        static readonly float[] PlaceOffsets = { -32f, 32f };

        struct Label
        {
            public Text text;
            public Vector2 position;
            public bool region;
        }

        const int WarpPicture = 6, HomeWarpPicture = 7;
        const float WarpSize = 1.35f, OpenZoom = 1.6f;

        static readonly int Fog = Shader.PropertyToID("_Fog"), View = Shader.PropertyToID("_View");

        public RawImage map;
        public RectTransform player;
        public RectTransform goal;
        public MapIcon iconTemplate;
        [Tooltip("탑, 석상, 상자, 둥지, 집, 수호신, 워프, 내 집 워프 순서")] public Sprite[] pictures;
        [Tooltip("0이면 전체지도, 아니면 화면에 담는 거리(m)")] public float metres;
        public Text caption;

        readonly List<Pin> pins = new List<Pin>();
        readonly List<Label> labels = new List<Label>();
        readonly List<Rect> occupied = new List<Rect>();
        Rect window;
        float zoom = 1f;
        Material material;
        Pin pointed;

        static GameManager Game => GameManager.Instance;
        bool Whole => metres <= 0f;

        public float MinimapSpan => metres / zoom;

        Vector2 WholeSpan
        {
            get
            {
                var size = map.rectTransform.rect.size;
                return size * Mathf.Min(WorldLayout.Size.x / size.x, WorldLayout.Size.y / size.y) / zoom;
            }
        }

        public static bool ZoomKey => Keyboard.current != null && Keyboard.current.ctrlKey.isPressed;

        void OnEnable()
        {
            if (Whole)
            {
                zoom = OpenZoom;
                map.rectTransform.sizeDelta = Vector2.zero;
                var at = Game.player.transform.position;
                window.size = WholeSpan;
                PanTo(new Vector2(at.x, at.z) - window.size * 0.5f);
            }
        }

        void Start()
        {
            map.material = material = new Material(map.material);
            material.SetTexture(Fog, Game.Explored.Texture);
            if (Whole)
            {
                map.raycastTarget = true;
                foreach (var region in WorldLayout.Regions) AddLabel(region.name, region.position, true);
                foreach (var place in WorldLayout.Places)
                    if (!string.IsNullOrEmpty(place.name) && place.kind is not ("boss" or "chest" or "nest" or "camp" or "tower" or "statue"))
                        AddLabel(place.name, place.position, false);
            }
            foreach (var landmark in Landmark.All) if (landmark.onMap || Diary.Mentions(landmark)) Add(landmark.point.position, landmark.title, pictures[(int)landmark.kind], landmark, null);
            foreach (var zone in WildZone.All)
                if (zone.guardian != null) Add(zone.guardianPoint.position, zone.guardianName, pictures[5], null, zone);
            Add(Game.basePoint.position, "집", pictures[HomeWarpPicture], null, null);
        }

        void OnDestroy() => Destroy(material);

        void OnDisable() => pointed = null;

        public Vector2 WorldAt(Vector2 local) =>
            window.min + Vector2.Scale((local - map.rectTransform.rect.min) / map.rectTransform.rect.size, window.size);

        public Vector2 MapOffset(Vector2 world) => (world - window.center) / window.size;

        void PanTo(Vector2 corner)
        {
            window.position = Vector2.Max(WorldLayout.Origin, Vector2.Min(corner, WorldLayout.Origin + WorldLayout.Size - window.size));
        }

        public void OnScroll(PointerEventData e)
        {
            if (!Whole || e.scrollDelta.y == 0) return;
            var rect = map.rectTransform;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, e.position, e.enterEventCamera, out var local) || !rect.rect.Contains(local)) return;
            var focus = WorldAt(local);
            zoom = Mathf.Clamp(zoom * (e.scrollDelta.y > 0 ? 1.25f : 0.8f), 1f, 8f);
            window.size = WholeSpan;
            PanTo(window.min + focus - WorldAt(local));
        }

        public void OnDrag(PointerEventData e)
        {
            if (!Whole || e.button != PointerEventData.InputButton.Left) return;
            e.eligibleForClick = false;
            var rect = map.rectTransform;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, e.position, e.pressEventCamera, out var current) &&
                RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, e.position - e.delta, e.pressEventCamera, out var previous))
                PanTo(window.min - Vector2.Scale((current - previous) / rect.rect.size, window.size));
        }

        void AddLabel(string title, Vector2 position, bool region)
        {
            var label = new GameObject(title, typeof(RectTransform), typeof(Text), typeof(Outline)).GetComponent<Text>();
            label.transform.SetParent(map.transform, false);
            label.transform.SetAsFirstSibling();
            label.raycastTarget = false;
            label.font = caption.font;
            label.fontSize = region ? 28 : 19;
            label.alignment = TextAnchor.MiddleCenter;
            label.color = region ? Color.white : new Color32(255, 227, 147, 255);
            label.verticalOverflow = VerticalWrapMode.Overflow;
            label.text = title;
            label.rectTransform.sizeDelta = new Vector2(label.preferredWidth + 6f, region ? 34f : 26f);
            var outline = label.GetComponent<Outline>();
            outline.effectColor = new Color32(29, 28, 64, 255);
            outline.effectDistance = new Vector2(2f, -2f);
            labels.Add(new Label { text = label, position = position, region = region });
        }

        void ShowLabels()
        {
            occupied.Clear();
            Reserve(player);
            Reserve(goal);
            foreach (var pin in pins) Reserve((RectTransform)pin.icon.transform);
            var bounds = map.rectTransform.rect;
            foreach (var label in labels)
            {
                bool show = (label.region || zoom >= 2f) && Game.Explored.Seen(label.position.x, label.position.y)
                    && FitLabel(label, bounds);
                label.text.gameObject.SetActive(show);
            }
        }

        void Reserve(RectTransform icon)
        {
            if (!icon.gameObject.activeSelf) return;
            var size = Vector2.Scale(icon.rect.size, icon.localScale);
            occupied.Add(new Rect(icon.anchoredPosition - size * 0.5f, size));
        }

        bool FitLabel(Label label, Rect bounds)
        {
            var rect = label.text.rectTransform;
            var anchor = Vector2.Scale(MapOffset(label.position), bounds.size);
            if (!bounds.Contains(anchor)) return false;
            var size = rect.sizeDelta;
            foreach (float lift in label.region ? RegionOffsets : PlaceOffsets)
            {
                var area = new Rect(anchor + Vector2.up * lift - size * 0.5f, size);
                if (!bounds.Contains(area.min) || !bounds.Contains(area.max)) continue;
                bool overlap = false;
                foreach (var other in occupied)
                    if (area.Overlaps(other)) { overlap = true; break; }
                if (overlap) continue;
                rect.anchoredPosition = area.center;
                occupied.Add(area);
                return true;
            }
            return false;
        }

        void Add(Vector3 position, string title, Sprite picture, Landmark landmark, WildZone guardian)
        {
            var icon = Instantiate(iconTemplate, iconTemplate.transform.parent);
            var pin = new Pin { icon = icon, position = position, name = title, landmark = landmark, guardian = guardian };
            icon.picture.sprite = picture;
            icon.hovered = over => pointed = over ? pin : pointed == pin ? null : pointed;
            icon.button.enabled = Whole;
            icon.picture.raycastTarget = Whole;
            icon.button.onClick.AddListener(() => { if (CanTravel(pin)) Game.Travel(pin.position + Vector3.up * 0.3f); });
            pins.Add(pin);
        }

        public bool CanTravel(MapIcon icon) => CanTravel(pins.Find(p => p.icon == icon));

        static bool CanTravel(Pin pin) => pin.guardian == null && (pin.landmark == null || pin.landmark.kind == LandmarkKind.Statue && pin.landmark.Done);

        void LateUpdate()
        {
            var at = Game.player.transform.position;
            var here = new Vector2(at.x, at.z);
            if (!Whole)
            {
                if (Game.CanControl && ZoomKey && Mouse.current != null)
                {
                    float wheel = Mouse.current.scroll.ReadValue().y;
                    if (wheel != 0f) zoom = Mathf.Clamp(zoom * (wheel > 0f ? 1.25f : 0.8f), 0.33f, 2.5f);
                }
                var size = Vector2.one * MinimapSpan;
                window = new Rect(here - size * 0.5f, size);
            }
            var span = window.size;
            var corner = (window.min - WorldLayout.Origin) / WorldLayout.Size;
            material.SetVector(View, new Vector4(corner.x, corner.y, span.x / WorldLayout.Size.x, span.y / WorldLayout.Size.y));

            player.gameObject.SetActive(Place(player, here, false));
            player.localRotation = Quaternion.Euler(0f, 0f, -Game.player.transform.eulerAngles.y);
            var point = Game.ObjectivePoint;
            goal.gameObject.SetActive(point != null);
            if (point != null)
            {
                Place(goal, new Vector2(point.Value.x, point.Value.z), true);
                goal.localScale = Vector3.one * (1f + Mathf.Sin(Time.unscaledTime * 4f) * 0.12f);
            }
            foreach (var pin in pins) Refresh(pin);
            if (Whole) ShowLabels();
            if (caption != null) caption.text = pointed == null ? "" : pointed.name;
        }

        void Refresh(Pin pin)
        {
            bool inside = Place((RectTransform)pin.icon.transform, new Vector2(pin.position.x, pin.position.z), false);
            bool gone = pin.guardian != null && pin.guardian.GuardianDefeated;
            bool open = pin.landmark == null || pin.landmark.onMap;
            pin.icon.gameObject.SetActive(inside && !gone && (open && Game.Explored.Seen(pin.position.x, pin.position.z) || Diary.Tells(pin.landmark)));
            bool used = pin.landmark != null && pin.landmark.Done && pin.landmark.kind != LandmarkKind.Statue;
            bool warp = CanTravel(pin);
            if (warp && pin.landmark != null) pin.icon.picture.sprite = pictures[WarpPicture];
            pin.icon.picture.color = warp ? Color.white : Palette.Cream.Alpha(used ? 0.45f : 1f);
            pin.icon.picture.transform.localScale = Vector3.one * ((warp ? WarpSize : 1f) * (pin == pointed ? 1.25f : 1f));
        }

        bool Place(RectTransform rect, Vector2 world, bool clamp)
        {
            var offset = MapOffset(world);
            var position = Vector2.Scale(offset, map.rectTransform.rect.size);
            bool inside;
            if (Whole)
            {
                var limit = (map.rectTransform.rect.size - rect.rect.size * 1.2f) * 0.5f;
                var bounded = Vector2.Max(-limit, Vector2.Min(limit, position));
                inside = position == bounded;
                if (clamp) position = bounded;
            }
            else
            {
                inside = offset.magnitude <= 0.46f;
                if (clamp) position = Vector2.ClampMagnitude(position, map.rectTransform.rect.width * 0.46f);
            }
            rect.anchoredPosition = position;
            return inside;
        }
    }
}
