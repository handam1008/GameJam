using System.Linq;
using System.Reflection;
using SnailPlus;
using TinyWorld;
using UnityEngine;
using UnityEngine.UI;

namespace BasePlus
{
    /// 교배할 수 있는 짝이 있을 때 번식 화면을 처음 열면 한 번만 나오는 교배 편: 선택 → 선택 → 알 낳기 → 교배하는 모습 → 한마디.
    /// 원래 화면과 단추를 그대로 쓰고, 짧은 글과 누를 곳의 테두리만 얹는다.
    public class BreedLesson
    {
        const float TellSeconds = 6f, FadeSeconds = 0.25f, FrameGap = 6f, FrameWidth = 4f;
        const string Ending = "교배로만 얻을 수 있는 달팽이들이 있답니다!";

        readonly Host host;
        readonly RectTransform root, frame;
        readonly CanvasGroup board;
        readonly Text say;
        readonly CreatureInstance[] pair;
        readonly Vector3[] corners = new Vector3[4];
        bool guiding, laid;
        int picked, eggs;
        float tell;

        GameManager Game => host.Game;
        Vivarium Home => Game.Vivarium;
        VivariumPanel Panel => host.Ui.vivarium;

        public bool Finished { get; private set; }

        public BreedLesson(Host host, BaseSave data)
        {
            this.host = host;
            // 고른 두 마리는 밖에서 볼 수 없게 되어 있어 직접 찾아 쓴다. 찾지 못하면 교배 편을 열지 않는다.
            pair = typeof(VivariumPanel).GetField("pair", BindingFlags.Instance | BindingFlags.NonPublic)?.GetValue(Panel) as CreatureInstance[];
            Finished = data.breed || pair == null;

            var page = host.Ui.craftPage.transform;
            root = PlusUi.Screen("BreedLesson", page.parent);
            root.SetSiblingIndex(page.GetSiblingIndex() + 1);
            var group = root.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = group.interactable = false;

            var top = new Vector2(0.5f, 1f);
            var plate = PlusUi.Rect("Board", root, top, top, new Vector2(0f, -84f), new Vector2(760f, 84f));
            board = plate.gameObject.AddComponent<CanvasGroup>();
            board.alpha = 0f;
            // 할 일 상자와 같은 판을 쓴다.
            var look = host.Ui.objective.transform.parent.GetComponent<Image>();
            var back = PlusUi.Picture("Back", plate, Vector2.one * 0.5f, Vector2.zero, plate.sizeDelta, look != null ? look.sprite : null, look != null ? look.color : Palette.Ink.Alpha(0.62f));
            if (look != null) back.type = look.type;
            say = PlusUi.Label("Say", plate, Vector2.one * 0.5f, Vector2.zero, plate.sizeDelta, 30, TextAnchor.MiddleCenter);

            frame = PlusUi.Rect("Frame", root, Vector2.one * 0.5f, Vector2.one * 0.5f, Vector2.zero, Vector2.zero);
            Side("Left", Vector2.zero, new Vector2(0f, 1f), new Vector2(FrameWidth, 0f));
            Side("Right", new Vector2(1f, 0f), Vector2.one, new Vector2(FrameWidth, 0f));
            Side("Bottom", Vector2.zero, new Vector2(1f, 0f), new Vector2(0f, FrameWidth));
            Side("Top", new Vector2(0f, 1f), Vector2.one, new Vector2(0f, FrameWidth));
            root.gameObject.SetActive(false);
        }

        void Side(string name, Vector2 low, Vector2 high, Vector2 size)
        {
            var line = PlusUi.Picture(name, frame, Vector2.one * 0.5f, Vector2.zero, size, null, Palette.Gold).rectTransform;
            (line.anchorMin, line.anchorMax, line.pivot) = (low, high, Vector2.one * 0.5f);
            (line.anchoredPosition, line.sizeDelta) = (Vector2.zero, size);
        }

        public void Save(BaseSave data) => data.breed = Finished;

        /// 비바리움 화면이 다 그려진 뒤에 부른다.
        public void Late()
        {
            if (Finished && !laid) return;
            bool open = Game.VivariumOpen && !host.Tutorial.Teaching;
            root.gameObject.SetActive(open);
            if (!open)
            {
                guiding = laid = false;
                board.alpha = 0f;
                return;
            }
            string line = laid ? Watch() : Guide();
            if (line != null) say.text = line;
            board.alpha = Mathf.MoveTowards(board.alpha, line != null ? 1f : 0f, Time.deltaTime / FadeSeconds);
            if (!laid && !guiding) Point(null);
        }

        // ---------- 1. 선택, 선택, 알 낳기 ----------
        string Guide()
        {
            if (guiding && !Panel.breed.activeSelf)
            {
                guiding = false;
                if (Home.Eggs.Count > eggs) Lay();
                return null;
            }
            if (!Panel.breed.activeSelf) return null;
            if (!guiding)
            {
                // 레벨이 모자라는 등 아직 짝이 없으면, 원래 화면이 까닭을 알려 주고 다음에 다시 연다.
                if (!Home.Residents.Any(c => Partner(c) != null)) return null;
                guiding = true;
                picked = 0;
                // 화면을 열면 저절로 골라 주는 두 마리를 비워, 직접 고르게 한다.
                pair[0] = pair[1] = null;
            }
            eggs = Home.Eggs.Count;

            CreatureInstance one = pair[0] ?? pair[1], mate = one != null ? Partner(one) : null;
            bool ready = Home.Blocked(pair[0], pair[1]) == null;
            int now = ready ? 2 : one != null ? 1 : 0;
            if (now > picked) Sfx.Play(Sound.Orb, 0.6f, 0f, 1f + now * 0.1f);
            picked = now;
            if (ready)
            {
                Point(Panel.layButton.transform as RectTransform);
                return "알 낳기를 눌러 주세요";
            }
            if (one == null)
            {
                Point(CellOf(Home.Residents.First(c => Partner(c) != null)));
                return "첫 번째 달팽이를 선택하세요";
            }
            // 짝이 없는 달팽이를 골랐으면 다시 눌러 빼게 한다.
            Point(CellOf(mate ?? one));
            return mate != null ? "두 번째 달팽이를 선택하세요" : "짝이 없는 달팽이예요. 다시 눌러 빼 주세요";
        }

        CreatureInstance Partner(CreatureInstance c) => Home.Residents.FirstOrDefault(other => other != c && Home.Blocked(c, other) == null);

        RectTransform CellOf(CreatureInstance c)
        {
            int slot = System.Array.IndexOf(Home.Slots, c);
            return slot >= 0 && slot < Panel.residents.Length ? Panel.residents[slot].transform as RectTransform : null;
        }

        // ---------- 2. 교배하는 모습, 한마디 ----------
        void Lay()
        {
            laid = Finished = true;
            tell = 0f;
            Point(null);
            host.Write();
        }

        string Watch()
        {
            if (tell <= 0f && Mating.Busy) return null;
            if (tell <= 0f) Sfx.Play(Sound.Fanfare, 0.5f, 0f, 1.2f);
            tell += Time.deltaTime;
            if (tell < TellSeconds) return Ending;
            if (tell < TellSeconds + FadeSeconds) return null;
            laid = false;
            root.gameObject.SetActive(false);
            return null;
        }

        /// 누를 곳에 테두리를 두른다.
        void Point(RectTransform target)
        {
            bool on = target != null && target.gameObject.activeInHierarchy;
            frame.gameObject.SetActive(on);
            if (!on) return;
            target.GetWorldCorners(corners);
            Vector2 low = root.InverseTransformPoint(corners[0]), high = root.InverseTransformPoint(corners[2]);
            float gap = FrameGap + Mathf.Sin(Time.unscaledTime * 5f) * 3f;
            frame.anchoredPosition = (low + high) * 0.5f - root.rect.center;
            frame.sizeDelta = high - low + Vector2.one * (gap * 2f);
        }
    }
}
