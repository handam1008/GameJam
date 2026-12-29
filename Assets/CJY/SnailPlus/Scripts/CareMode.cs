using System;
using System.Collections.Generic;
using System.Linq;
using TinyWorld;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace SnailPlus
{
    /// 돌보기: 달팽이 한 마리를 빈 유리 상자에 따로 두고 쓰다듬고, 먹이고, 씻기고, 놀아 준다.
    public class CareMode
    {
        enum Act { None, Pet, Eat, Wash, Play, Refuse }
        enum Want { None, Pet, Food, Wash, Play }

        class Gauge { public RectTransform fill; public Image image; public float shown; }
        class Heart { public Image image; public Vector2 at; public float life, drift; }
        class Choice { public Button button; public Text note; }

        const float GaugeWidth = 230f, GaugeHeight = 12f;
        const float BubbleHeight = 76f, BubbleTail = 22f, ToastGap = 8f;
        const float PetPixels = 170f, PetHold = 0.35f;
        const float WantSeconds = 9f, PlayRest = 5f;
        const float Full = 95f, Low = 50f;
        const float PotentialGift = 0.15f;
        const float SunSide = 25f, FadeSeconds = 0.35f;

        readonly GameManager game;
        readonly TankCamera camera;
        CareStage stage;
        readonly Image fade;
        readonly Action left;
        readonly RectTransform root, bubble;
        readonly CanvasGroup bubbleGroup;
        readonly RectTransform toast;
        readonly Vector2 toastHome;
        readonly Text title, bubbleText, loveText;
        readonly Image[] hearts;
        readonly Gauge food, clean, mood;
        readonly Choice pet, feed, cake, wash, play;
        readonly Image hand;
        readonly PetPalm palm;
        readonly List<Heart> flying = new List<Heart>();

        CreatureInstance snail;
        SnailRecord record;
        Vector3 home;
        Quaternion homeTurn, facing;
        bool away;
        float top, chat;
        string chatter;
        float yaw, time, actTime, actLength, petted, petHold, wantLeft, playLeft, sayLeft, splash;
        string said, wish;
        Act act;
        Want want;
        Transform item;

        public bool Open { get; private set; }

        Vivarium Home => game.Vivarium;
        Transform Body => game.tank.ViewOf(snail);
        float Height => snail.species.height * Body.localScale.x;

        public CareMode(GameManager game, TankCamera camera, Action left)
        {
            this.game = game;
            this.camera = camera;
            this.left = left;
            var config = Plus.Config;
            var panel = GameUI.Instance.vivarium.transform;
            root = PlusUi.Screen("CareMode", panel.parent);
            root.SetSiblingIndex(panel.GetSiblingIndex() + 1);
            PlusUi.TextButton("Exit", root, Vector2.one, new Vector2(-32f, -24f), new Vector2(150f, 40f), "돌아가기 Esc", 22, Exit);

            var corner = new Vector2(0f, 1f);
            title = PlusUi.Label("Name", root, corner, new Vector2(64f, -56f), new Vector2(600f, 56f), 42, TextAnchor.MiddleLeft);
            hearts = Enumerable.Range(0, SnailRecord.LoveSteps.Length)
                .Select(i => PlusUi.Picture($"Heart{i + 1}", root, corner, new Vector2(64f + i * 42f, -124f), Vector2.one * 36f, config.heart, Color.white)).ToArray();
            loveText = PlusUi.Label("Love", root, corner, new Vector2(286f, -124f), new Vector2(420f, 36f), 22, TextAnchor.MiddleLeft);
            food = MakeGauge("배부름", config.leaf, 0);
            clean = MakeGauge("깨끗함", config.drop, 1);
            mood = MakeGauge("기분", config.smile, 2);

            pet = MakeChoice("쓰다듬기", config.hand, 0, () => Begin(Act.Pet, 1.4f));
            feed = MakeChoice("풀 먹이기", config.leaf, 1, () => Feed(false));
            cake = MakeChoice("꿀떡 먹이기", config.cake, 2, () => Feed(true));
            wash = MakeChoice("씻기기", config.drop, 3, Wash);
            play = MakeChoice("놀아주기", config.ball, 4, Play);

            bubble = PlusUi.Rect("Bubble", root, Vector2.one * 0.5f, new Vector2(0.5f, 0f), Vector2.zero, new Vector2(200f, BubbleHeight));
            bubbleGroup = bubble.gameObject.AddComponent<CanvasGroup>();
            bubbleGroup.blocksRaycasts = false;
            var back = PlusUi.Picture("Back", bubble, Vector2.zero, Vector2.zero, Vector2.zero, config.bubble, Palette.Cream);
            back.type = Image.Type.Sliced;
            back.pixelsPerUnitMultiplier = 2f;
            back.rectTransform.anchorMax = Vector2.one;
            back.rectTransform.offsetMin = new Vector2(0f, BubbleTail);
            PlusUi.Picture("Tail", bubble, new Vector2(0.5f, 0f), Vector2.zero, new Vector2(28f, BubbleTail + 2f), config.bubbleTail, Palette.Cream);
            bubbleText = PlusUi.Label("Text", bubble, new Vector2(0.5f, 1f), Vector2.zero, new Vector2(200f, BubbleHeight - BubbleTail), 24, TextAnchor.MiddleCenter);
            bubbleText.color = Palette.Ink;
            foreach (var outline in bubbleText.GetComponents<Shadow>()) UnityEngine.Object.Destroy(outline);
            hand = PlusUi.Picture("Hand", root, Vector2.zero, Vector2.zero, Vector2.one * 58f, config.hand, Palette.Cream);
            hand.rectTransform.pivot = Vector2.one * 0.5f;
            palm = new PetPalm(root, hand);
            root.gameObject.SetActive(false);
            fade = PlusUi.Screen("CareFade", panel.parent).gameObject.AddComponent<Image>();
            fade.transform.SetSiblingIndex(root.GetSiblingIndex() + 1);
            fade.raycastTarget = false;
            fade.enabled = false;
            toast = (RectTransform)GameUI.Instance.toastGroup.transform;
            toastHome = toast.anchoredPosition;
            Plus.Early += GoHome;
        }

        Gauge MakeGauge(string name, Sprite icon, int row)
        {
            var corner = new Vector2(0f, 1f);
            float y = -190f - row * 46f;
            PlusUi.Picture(name + " 그림", root, corner, new Vector2(64f, y), Vector2.one * 30f, icon, Palette.Cream);
            PlusUi.Label(name, root, corner, new Vector2(104f, y), new Vector2(80f, 30f), 22, TextAnchor.MiddleLeft).text = name;
            var back = PlusUi.Picture(name + " 막대", root, corner, new Vector2(184f, y - 9f), new Vector2(GaugeWidth, GaugeHeight), null, Palette.Ink.Alpha(0.6f));
            var fill = PlusUi.Picture("Fill", back.transform, new Vector2(0f, 0.5f), Vector2.zero, new Vector2(GaugeWidth, GaugeHeight), null, Palette.Heal);
            return new Gauge { fill = fill.rectTransform, image = fill };
        }

        Choice MakeChoice(string name, Sprite icon, int index, Action clicked)
        {
            var button = PlusUi.TextButton(name, root, new Vector2(0.5f, 0f), new Vector2((index - 2) * 170f, 36f), new Vector2(150f, 132f), name, 24, () => { if (act == Act.None || act == Act.Pet) clicked(); });
            var label = button.GetComponentInChildren<Text>(true);
            label.rectTransform.anchorMin = label.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            label.rectTransform.anchoredPosition = new Vector2(0f, 40f);
            label.rectTransform.sizeDelta = new Vector2(150f, 32f);
            PlusUi.Picture("Icon", button.transform, new Vector2(0.5f, 1f), new Vector2(0f, -4f), Vector2.one * 62f, icon, Palette.Cream);
            var note = PlusUi.Label("Note", button.transform, new Vector2(0.5f, 0f), new Vector2(0f, 4f), new Vector2(150f, 26f), 18, TextAnchor.MiddleCenter);
            return new Choice { button = button, note = note };
        }

        public void Enter(CreatureInstance creature)
        {
            Open = true;
            snail = creature;
            record = Plus.Book.Of(creature);
            yaw = game.atmosphere.sun.transform.eulerAngles.y - game.tank.transform.eulerAngles.y - SunSide;
            facing = Quaternion.Euler(0f, yaw + 180f - 28f, 0f);
            stage = stage ?? new CareStage(game.tank);
            top = Body.GetComponentsInChildren<Renderer>().Max(r => r.bounds.max.y) - Body.position.y;
            stage.Show(Height, yaw);
            BrightLight();
            GoStage();
            Cover();
            act = Act.None;
            petted = petHold = splash = playLeft = time = 0f;
            food.shown = record.food;
            clean.shown = record.clean;
            mood.shown = record.mood;
            root.gameObject.SetActive(true);
            want = Want.None;
            wantLeft = 2.5f;
            if (record.food < 35f) { Say(Line(Moment.Hungry)); chat = Plus.Config.lines.restSeconds; }
            else Chat();
            Sfx.Play(Sound.Page, 0.5f, 0f, 1.4f);
        }

        public void Exit()
        {
            if (!Open) return;
            Open = false;
            DropItem();
            foreach (var heart in flying) UnityEngine.Object.Destroy(heart.image.gameObject);
            flying.Clear();
            palm.Clear();
            root.gameObject.SetActive(false);
            toast.anchoredPosition = toastHome;
            Cursor.visible = true;
            Plus.Book.Touch();
            GoHome();
            stage.Hide();
            if (game.VivariumOpen) { game.tank.Mood.Light(); Cover(); }
            left();
            camera.Skip();
        }

        /// 게임이 달팽이를 움직이는 동안은 비바리움에, 화면에 그릴 때만 유리 상자에 둔다.
        void GoStage()
        {
            home = Body.localPosition;
            homeTurn = Body.localRotation;
            Body.localPosition = CareStage.Spot;
            away = true;
        }

        void GoHome()
        {
            if (!away) return;
            away = false;
            if (Body == null) return;
            Body.localPosition = home;
            Body.localRotation = homeTurn;
        }

        /// 비바리움 조명이 달밤이어도 낮처럼 밝게 비춘다.
        void BrightLight() => game.atmosphere.Relight(Palette.Sun, 1.2f, new Color(0.2f, 0.27f, 0.36f), new Color(0.19f, 0.18f, 0.24f), new Color(0.2f, 0.14f, 0.12f));

        void Cover()
        {
            camera.Skip();
            fade.color = Palette.Cream;
            fade.enabled = true;
        }

        void Uncover()
        {
            if (!fade.enabled) return;
            float alpha = fade.color.a - Time.unscaledDeltaTime / FadeSeconds;
            fade.color = Palette.Cream.Alpha(alpha);
            fade.enabled = alpha > 0f;
        }

        Vector3 Eye => Center + Quaternion.Euler(9f, yaw, 0f) * Vector3.back * (Height * 4.6f);
        Vector3 Center => Body.localPosition + Vector3.up * (Height * 0.5f);

        public void Tick()
        {
            Uncover();
            if (!Open) return;
            if (Body == null) { Exit(); return; }
            if (!away) GoStage();
            float dt = Time.deltaTime;
            time += dt;
            playLeft = Mathf.Max(0f, playLeft - dt);
            camera.Drive(Eye, Center + Vector3.up * (Height * 0.12f));
            TouchSnail();
            Perform(dt);
            Wish(dt);
            Show(dt);
        }

        // ---- 손길

        void TouchSnail()
        {
            var mouse = Mouse.current;
            petHold -= Time.deltaTime;
            bool near = false;
            if (mouse != null)
            {
                bool overUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
                var ray = camera.PointerRay(mouse.position.ReadValue());
                near = !overUi && Vector3.Cross(ray.direction, Center - ray.origin).magnitude < Height * 0.75f;
                RectTransformUtility.ScreenPointToLocalPointInRectangle(root, mouse.position.ReadValue(), null, out var point);
                hand.rectTransform.anchoredPosition = point + root.rect.size * 0.5f;
                if (near && mouse.leftButton.isPressed && (act == Act.None || act == Act.Pet))
                {
                    float moved = mouse.delta.ReadValue().magnitude;
                    petted += moved;
                    if (moved > 0.5f) petHold = PetHold;
                    if (petted >= PetPixels) { petted = 0f; Stroke(); }
                }
            }
            // 단추로 쓰다듬을 때는 손이 스스로 달팽이 등을 오간다.
            bool alone = act == Act.Pet && petHold <= 0f;
            if (alone)
            {
                var across = Quaternion.Euler(0f, yaw, 0f) * Vector3.right * (Mathf.Sin(actTime * 9f) * Height * 0.42f);
                if (PlusUi.Project(camera.Camera, root, World(Body.localPosition + across + Vector3.up * (top * 0.65f)), out var onBack))
                    hand.rectTransform.anchoredPosition = onBack + root.rect.size * 0.5f;
            }
            hand.enabled = near || alone;
            palm.Tick(alone || near && petHold > 0f, Time.deltaTime);
            hand.rectTransform.localRotation = Quaternion.Euler(0f, 0f, petHold > 0f || alone ? Mathf.Sin(time * 16f) * 14f : 0f);
            Cursor.visible = !near;
        }

        void Stroke()
        {
            bool pleased = record.mood < 100f;
            record.mood = Mathf.Min(100f, record.mood + 5f);
            Love(pleased ? 1f : 0.2f, Want.Pet);
            Pop(pleased ? 2 : 1);
            palm.Burst();
            Sfx.Play(Sound.Orb, 0.35f, 0.1f, 1.4f);
        }

        // ---- 돌보는 일

        void Begin(Act next, float seconds)
        {
            DropItem();
            act = next;
            actTime = 0f;
            actLength = seconds;
        }

        void Refuse(string reason)
        {
            Begin(Act.Refuse, 0.6f);
            Say(reason);
            Sfx.Play(Sound.Deny, 0.5f);
        }

        void Feed(bool sweet)
        {
            if (record.food >= Full) { Refuse(Line(Moment.Full)); return; }
            bool cabbage = !sweet && Cabbages.Count > 0;
            if (sweet) game.Workshop.Use(Craft.Cake); else if (cabbage) Cabbages.Count--; else Home.Give(Mat.Fiber, -1f);
            Begin(Act.Eat, 2.2f);
            var weed = game.database.PropNamed("Nature_Weed");
            var head = VillageGoods.Now != null ? VillageGoods.Now.cabbage : null;
            Hold(cabbage && head != null ? head : sweet || weed == null ? game.database.cake : weed.model, Height * 0.42f);
            item.name = sweet ? "Cake" : cabbage ? "Cabbage" : "Leaf";
        }

        void Wash()
        {
            if (record.clean >= Full) { Refuse(Line(Moment.Clean)); return; }
            Home.Give(Mat.Water, -1f);
            Begin(Act.Wash, 2.2f);
            Sfx.Play(Sound.Water, 0.5f);
        }

        void Play()
        {
            if (snail.Fainted) { Refuse(Line(Moment.Weak)); return; }
            if (record.food < 15f) { Refuse(Line(Moment.TooHungry)); return; }
            Begin(Act.Play, 3f);
            playLeft = PlayRest + actLength;
            item = GameObject.CreatePrimitive(PrimitiveType.Sphere).transform;
            UnityEngine.Object.Destroy(item.GetComponent<Collider>());
            item.GetComponent<Renderer>().sharedMaterial = Plus.Config.ballMaterial;
            item.SetParent(game.tank.transform, false);
            item.localScale = Vector3.one * Height * 0.32f;
            Sfx.Play(Sound.Jump, 0.6f);
        }

        void Hold(GameObject model, float size)
        {
            item = UnityEngine.Object.Instantiate(model, game.tank.transform).transform;
            item.localPosition = Vector3.zero;
            var renderers = item.GetComponentsInChildren<Renderer>();
            var bounds = renderers[0].bounds;
            foreach (var r in renderers) bounds.Encapsulate(r.bounds);
            item.localScale *= size / Mathf.Max(0.01f, bounds.size.y, bounds.size.x);
        }

        void DropItem()
        {
            if (item != null) UnityEngine.Object.Destroy(item.gameObject);
            item = null;
        }

        void Finish()
        {
            var done = act;
            bool sweet = item != null && item.name == "Cake", cabbage = item != null && item.name == "Cabbage";
            act = Act.None;
            DropItem();
            switch (done)
            {
                case Act.Pet:
                    Stroke();
                    break;
                case Act.Eat:
                    record.food = Mathf.Min(100f, record.food + (sweet ? 60f : cabbage ? 50f : 30f));
                    record.mood = Mathf.Min(100f, record.mood + (sweet ? 18f : cabbage ? 10f : 4f));
                    snail.HpRatio += sweet ? 0.5f : cabbage ? Cabbages.Hp : 0.1f;
                    if (cabbage) snail.growth.Gain(Cabbages.Exp);
                    Love(sweet ? 5f : cabbage ? 3f : 2f, Want.Food);
                    Pop(sweet ? 6 : 3);
                    Say(Line(sweet ? Moment.Cake : Moment.Ate));
                    break;
                case Act.Wash:
                    record.clean = 100f;
                    record.mood = Mathf.Min(100f, record.mood + 4f);
                    Love(2f, Want.Wash);
                    Pop(3);
                    Fx.Burst(World(Center), Palette.Cream, 18, 2.4f);
                    Say(Line(Moment.Washed));
                    break;
                case Act.Play:
                    record.mood = Mathf.Min(100f, record.mood + 28f);
                    record.food = Mathf.Max(0f, record.food - 8f);
                    record.clean = Mathf.Max(0f, record.clean - 6f);
                    Love(3f, Want.Play);
                    Pop(5);
                    Say(Line(Moment.Played));
                    break;
            }
            Plus.Book.Touch();
        }

        void Love(float amount, Want answers)
        {
            if (want == answers)
            {
                amount *= 2f;
                want = Want.None;
                wantLeft = WantSeconds;
            }
            int before = record.Hearts;
            record.love += amount;
            if (record.Hearts == before) return;
            snail.potential = Mathf.Min(Vivarium.MaxPotential, snail.potential + PotentialGift);
            Fx.Confetti(World(Center + Vector3.up * Height), 40);
            Sfx.Play(Sound.LevelUp, 0.8f, 0f, 1.2f);
            GameUI.Instance.Toast($"{Korean.With(Plus.Book.NameOf(snail))} 친해졌습니다   잠재력 +{Vivarium.PotentialText(PotentialGift)}");
        }

        // ---- 몸짓

        Vector3 World(Vector3 local) => game.tank.transform.TransformPoint(local);

        void Perform(float dt)
        {
            var body = Body;
            var model = body.GetChild(0);
            float scale = body.localScale.x;
            Vector3 toEye = Quaternion.Euler(0f, yaw, 0f) * Vector3.back, side = Quaternion.Euler(0f, yaw, 0f) * Vector3.right;
            float turn = yaw + 180f - 28f;
            float hop = 0f, nod = 0f, roll = 0f, squash = 0f;

            bool petting = petHold > 0f || act == Act.Pet;
            if (petting)
            {
                squash = 0.1f + Mathf.Sin(time * 9f) * 0.05f;
                roll = Mathf.Sin(time * 7f) * 5f;
            }
            if (act != Act.None)
            {
                actTime += dt;
                float k = Mathf.Clamp01(actTime / actLength);
                switch (act)
                {
                    case Act.Eat:
                        turn = yaw + 180f - 50f;
                        nod = Mathf.Sin(actTime * 13f) * 7f + 4f;
                        var mouth = Quaternion.Euler(0f, turn, 0f) * Vector3.forward * (Height * 0.95f);
                        item.localPosition = body.localPosition + mouth + Vector3.up * (Height * 0.02f + Height * 0.6f * (1f - Mathf.Clamp01(k * 6f)));
                        item.localScale *= Mathf.Pow(0.3f, dt / actLength);
                        if ((splash -= dt) < 0f) { splash = 0.36f; Fx.Burst(World(item.localPosition), item.name == "Cake" ? Palette.Gold : Palette.Leaf, 4, 1.3f); Sfx.Play(Sound.Eat, 0.45f); }
                        break;
                    case Act.Wash:
                        roll = Mathf.Sin(time * 22f) * 7f;
                        if ((splash -= dt) < 0f)
                        {
                            splash = 0.07f;
                            var top = Center + new Vector3(UnityEngine.Random.Range(-0.5f, 0.5f), 0.9f, UnityEngine.Random.Range(-0.5f, 0.5f)) * Height;
                            Fx.Burst(World(top), Color.Lerp(Palette.Water, Palette.Cream, UnityEngine.Random.value * 0.7f), 3, 1.2f);
                        }
                        break;
                    case Act.Play:
                        float beat = actTime * 2f;
                        hop = Mathf.Abs(Mathf.Sin(beat * Mathf.PI)) * 0.3f;
                        turn += Mathf.Sin(beat * Mathf.PI) * 25f;
                        float swing = Mathf.Cos(beat * Mathf.PI);
                        item.localPosition = Center + side * (swing * Height * 1.1f) + toEye * (Height * 0.35f) + Vector3.up * (Height * (0.15f + Mathf.Abs(Mathf.Sin(beat * Mathf.PI)) * 0.7f));
                        item.localRotation = Quaternion.Euler(actTime * 300f, yaw, 0f);
                        break;
                    case Act.Refuse:
                        turn += Mathf.Sin(k * Mathf.PI * 4f) * 22f;
                        break;
                }
                if (actTime >= actLength) Finish();
            }

            facing = Quaternion.Slerp(facing, Quaternion.Euler(0f, turn, 0f), 1f - Mathf.Exp(-12f * dt));
            body.localRotation = facing;
            if (snail.Fainted) return;
            model.localPosition += Vector3.up * (hop * Height / scale);
            model.localRotation *= Quaternion.Euler(nod, 0f, roll);
            model.localScale = Vector3.Scale(model.localScale, new Vector3(1f + squash * 0.6f, 1f - squash, 1f + squash * 0.6f));
        }

        // ---- 바라는 것

        void Wish(float dt)
        {
            sayLeft -= dt;
            if (act == Act.None && sayLeft <= 0f && (chat -= dt) <= 0f) Chat();
            if (want != Want.None || act != Act.None || (wantLeft -= dt) > 0f) return;
            want = record.food < Low ? Want.Food : record.clean < Low ? Want.Wash : record.mood < Low ? Want.Play
                : UnityEngine.Random.value < 0.6f ? Want.Pet : playLeft <= 0f ? Want.Play : Want.Pet;
            wish = Ask(want);
        }

        /// 성격과 나이에 맞는 말을 아무거나 하나 한다.
        void Chat()
        {
            chatter = Plus.Config.lines.Pick(snail, record.nature, chatter);
            if (chatter != "") Say(chatter, 3f);
            chat = Plus.Config.lines.restSeconds;
        }

        void Say(string line, float seconds = 2f)
        {
            said = line;
            sayLeft = seconds;
        }

        string Line(Moment moment) => Plus.Config.lines.Say(record.nature, moment);

        string Ask(Want want)
        {
            switch (want)
            {
                case Want.Pet: return Line(Moment.WantPet);
                case Want.Food: return Line(Moment.Hungry);
                case Want.Wash: return Line(Moment.WantWash);
                case Want.Play: return Line(Moment.WantPlay);
                default: return "";
            }
        }

        // ---- 화면

        void Show(float dt)
        {
            title.text = Plus.Book.LabelOf(snail);
            title.color = Plus.Config.ColorOf(snail.species);
            int full = record.Hearts;
            for (int i = 0; i < hearts.Length; i++)
                hearts[i].color = i < full ? Palette.Danger : i == full ? Color.Lerp(Palette.Ink.Alpha(0.55f), Palette.Danger, record.NextLove * 0.75f) : Palette.Ink.Alpha(0.55f);
            loveText.text = full >= hearts.Length ? "둘도 없는 단짝" : full >= 3 ? "아주 친함" : full >= 1 ? "친해지는 중" : "낯가리는 중";
            loveText.text += $"   성격 {Plus.Book.NatureOf(snail)}";
            Fill(food, record.food, dt);
            Fill(clean, record.clean, dt);
            Fill(mood, record.mood, dt);

            int fiber = Home.Whole(Mat.Fiber), water = Home.Whole(Mat.Water), cakes = game.Workshop.Count(Craft.Cake);
            bool free = act == Act.None || act == Act.Pet;
            Offer(pet, "문질러도 됩니다", free, want == Want.Pet);
            Offer(feed, Cabbages.Count > 0 ? $"양배추 {Cabbages.Count}" : $"풀 {fiber}", free && (fiber > 0 || Cabbages.Count > 0), want == Want.Food);
            Offer(cake, $"꿀떡 {cakes}", free && cakes > 0, want == Want.Food && cakes > 0);
            Offer(wash, $"물 {water}", free && water > 0, want == Want.Wash);
            Offer(play, playLeft > 0f ? $"{Mathf.CeilToInt(playLeft)}초 쉬기" : "공놀이", free && playLeft <= 0f, want == Want.Play);

            string line = sayLeft > 0f ? said : act == Act.None && want != Want.None ? wish : "";
            bool speaking = line != "" && camera.Settled;
            if (speaking)
            {
                bubbleText.text = line;
                bubble.sizeDelta = new Vector2(bubbleText.preferredWidth + 56f, BubbleHeight);
            }
            bubbleGroup.alpha = Mathf.MoveTowards(bubbleGroup.alpha, speaking ? 1f : 0f, 6f * dt);
            if (PlusUi.Project(camera.Camera, root, World(Body.localPosition + Vector3.up * (top + Height * 0.08f)), out var above))
            {
                bubble.anchoredPosition = above + Vector2.up * (10f + Mathf.Sin(time * 3f) * 4f);
                LiftToast(above.y + 14f + BubbleHeight + ToastGap);
            }
            FlyHearts(dt);
        }

        /// 안내 문구가 말풍선을 가리지 않게 그 위에 띄운다.
        void LiftToast(float y)
        {
            float height = toast.rect.height;
            y = Mathf.Min(y, root.rect.yMax - height) + height * toast.pivot.y;
            var at = toast.position;
            at.y = root.TransformPoint(new Vector3(0f, y)).y;
            toast.position = at;
        }

        static void Fill(Gauge gauge, float value, float dt)
        {
            gauge.shown = Mathf.Lerp(gauge.shown, value, 1f - Mathf.Exp(-6f * dt));
            gauge.fill.sizeDelta = new Vector2(GaugeWidth * gauge.shown / 100f, GaugeHeight);
            gauge.image.color = Palette.Health(gauge.shown / 100f);
        }

        void Offer(Choice choice, string note, bool ready, bool wanted)
        {
            choice.button.interactable = ready;
            choice.note.text = note;
            choice.note.color = wanted ? Palette.Gold : Palette.Cream.Alpha(0.75f);
            if (wanted && ready) choice.button.transform.localScale *= 1f + Mathf.Sin(time * 5f) * 0.012f;
        }

        void Pop(int count)
        {
            PlusUi.Project(camera.Camera, root, World(Center + Vector3.up * (Height * 0.4f)), out var from);
            for (int i = 0; i < count; i++)
            {
                var image = PlusUi.Picture("FlyingHeart", root, Vector2.one * 0.5f, from, Vector2.one * UnityEngine.Random.Range(26f, 46f), Plus.Config.heart, Palette.Danger);
                flying.Add(new Heart { image = image, at = from + new Vector2(UnityEngine.Random.Range(-90f, 90f), UnityEngine.Random.Range(-20f, 40f)), life = -i * 0.08f, drift = UnityEngine.Random.Range(0f, 6f) });
            }
        }

        void FlyHearts(float dt)
        {
            foreach (var h in flying)
            {
                h.life += dt;
                float k = Mathf.Clamp01(h.life / 1.1f);
                h.image.enabled = h.life > 0f;
                h.image.rectTransform.anchoredPosition = h.at + new Vector2(Mathf.Sin(h.life * 5f + h.drift) * 14f, k * 150f);
                h.image.rectTransform.localScale = Vector3.one * Ease.OutBack(Mathf.Clamp01(k * 4f));
                h.image.color = Palette.Danger.Alpha(1f - Mathf.InverseLerp(0.6f, 1f, k));
            }
            foreach (var h in flying.Where(h => h.life >= 1.1f)) UnityEngine.Object.Destroy(h.image.gameObject);
            flying.RemoveAll(h => h.life >= 1.1f);
        }
    }
}
