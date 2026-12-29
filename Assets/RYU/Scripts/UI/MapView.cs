using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace TinyWorld
{
    public class MapView : MonoBehaviour
    {
        class Pin
        {
            public MapIcon icon;
            public Vector3 position;
            public string name;
            public Landmark landmark;
            public WildZone guardian;
        }

        static readonly int Fog = Shader.PropertyToID("_Fog"), View = Shader.PropertyToID("_View");

        public RawImage map;
        public RectTransform player;
        public RectTransform goal;
        public MapIcon iconTemplate;
        [Tooltip("탑, 석상, 상자, 둥지, 집, 수호신 순서")] public Sprite[] pictures;
        [Tooltip("0이면 전체지도, 아니면 화면에 담는 거리(m)")] public float metres;
        public Text caption;

        readonly List<Pin> pins = new List<Pin>();
        Material material;
        Pin pointed;

        static GameManager Game => GameManager.Instance;
        bool Whole => metres <= 0f;

        void Start()
        {
            map.material = material = new Material(map.material);
            material.SetTexture(Fog, Game.Explored.Texture);
            foreach (var landmark in Landmark.All) if (landmark.onMap || Diary.Mentions(landmark)) Add(landmark.point.position, landmark.title, pictures[(int)landmark.kind], landmark, null);
            foreach (var zone in WildZone.All)
                if (zone.guardian != null) Add(zone.guardianPoint.position, zone.guardianName, pictures[5], null, zone);
            Add(Game.basePoint.position, "집", pictures[4], null, null);
        }

        void OnDestroy() => Destroy(material);
        void OnDisable() => pointed = null;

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

        static bool CanTravel(Pin pin) => pin.guardian == null && (pin.landmark == null || pin.landmark.kind == LandmarkKind.Statue && pin.landmark.Done);

        void LateUpdate()
        {
            var at = Game.player.transform.position;
            var here = new Vector2(at.x, at.z);
            var centre = Whole ? WorldLayout.Origin + WorldLayout.Size * 0.5f : here;
            var span = Whole ? WorldLayout.Size : Vector2.one * metres;
            var corner = (centre - span * 0.5f - WorldLayout.Origin) / WorldLayout.Size;
            material.SetVector(View, new Vector4(corner.x, corner.y, span.x / WorldLayout.Size.x, span.y / WorldLayout.Size.y));

            Place(player, here, centre, span, false);
            player.localRotation = Quaternion.Euler(0f, 0f, -Game.player.transform.eulerAngles.y);
            var point = Game.ObjectivePoint;
            goal.gameObject.SetActive(point != null);
            if (point != null)
            {
                Place(goal, new Vector2(point.Value.x, point.Value.z), centre, span, true);
                goal.localScale = Vector3.one * (1f + Mathf.Sin(Time.unscaledTime * 4f) * 0.12f);
            }
            foreach (var pin in pins) Refresh(pin, centre, span);
            if (caption != null) caption.text = pointed == null ? "" : CanTravel(pointed) ? $"{pointed.name}   눌러서 이동" : pointed.name;
        }

        void Refresh(Pin pin, Vector2 centre, Vector2 span)
        {
            bool inside = Place((RectTransform)pin.icon.transform, new Vector2(pin.position.x, pin.position.z), centre, span, false);
            bool gone = pin.guardian != null && pin.guardian.GuardianDefeated;
            bool open = pin.landmark == null || pin.landmark.onMap;
            pin.icon.gameObject.SetActive(inside && !gone && (open && Game.Explored.Seen(pin.position.x, pin.position.z) || Diary.Tells(pin.landmark)));
            bool used = pin.landmark != null && pin.landmark.Done && pin.landmark.kind != LandmarkKind.Statue;
            pin.icon.picture.color = pin.landmark != null && CanTravel(pin) ? Palette.Gold : Palette.Cream.Alpha(used ? 0.45f : 1f);
            pin.icon.picture.transform.localScale = Vector3.one * (pin == pointed ? 1.25f : 1f);
        }

        bool Place(RectTransform rect, Vector2 world, Vector2 centre, Vector2 span, bool clamp)
        {
            var offset = (world - centre) / span;
            float limit = Whole ? 10f : 0.46f;
            bool inside = offset.magnitude <= limit;
            if (!inside && clamp) offset = offset.normalized * limit;
            rect.anchoredPosition = Vector2.Scale(offset, map.rectTransform.rect.size);
            return inside;
        }
    }
}
