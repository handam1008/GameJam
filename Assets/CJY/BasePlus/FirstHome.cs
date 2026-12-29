using System.Linq;
using SnailPlus;
using TinyWorld;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace BasePlus
{
    /// 첫 비바리움을 멘 직후의 짧은 장면: 카메라가 등으로 다가가고 → 잡은 달팽이가 들어온다. Tab을 누르면 비바리움 안에서 HomeLesson이 이어진다.
    /// 메뉴가 열린 상태를 빌려 쓰므로 조작과 싸움은 저절로 멈춘다.
    public class FirstHome
    {
        const Page ScenePage = (Page)22;
        const float EnterAt = 1.3f, EnterSeconds = 1.3f, AskAt = EnterAt + EnterSeconds + 0.4f;
        const float ViewSize = 1.15f, Fov = 38f;
        /// 비바리움 안의 자리. 뒤쪽 유리(-Z)로 들여다본다.
        static readonly Vector3 LandSnail = new Vector3(-1.9f, 0f, -1.7f), LandGrass = new Vector3(0.7f, 0f, -2.9f);

        readonly Host host;
        readonly RectTransform root, ask;
        readonly CanvasGroup prompt;
        readonly Text caption;
        CreatureInstance snail;
        Transform view;
        Vector3 from, home, dish, fromCamera, eye, look;
        Quaternion fromTurn;
        float clock, homeSize, size, fromFov;
        bool landed;

        GameManager Game => host.Game;
        VivariumTank Tank => Game.tank;
        public bool Playing { get; private set; }

        public FirstHome(Host host)
        {
            this.host = host;
            var page = host.Ui.craftPage.transform;
            root = PlusUi.Screen("FirstHome", page.parent);
            root.SetSiblingIndex(page.GetSiblingIndex() + 1);
            var middle = new Vector2(0.5f, 0f);
            caption = PlusUi.Label("Caption", root, middle, new Vector2(0f, 190f), new Vector2(1200f, 50f), 36, TextAnchor.MiddleCenter);

            ask = PlusUi.Rect("Ask", root, middle, middle, new Vector2(0f, 110f), new Vector2(460f, 60f));
            PlusUi.Picture("Back", ask, Vector2.one * 0.5f, Vector2.zero, ask.sizeDelta, null, Palette.Ink.Alpha(0.6f));
            PlusUi.Label("Key", ask, Vector2.one * 0.5f, Vector2.zero, ask.sizeDelta, 28, TextAnchor.MiddleCenter).text = "<color=#FFCB5C>Tab</color> 비바리움 안으로 들어가기";
            prompt = ask.gameObject.AddComponent<CanvasGroup>();

            root.gameObject.SetActive(false);
        }

        /// 보여 줄 달팽이가 없으면 false
        public bool Begin()
        {
            snail = Game.Vivarium.Residents.LastOrDefault(c => Tank.ViewOf(c) != null && Tank.ViewOf(c).gameObject.activeSelf);
            if (snail == null || Tank.Opened) return false;
            Game.TogglePage(ScenePage);
            if (Game.Page != ScenePage) return false;
            Playing = true;
            clock = 0f;
            landed = false;
            view = Tank.ViewOf(snail);
            homeSize = view.localScale.x;
            // 갓 잡은 달팽이는 작아서, 이 장면에서만 알아보기 좋은 크기로 키운다.
            size = Mathf.Max(homeSize, ViewSize / Mathf.Max(0.3f, snail.species.height));
            home = Spot(LandSnail, false);
            dish = Spot(LandGrass, true);
            from = new Vector3(5.5f, 9f, 2f);
            var camera = Game.view.GetComponent<Camera>();
            (fromCamera, fromTurn, fromFov) = (camera.transform.position, camera.transform.rotation, camera.fieldOfView);
            eye = new Vector3(0f, 6.4f, -14f);
            look = new Vector3(0f, 1.6f, 0f);
            root.gameObject.SetActive(true);
            caption.text = "";
            prompt.alpha = 0f;
            return true;
        }

        /// 헤엄치는 달팽이는 물에, 나머지는 물 없는 곳에 둔다. 바라는 자리에서 가까운 곳부터 찾는다.
        Vector3 Spot(Vector3 wish, bool food)
        {
            bool swims = snail.species.swims;
            var best = wish;
            float nearest = float.MaxValue;
            for (float x = -3f; x <= 3f; x += 0.4f)
                for (float z = -3f; z <= 2f; z += 0.4f)
                {
                    float depth = Tank.Sim.WaterDepth(x, z), away = (x - wish.x) * (x - wish.x) + (z - wish.z) * (z - wish.z);
                    if (food && new Vector2(x - home.x, z - home.z).magnitude < 1.6f) continue;
                    if (away >= nearest || Tank.Sim.Sample(Tank.Sim.rock, x, z) > 0.25f || (swims ? depth < 0.4f : depth > 0.1f)) continue;
                    nearest = away;
                    best = new Vector3(x, 0f, z);
                }
            return best;
        }

        public void Update()
        {
            if (!Playing) return;
            if (Game.Page != ScenePage) { End(); return; }
            var keys = Keyboard.current;
            // 다른 화면을 여는 키는 이번 프레임만 흘려보낸다. Esc는 그대로 장면을 닫는다.
            if (keys == null) return;
            // 장면을 닫아 두면 원래 게임이 같은 Tab으로 비바리움을 펼친다.
            if (keys.tabKey.wasPressedThisFrame && clock >= AskAt) End();
            else if (keys.mKey.wasPressedThisFrame || keys.bKey.wasPressedThisFrame || keys.cKey.wasPressedThisFrame || keys.tabKey.wasPressedThisFrame) Game.enabled = false;
        }

        /// 카메라와 등짐이 모두 자리를 잡은 뒤에 부른다.
        public void Late()
        {
            if (!Playing) return;
            float dt = Time.deltaTime;
            clock += dt;
            if (view == null) { End(); return; }
            Crawl(dt);
            Say(dt);
            Film(dt);
        }

        static float Smooth(float from, float to, float t) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from, to, t));

        void Crawl(float dt)
        {
            float into = Mathf.Clamp01((clock - EnterAt) / EnterSeconds), scale = size;
            var facing = Quaternion.LookRotation(new Vector3(dish.x - home.x, 0f, dish.z - home.z));
            Vector3 at;
            if (into < 1f)
            {
                // 주인공 어깨 너머에서 포물선을 그리며 뚜껑 없는 위쪽으로 들어온다.
                at = Vector3.Lerp(from, Rest(home), into) + Vector3.up * (Mathf.Sin(into * Mathf.PI) * 3f);
                view.localRotation = facing * Quaternion.Euler(0f, (1f - into) * 540f, 0f);
                scale *= Smooth(0f, 0.25f, into);
            }
            else
            {
                if (!landed)
                {
                    landed = true;
                    Tank.Pulse();
                    Sfx.Play(Sound.EnterJar, 0.8f);
                    if (snail.species.swims) Tank.Sim.Ripple(home.x, home.z, 0.25f);
                }
                at = Rest(home);
                view.localRotation = Quaternion.Slerp(view.localRotation, facing, 1f - Mathf.Exp(-9f * dt));
            }
            view.localPosition = at;
            view.localScale = Vector3.one * Mathf.Max(0.001f, scale);
        }

        Vector3 Rest(Vector3 p) => new Vector3(p.x, Mathf.Max(Tank.Sim.Ground(p.x, p.z), Tank.Sim.Surface(p.x, p.z) - (snail.species.swims ? 0.5f : 0.1f)), p.z);

        void Say(float dt)
        {
            string name = Plus.Book.NameOf(snail);
            caption.text = clock < EnterAt ? "" : landed ? "안에 들어가 풀을 놓고 돌봐 줍시다" : $"{name}, 새 집으로";
            prompt.alpha = Mathf.MoveTowards(prompt.alpha, clock >= AskAt ? 1f : 0f, dt / 0.2f);
            ask.localScale = Vector3.one * (1f + Mathf.Sin(clock * 4f) * 0.02f);
        }

        void Film(float dt)
        {
            var camera = Game.view.GetComponent<Camera>();
            // 들어올 때까지는 비바리움 전체를, 그 뒤에는 달팽이를 가까이 본다.
            float close = Smooth(EnterAt + EnterSeconds * 0.5f, AskAt + 0.4f, clock);
            var middle = Vector3.Lerp(home, dish, 0.5f);
            middle.y = Tank.Sim.Surface(middle.x, middle.z) + 0.5f;
            var wantEye = Vector3.Lerp(new Vector3(0f, 6.4f, -14f), new Vector3(middle.x * 0.8f, middle.y + 3f, middle.z - 6.6f), close);
            var wantLook = Vector3.Lerp(new Vector3(0f, 1.6f, 0f), middle, close);
            float ease = 1f - Mathf.Exp(-4f * dt);
            eye = Vector3.Lerp(eye, wantEye, ease);
            look = Vector3.Lerp(look, wantLook, ease);
            // 등과 함께 움직여야 비바리움이 화면에서 흔들리지 않는다.
            var anchor = Tank.transform.position;
            var frame = Tank.transform.rotation;
            float unit = Tank.transform.lossyScale.x;
            Vector3 at = anchor + frame * (eye * unit), target = anchor + frame * (look * unit);
            var turn = Quaternion.LookRotation(target - at);
            float into = Smooth(0f, EnterAt, clock);
            camera.transform.SetPositionAndRotation(Vector3.Lerp(fromCamera, at, into), Quaternion.Slerp(fromTurn, turn, into));
            camera.fieldOfView = Mathf.Lerp(fromFov, Fov, into);
        }

        void End()
        {
            Playing = false;
            root.gameObject.SetActive(false);
            Game.view.GetComponent<Camera>().fieldOfView = fromFov;
            if (view != null) view.localScale = Vector3.one * homeSize;
            if (Game.Page == ScenePage) Game.ClosePage();
        }
    }
}
