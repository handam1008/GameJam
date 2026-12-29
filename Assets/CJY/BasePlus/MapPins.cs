using System;
using System.Collections.Generic;
using System.Linq;
using SnailPlus;
using TinyWorld;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace BasePlus
{
    public class ClickArea : MonoBehaviour, IPointerClickHandler
    {
        public Action<PointerEventData> clicked;
        public void OnPointerClick(PointerEventData e) => clicked(e);
    }

    /// 지도에 찍는 핑. 하나만 있고, 새로 찍으면 옮겨 간다. 전체지도, 미니맵, 들판 화면에 함께 보이고 도착하면 사라진다.
    public class MapPins
    {
        const float Arrived = 5f, MinimapPin = 28f;
        const float RimOfMinimap = 5f;
        const string Closing = "일시정지   M으로 닫기", Help = "   휠 확대·축소   드래그 이동   클릭 핑 찍기 / 지우기   이동 지점은 우클릭   미니맵 Ctrl+휠";

        const string Travel = "눌러서 이동";
        const int StatuePicture = 1;

        class Pin
        {
            public Vector3 at;
            public RectTransform onMap, onMinimap, onScreen;
            public Text distance;
        }

        readonly Host host;
        readonly List<Pin> pins = new List<Pin>();
        readonly MapView big, small;
        readonly Sprite picture;
        bool iconsReady;

        GameManager Game => host.Game;
        public IEnumerable<Vector3> Points => pins.Select(p => p.at);
        public MapView Big => big;

        public MapPins(Host host, BaseSave data)
        {
            this.host = host;
            big = host.Ui.mapPage.GetComponentInChildren<MapView>(true);
            small = host.Hud.GetComponentInChildren<MapView>(true);
            picture = Draw();
            big.map.raycastTarget = true;
            big.map.gameObject.AddComponent<ClickArea>().clicked = Click;
            // 여러 개를 찍을 수 있던 때의 저장에는 핑이 더 있을 수 있어 마지막 것만 쓴다.
            if (data.pins.Length > 0) Add(data.pins[data.pins.Length - 1]);
        }

        public void Save(BaseSave data) => data.pins = Points.ToArray();

        void Click(PointerEventData e)
        {
            if (e.dragging) return;
            var rect = big.map.rectTransform;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, e.position, e.pressEventCamera, out var local)) return;
            var world = big.WorldAt(local);
            Put(WorldLayout.OnGround(world));
        }

        public void Put(Vector3 at)
        {
            foreach (var old in pins.ToArray()) Remove(old);
            Add(at);
            Sfx.Play(Sound.Hover, 1f, 0f, 1.4f);
            host.Write();
        }

        void Add(Vector3 at)
        {
            var pin = new Pin { at = at };
            pin.onMap = Mark(big, 40f);
            pin.onMinimap = Mark(small, MinimapPin);
            var image = pin.onMap.GetComponent<Image>();
            image.raycastTarget = true;
            image.gameObject.AddComponent<ClickArea>().clicked = _ => { Remove(pin); Sfx.Play(Sound.Click); host.Write(); };

            pin.onScreen = PlusUi.Rect("Pin", host.Hud, Vector2.one * 0.5f, Vector2.one * 0.5f, Vector2.zero, new Vector2(120f, 60f));
            pin.onScreen.SetSiblingIndex(host.Ui.marker.GetSiblingIndex());
            var icon = PlusUi.Picture("Icon", pin.onScreen, Vector2.one * 0.5f, Vector2.zero, Vector2.one * 34f, picture, Color.white);
            icon.rectTransform.pivot = new Vector2(0.5f, 0f);
            pin.distance = PlusUi.Label("Distance", pin.onScreen, Vector2.one * 0.5f, new Vector2(0f, -14f), new Vector2(120f, 26f), 20, TextAnchor.MiddleCenter);
            pins.Add(pin);
        }

        RectTransform Mark(MapView view, float size)
        {
            var image = PlusUi.Picture("Pin", view.iconTemplate.transform.parent, Vector2.one * 0.5f, Vector2.zero, Vector2.one * size, picture, Color.white);
            image.rectTransform.pivot = new Vector2(0.5f, 0f);
            return image.rectTransform;
        }

        void Remove(Pin pin)
        {
            pins.Remove(pin);
            foreach (var rect in new[] { pin.onMap, pin.onMinimap, pin.onScreen }) Object.Destroy(rect.gameObject);
        }

        public void Late()
        {
            if (Game.Page == Page.Map)
            {
                if (!iconsReady) ReadyIcons();
                string caption = big.caption.text;
                if (caption == Closing) big.caption.text = Closing + Help;
                else if (caption.EndsWith(Travel)) big.caption.text = caption + "   우클릭   핑 찍기";
                else if (caption != "" && !caption.EndsWith("핑 찍기") && !caption.StartsWith(Closing)) big.caption.text = caption + "   클릭   핑 찍기";
            }
            var here = Game.player.transform.position;
            // 원래 목표 표시도 테두리에 걸쳐 나가서 같이 가둔다.
            if (small.goal.gameObject.activeInHierarchy) Contain(small.goal, Vector2.zero, small.goal.rect.width * 0.5f);
            foreach (var pin in pins.ToArray())
            {
                if (Game.CanControl && new Vector2(pin.at.x - here.x, pin.at.z - here.z).magnitude < Arrived)
                {
                    Remove(pin);
                    Sfx.Play(Sound.Orb, 0.8f);
                    host.Write();
                    continue;
                }
                Place(pin, here);
            }
        }

        /// 이름 있는 곳은 아이콘이 지도를 가려서, 아이콘을 눌러도 그 자리에 핑이 찍히게 한다.
        /// 눌러서 이동하는 곳(깨운 석상, 집)은 왼쪽 버튼이 이동이라 우클릭으로 찍는다.
        void ReadyIcons()
        {
            var icons = big.GetComponentsInChildren<MapIcon>(true).Where(i => i != big.iconTemplate).ToList();
            if (icons.Count == 0) return;
            iconsReady = true;
            foreach (var icon in icons)
                icon.gameObject.AddComponent<ClickArea>().clicked = e =>
                {
                    var world = Under(icon);
                    if (e.button == PointerEventData.InputButton.Right || !CanTravel(icon, world)) Put(WorldLayout.OnGround(world));
                };
        }

        Vector2 Under(MapIcon icon) =>
            big.WorldAt(((RectTransform)icon.transform).anchoredPosition);

        /// MapView.CanTravel과 같은 규칙. 어느 곳의 아이콘인지는 그림과 자리로 알아낸다.
        bool CanTravel(MapIcon icon, Vector2 world)
        {
            bool At(Vector3 place) => (new Vector2(place.x, place.z) - world).sqrMagnitude < 1f;
            if (icon.picture.sprite == big.pictures[StatuePicture]) return Landmark.All.Any(l => l.kind == LandmarkKind.Statue && l.Done && At(l.point.position));
            return icon.picture.sprite == big.pictures[(int)LandmarkKind.Door] && At(Game.basePoint.position);
        }

        void Place(Pin pin, Vector3 here)
        {
            var world = new Vector2(pin.at.x, pin.at.z);
            if (big.isActiveAndEnabled)
            {
                var offset = big.MapOffset(world);
                var margin = pin.onMap.rect.size / big.map.rectTransform.rect.size;
                pin.onMap.gameObject.SetActive(Mathf.Abs(offset.x) <= 0.5f - margin.x * 0.5f && offset.y >= -0.5f && offset.y <= 0.5f - margin.y);
                Fit(pin.onMap, big, offset);
            }
            Fit(pin.onMinimap, small, (world - new Vector2(here.x, here.z)) / small.MinimapSpan);
            // 핑은 끝이 아래에 있어, 그림 한가운데를 기준으로 원 안에 가둔다.
            Contain(pin.onMinimap, Vector2.up * MinimapPin * 0.5f, MinimapPin * 0.5f);

            pin.onScreen.gameObject.SetActive(Game.CanControl);
            if (!Game.CanControl) return;
            pin.onScreen.anchoredPosition = OnScreen(pin.at + Vector3.up * 1.6f);
            pin.distance.text = $"{Vector3.Distance(pin.at, here):0}m";
        }

        void Contain(RectTransform rect, Vector2 middle, float radius)
        {
            float limit = small.map.rectTransform.rect.width * 0.5f - radius - RimOfMinimap;
            rect.anchoredPosition = Vector2.ClampMagnitude(rect.anchoredPosition + middle, limit) - middle;
        }

        static void Fit(RectTransform rect, MapView view, Vector2 offset) => rect.anchoredPosition = Vector2.Scale(offset, view.map.rectTransform.rect.size);

        /// 화면 밖이면 가장자리에 붙는다. GameUI의 목표 표시와 같은 규칙이다.
        public Vector2 OnScreen(Vector3 world)
        {
            var view = Camera.main.WorldToViewportPoint(world);
            var p = new Vector2(view.x - 0.5f, view.y - 0.5f);
            if (view.z < 0f) p = -p.normalized * 2f;
            float scale = Mathf.Max(1f, Mathf.Max(Mathf.Abs(p.x) / 0.42f, Mathf.Abs(p.y) / 0.33f));
            return Vector2.Scale(p / scale, ((RectTransform)host.Ui.transform).rect.size);
        }

        /// 물방울을 뒤집은 핑 모양
        static Sprite Draw()
        {
            const int size = 96;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { name = "Pin", wrapMode = TextureWrapMode.Clamp };
            var centre = new Vector2(48f, 60f);
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    var p = new Vector2(x + 0.5f, y + 0.5f);
                    float body = Mathf.Min(Edge(p, centre, 32f), 99f), hole = 12f - (p - centre).magnitude;
                    float outside = Mathf.Clamp01(body + 0.5f), inside = Mathf.Clamp01(body - 6f), dot = Mathf.Clamp01(hole);
                    var color = Color.Lerp(Palette.Ink, Glow.Blue, inside);
                    texture.SetPixel(x, y, Color.Lerp(color, Palette.Cream, dot).Alpha(outside));
                }
            texture.Apply();
            return Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0f), 100f);
        }

        /// 원과, 그 원에 닿는 아래쪽 뾰족한 끝까지의 거리. 안쪽이 양수다.
        static float Edge(Vector2 p, Vector2 centre, float radius)
        {
            float circle = radius - (p - centre).magnitude;
            var tip = new Vector2(centre.x, 2f);
            float reach = centre.y - tip.y, sine = radius / reach, cosine = Mathf.Sqrt(1f - sine * sine);
            if (p.y > centre.y - radius * sine) return circle;
            return Mathf.Max(circle, (p.y - tip.y) * sine - Mathf.Abs(p.x - tip.x) * cosine);
        }
    }
}
