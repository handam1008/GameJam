using System;
using System.Linq;
using SnailPlus;
using TinyWorld;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace BasePlus
{
    /// 비바리움 관리 화면, 제작 화면의 비바리움 줄, 비바리움 화면 위쪽의 바꾸기 버튼
    public class JarScreen
    {
        const float CardWidth = 280f, CardHeight = 270f, Gap = 24f;
        static readonly Vector2 Middle = Vector2.one * 0.5f;

        readonly Host host;
        readonly RectTransform root, cards;
        readonly Text carriedTitle, placedTitle, hint;
        readonly Button kitButton, switchButton;
        readonly Text switchLabel;
        readonly Button craftButton;
        readonly Text craftName, craftCost, craftCount;
        readonly RawImage craftPicture;
        readonly RectTransform toast;
        readonly Vector2 toastHome;
        string drawn;

        GameManager Game => host.Game;
        JarStore Jars => host.Jars;

        public JarScreen(Host host)
        {
            this.host = host;
            var ui = host.Ui;
            root = PlusUi.Screen("JarPage", ui.craftPage.transform.parent);
            root.SetSiblingIndex(ui.craftPage.transform.GetSiblingIndex() + 1);
            root.gameObject.AddComponent<Image>().color = Palette.Ink.Alpha(0.62f);
            carriedTitle = PlusUi.Label("Carried", root, Middle, new Vector2(0f, 440f), new Vector2(1400f, 50f), 32, TextAnchor.MiddleCenter);
            placedTitle = PlusUi.Label("Placed", root, Middle, new Vector2(0f, 52f), new Vector2(1400f, 50f), 32, TextAnchor.MiddleCenter);
            hint = PlusUi.Label("Hint", root, Middle, new Vector2(0f, -330f), new Vector2(1400f, 40f), 24, TextAnchor.MiddleCenter);
            cards = PlusUi.Screen("Cards", root);
            kitButton = PlusUi.TextButton("PlaceKit", root, Middle, new Vector2(0f, -400f), new Vector2(420f, 60f), "", 30, () => Place(null));
            PlusUi.TextButton("Close", root, Vector2.one, new Vector2(-32f, -24f), new Vector2(120f, 40f), "닫기", 24, () => Game.ClosePage());
            root.gameObject.SetActive(false);
            toast = (RectTransform)ui.toastGroup.transform;
            toastHome = toast.anchoredPosition;

            switchButton = PlusUi.TextButton("SwitchJar", ui.vivarium.transform, new Vector2(0.5f, 1f), new Vector2(0f, -24f), new Vector2(420f, 48f), "", 24, () => Jars.UseNext());
            switchLabel = switchButton.GetComponentInChildren<Text>(true);

            var panel = ui.craftPage.GetComponentInChildren<CraftPanel>(true);
            craftButton = AddCraftRow(panel);
            Text Find(string name) => craftButton.transform.Find(name).GetComponent<Text>();
            (craftName, craftCost, craftCount) = (Find("Name"), Find("Cost"), Find("Count"));
            craftPicture = craftButton.transform.Find("Picture").GetComponent<RawImage>();
            craftPicture.color = Color.white;
            craftPicture.texture = Picture();
        }

        // ---------- 제작 ----------
        Button AddCraftRow(CraftPanel panel)
        {
            var last = panel.buttons[panel.buttons.Length - 1];
            var above = panel.buttons[panel.buttons.Length - 2];
            var rect = (RectTransform)last.transform;
            float step = rect.anchoredPosition.y - ((RectTransform)above.transform).anchoredPosition.y;
            var line = above.transform.Find("Line");
            if (line != null && last.transform.Find("Line") == null) Object.Instantiate(line, last.transform).name = "Line";

            var row = Object.Instantiate(last, last.transform.parent);
            row.name = "CraftJar";
            Object.DestroyImmediate(row.transform.Find("Line").gameObject);
            ((RectTransform)row.transform).anchoredPosition = rect.anchoredPosition + Vector2.up * step;
            ((RectTransform)last.transform.parent).anchoredPosition += Vector2.up * (-step * 0.5f);
            row.onClick = new Button.ButtonClickedEvent();
            row.onClick.AddListener(() =>
            {
                if (Jars.Craft()) GameUI.Instance.Toast(host.Yard.AtHome ? "새 비바리움을 만들었습니다. H를 눌러 놓으세요" : "새 비바리움을 만들었습니다. 집에 가서 놓으세요");
            });
            return row;
        }

        /// 새 비바리움을 잠깐 세워 사진을 찍는다.
        Texture Picture()
        {
            var view = new JarView(Game.tank, Jars.Starter().Snapshot(), new PlacedProp[0], new CreatureInstance[0]);
            var texture = Portraits.Of(view.root.gameObject);
            view.Destroy();
            return texture;
        }

        void ShowCraft()
        {
            string few = ColorUtility.ToHtmlStringRGB(Color.Lerp(Palette.Danger, Palette.Cream, 0.35f));
            craftName.text = $"비바리움\n<size=20>{(Jars.Full ? "더 만들 수 없습니다" : "집에 놓아두고 바꿔 멥니다. 달팽이 6마리가 더 삽니다")}</size>";
            craftCost.text = string.Join("   ", JarStore.Cost.Select(c =>
            {
                int have = Game.Vivarium.Whole(c.mat);
                string line = $"{Materials.Name(c.mat)} {have}/{c.count}";
                return have < c.count ? $"<color=#{few}>{line}</color>" : line;
            }));
            craftCount.text = Jars.Kits.ToString();
            craftButton.interactable = Jars.CanCraft;
        }

        // ---------- 관리 ----------
        public void Late()
        {
            bool open = Game.Page == Host.JarPage;
            root.gameObject.SetActive(open);
            // 카드가 화면 가운데를 쓰므로 알림은 아래로 비켜 준다.
            if (open) toast.localPosition = new Vector3(toast.localPosition.x, -470f, 0f);
            else if (drawn != null) toast.anchoredPosition = toastHome;
            if (open) Draw(); else drawn = null;
            if (Game.Page == Page.Craft) ShowCraft();

            int carried = Jars.Carried.Count();
            switchButton.gameObject.SetActive(Game.VivariumOpen && carried > 1 && Game.tank.Editor.Focused == null);
            if (switchButton.gameObject.activeSelf) switchLabel.text = $"{Jars.Active.name}   {Jars.Carried.ToList().IndexOf(Jars.Active) + 1}/{carried}   바꾸기";
        }

        void Draw()
        {
            string state = string.Join("|", Jars.All.Select(j => $"{j.name}{j.placed}{j == Jars.Active}{Jars.Eggs(j)}{Jars.Residents(j).Count(c => c != null)}")) + Jars.Kits + Jars.CarryLimit;
            if (state == drawn) return;
            drawn = state;
            for (int i = cards.childCount - 1; i >= 0; i--) Object.Destroy(cards.GetChild(i).gameObject);

            int next = (Game.player.Growth.Level / JarStore.LevelsPerJar + 1) * JarStore.LevelsPerJar;
            string more = Jars.CarryLimit < JarStore.MaxCarried ? $"   <size=22>레벨 {next}이 되면 하나 더</size>" : "";
            carriedTitle.text = $"메고 다니는 비바리움 {Jars.Carried.Count()}/{Jars.CarryLimit}{more}";
            placedTitle.text = $"집에 둔 비바리움 {Jars.Placed.Count()}/{JarStore.MaxPlaced}";
            Row(Jars.Carried.ToArray(), 270f);
            Row(Jars.Placed.ToArray(), -118f);
            hint.text = Jars.Placed.Any() ? "" : Jars.Kits > 0 ? "만들어 둔 비바리움을 마당에 놓으세요" : "C에서 비바리움을 만들어 집에 놓을 수 있습니다";
            hint.rectTransform.anchoredPosition = new Vector2(0f, Jars.Placed.Any() ? -330f : -100f);
            kitButton.gameObject.SetActive(Jars.Kits > 0 && Jars.CanPlaceMore);
            kitButton.GetComponentInChildren<Text>(true).text = $"새 비바리움 놓기 ({Jars.Kits})";
        }

        void Row(Jar[] jars, float y)
        {
            float width = jars.Length * CardWidth + (jars.Length - 1) * Gap;
            for (int i = 0; i < jars.Length; i++) Card(jars[i], new Vector2(-width * 0.5f + CardWidth * 0.5f + i * (CardWidth + Gap), y));
        }

        void Card(Jar jar, Vector2 at)
        {
            bool active = jar == Jars.Active;
            var card = PlusUi.Rect("Card", cards, Middle, Middle, at, new Vector2(CardWidth, CardHeight));
            var top = new Vector2(0.5f, 1f);
            PlusUi.Picture("Back", card, Middle, Vector2.zero, card.sizeDelta, null, Palette.Ink.Alpha(0.5f));
            PlusUi.Picture("Edge", card, top, Vector2.zero, new Vector2(CardWidth, 4f), null, active ? Palette.Gold : jar.placed ? Glow.Blue : Palette.Cream.Alpha(0.5f));
            var name = PlusUi.Label("Name", card, top, new Vector2(0f, -12f), new Vector2(CardWidth, 36f), 26, TextAnchor.MiddleCenter);
            name.text = Jars.Eggs(jar) > 0 ? $"{jar.name}   <size=20>알 {Jars.Eggs(jar)}</size>" : jar.name;
            name.color = active ? Palette.Gold : Palette.Cream;

            var residents = Jars.Residents(jar).ToArray();
            for (int i = 0; i < residents.Length; i++)
            {
                var spot = new Vector2((i % 3 - 1) * 82f, -56f - i / 3 * 72f);
                PlusUi.Picture("Slot", card, top, spot, new Vector2(74f, 66f), null, Palette.Cream.Alpha(0.08f));
                if (residents[i] == null) continue;
                var picture = PlusUi.Rect("Snail", card, top, top, spot, new Vector2(66f, 66f)).gameObject.AddComponent<RawImage>();
                picture.texture = Portraits.Of(residents[i].species.model);
                picture.color = residents[i].Fainted ? Palette.StoneDark : residents[i].tint;
                picture.raycastTarget = false;
            }

            if (jar.placed) Buttons(card, ("바꿔 메기", () => Jars.Use(jar)), Jars.CanCarryMore ? ("챙기기", () => Jars.PickUp(jar)) : default);
            else
            {
                (string, Action) down = Jars.Carried.Count() > 1 && Jars.CanPlaceMore && host.Yard.AtHome ? ("내려놓기", () => Place(jar)) : default;
                Buttons(card, active ? default : ("바꿔 메기", () => Jars.Use(jar)), down);
                if (active && down.Item1 == null)
                    PlusUi.Label("Now", card, new Vector2(0.5f, 0f), new Vector2(0f, 14f), new Vector2(CardWidth, 40f), 22, TextAnchor.MiddleCenter).text = "지금 메고 있음";
            }
        }

        static void Buttons(Transform card, params (string label, Action action)[] buttons)
        {
            var shown = buttons.Where(b => b.label != null).ToArray();
            for (int i = 0; i < shown.Length; i++)
            {
                float x = (i - (shown.Length - 1) * 0.5f) * 134f;
                PlusUi.TextButton(shown[i].label, card, new Vector2(0.5f, 0f), new Vector2(x, 10f), new Vector2(126f, 46f), shown[i].label, 23, shown[i].action);
            }
        }

        void Place(Jar jar)
        {
            Game.ClosePage();
            host.Yard.StartPlacing(jar);
        }
    }
}
