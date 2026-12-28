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
    /// 돌보기: 달팽이 한 마리를 앞에 두고 쓰다듬고, 먹이고, 씻기고, 놀아 준다.
    public class CareMode
    {
        enum Act { None, Pet, Eat, Wash, Play, Refuse }
        enum Want { None, Pet, Food, Wash, Play }

        class Gauge { public RectTransform fill; public Image image; public float shown; }
        class Heart { public Image image; public Vector2 at; public float life, drift; }
        class Choice { public Button button; public Text note; }

        const float GaugeWidth = 230f, GaugeHeight = 12f;
        const float PetPixels = 170f, PetHold = 0.35f;
        const float WantSeconds = 9f, PlayRest = 5f;
        const float Full = 95f, Low = 50f;
        const float PotentialGift = 0.03f;

        readonly GameManager game;
        readonly TankCamera camera;
        readonly Action left;
        readonly RectTransform root, bubble;
        readonly CanvasGroup bubbleGroup;
        readonly Text title, bubbleText, loveText;
        readonly Image[] hearts;
        readonly Gauge food, clean, mood;
        readonly Choice pet, feed, cake, wash, play;
        readonly Image hand;
        readonly List<Heart> flying = new List<Heart>();

        CreatureInstance snail;
        SnailRecord record;
        Vector3 anchor, stand;
        float yaw, time, actTime, actLength, petted, petHold, wantLeft, playLeft, sayLeft, splash;
        string said;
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
            loveText = PlusUi.Label("Love", root, corner, new Vector2(286f, -124f), new Vector2(300f, 36f), 22, TextAnchor.MiddleLeft);
            food = MakeGauge("배부름", config.leaf, 0);
            clean = MakeGauge("깨끗함", config.drop, 1);
            mood = MakeGauge("기분", config.smile, 2);

            pet = MakeChoice("쓰다듬기", config.hand, 0, () => Begin(Act.Pet, 1.4f));
            feed = MakeChoice("풀 먹이기", config.leaf, 1, () => Feed(false));
            cake = MakeChoice("꿀떡 먹이기", config.cake, 2, () => Feed(true));
            wash = MakeChoice("씻기기", config.drop, 3, Wash);
            play = MakeChoice("놀아주기", config.ball, 4, Play);

            bubble = PlusUi.Rect("Bubble", root, Vector2.one * 0.5f, new Vector2(0.5f, 0f), Vector2.zero, new Vector2(200f, 74f));
            bubbleGroup = bubble.gameObject.AddComponent<CanvasGroup>();
            bubbleGroup.blocksRaycasts = false;
            var back = PlusUi.Screen("Back", bubble).gameObject.AddComponent<Image>();
            back.sprite = config.bubble;
            back.type = Image.Type.Sliced;
            back.color = Palette.Cream;
            back.raycastTarget = false;
            bubbleText = PlusUi.Label("Text", bubble, new Vector2(0.5f, 1f), new Vector2(0f, -8f), new Vector2(200f, 42f), 24, TextAnchor.MiddleCenter);
            bubbleText.color = Palette.Ink;
            foreach (var outline in bubbleText.GetComponents<Shadow>()) UnityEngine.Object.Destroy(outline);
            hand = PlusUi.Picture("Hand", root, Vector2.zero, Vector2.zero, Vector2.one * 58f, config.hand, Palette.Cream);
            hand.rectTransform.pivot = Vector2.one * 0.5f;
            root.gameObject.SetActive(false);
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
            stand = Body.localPosition;
            anchor = OpenSpot();
            Body.localPosition = anchor;
            yaw = OpenYaw();
            Body.localPosition = stand;
            act = Act.None;
            petted = petHold = splash = playLeft = time = 0f;
            food.shown = record.food;
            clean.shown = record.clean;
            mood.shown = record.mood;
            root.gameObject.SetActive(true);
            want = Want.None;
            wantLeft = 2.5f;
            Say(record.food < 35f ? "배고파…" : "안녕!");
            Sfx.Play(Sound.Page, 0.5f, 0f, 1.4f);
        }

        public void Exit()
        {
            if (!Open) return;
            Open = false;
            DropItem();
            foreach (var heart in flying) UnityEngine.Object.Destroy(heart.image.gameObject);
            flying.Clear();
            root.gameObject.SetActive(false);
            Cursor.visible = true;
            Plus.Book.Touch();
            if (game.VivariumOpen) ShowOthers(true);
            left();
        }

        /// 다른 달팽이가 앞을 가리지 않게 잠시 비켜 둔다.
        void ShowOthers(bool show)
        {
            foreach (var other in Home.Residents)
            {
                var view = other == snail ? null : game.tank.ViewOf(other);
                if (view != null) view.gameObject.SetActive(show);
            }
        }

        float Reach => 0.7f + Height * 3.3f;
        Vector3 Eye(float angle) => Center + Quaternion.Euler(18f, angle, 0f) * Vector3.back * Reach;
        Vector3 Center => Body.localPosition + Vector3.up * (Height * 0.5f);

        /// 물에 잠기거나 풀에 파묻히지 않는 가까운 자리를 고른다.
        Vector3 OpenSpot()
        {
            var sim = game.tank.Sim;
            float edge = game.tank.Inner - 0.4f, step = edge / 8f;
            var spots = Enumerable.Range(0, 17 * 17).Select(i => new Vector3((i % 17 - 8) * step, 0f, (i / 17 - 8) * step)).Append(stand);
            var best = spots.OrderBy(p => Crowded(p) + Flat(p - stand) * 0.12f).First();
            best.y = sim.Surface(best.x, best.z);
            return best;
        }

        float Crowded(Vector3 p)
        {
            var sim = game.tank.Sim;
            float score = snail.species.swims ? 0f : Mathf.Min(1f, sim.WaterDepth(p.x, p.z) * 8f) * 2f;
            score += sim.grass[sim.Index(p.x, p.z)];
            foreach (var prop in Home.Props) score += Mathf.Max(0f, 1.4f - Flat(p - game.tank.ViewOf(prop).localPosition)) * 1.5f;
            return score;
        }

        /// 나무나 언덕, 벽에 가리지 않는 방향을 고른다.
        float OpenYaw()
        {
            float now = camera.Camera.transform.eulerAngles.y;
            return Enumerable.Range(0, 24).Select(i => now + i * 15f).OrderBy(angle => Hidden(angle) + Mathf.Abs(Mathf.DeltaAngle(now, angle)) * 0.002f).First();
        }

        float Hidden(float angle)
        {
            Vector3 from = Center, eye = Eye(angle);
            float score = Mathf.Max(0f, Mathf.Max(Mathf.Abs(eye.x), Mathf.Abs(eye.z)) - game.tank.Inner) * 0.3f;
            for (float t = 0.2f; t <= 1f; t += 0.1f)
            {
                var p = Vector3.Lerp(from, eye, t);
                if (Mathf.Abs(p.x) < game.tank.Half && Mathf.Abs(p.z) < game.tank.Half && game.tank.Sim.Surface(p.x, p.z) > p.y - 0.05f) score += 1f;
                if (Mathf.Abs(p.x) < game.tank.Half && Mathf.Abs(p.z) < game.tank.Half) score += game.tank.Sim.grass[game.tank.Sim.Index(p.x, p.z)] * t * 0.6f;
                score += Home.Props.Count(prop => Flat(p - game.tank.ViewOf(prop).localPosition) < (prop.data.tree ? 0.7f : 0.35f) * prop.Size) * 1.5f;
            }
            return score;
        }

        static float Flat(Vector3 v) => new Vector2(v.x, v.z).magnitude;

        public void Tick()
        {
            if (!Open) return;
            if (Body == null) { Exit(); return; }
            ShowOthers(false);
            float dt = Time.deltaTime;
            time += dt;
            playLeft = Mathf.Max(0f, playLeft - dt);
            var at = Body.localPosition;
            stand = Vector3.Lerp(stand, anchor, 1f - Mathf.Exp(-6f * dt));
            Body.localPosition = new Vector3(stand.x, at.y, stand.z);
            camera.Drive(Eye(yaw), Center + Vector3.up * (Height * 0.12f));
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
            hand.enabled = near;
            hand.rectTransform.localRotation = Quaternion.Euler(0f, 0f, petHold > 0f ? Mathf.Sin(time * 16f) * 14f : 0f);
            Cursor.visible = !near;
        }

        void Stroke()
        {
            bool pleased = record.mood < 100f;
            record.mood = Mathf.Min(100f, record.mood + 5f);
            Love(pleased ? 1f : 0.2f, Want.Pet);
            Pop(pleased ? 2 : 1);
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
            if (record.food >= Full) { Refuse("배불러!"); return; }
            if (sweet) game.Workshop.Use(Craft.Cake); else Home.Give(Mat.Fiber, -1f);
            Begin(Act.Eat, 2.2f);
            var weed = game.database.PropNamed("Nature_Weed");
            Hold(sweet || weed == null ? game.database.cake : weed.model, Height * 0.42f);
            item.name = sweet ? "Cake" : "Leaf";
        }

        void Wash()
        {
            if (record.clean >= Full) { Refuse("이미 깨끗해!"); return; }
            Home.Give(Mat.Water, -1f);
            Begin(Act.Wash, 2.2f);
            Sfx.Play(Sound.Water, 0.5f);
        }

        void Play()
        {
            if (snail.Fainted) { Refuse("기운이 없어…"); return; }
            if (record.food < 15f) { Refuse("배고파서 못 놀겠어"); return; }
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
            bool sweet = item != null && item.name == "Cake";
            act = Act.None;
            DropItem();
            switch (done)
            {
                case Act.Pet:
                    Stroke();
                    break;
                case Act.Eat:
                    record.food = Mathf.Min(100f, record.food + (sweet ? 60f : 30f));
                    record.mood = Mathf.Min(100f, record.mood + (sweet ? 18f : 4f));
                    snail.HpRatio += sweet ? 0.5f : 0.1f;
                    Love(sweet ? 5f : 2f, Want.Food);
                    Pop(sweet ? 6 : 3);
                    Say(sweet ? "최고야!" : "냠냠!");
                    break;
                case Act.Wash:
                    record.clean = 100f;
                    record.mood = Mathf.Min(100f, record.mood + 4f);
                    Love(2f, Want.Wash);
                    Pop(3);
                    Fx.Burst(World(Center), Palette.Cream, 18, 2.4f);
                    Say("반짝반짝!");
                    break;
                case Act.Play:
                    record.mood = Mathf.Min(100f, record.mood + 28f);
                    record.food = Mathf.Max(0f, record.food - 8f);
                    record.clean = Mathf.Max(0f, record.clean - 6f);
                    Love(3f, Want.Play);
                    Pop(5);
                    Say("또 하자!");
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
            GameUI.Instance.Toast($"{Korean.Subject(Plus.Book.NameOf(snail))} 더 친해졌습니다   잠재력 +{PotentialGift:0.00}");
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

            body.localRotation = Quaternion.Slerp(body.localRotation, Quaternion.Euler(0f, turn, 0f), 1f - Mathf.Exp(-12f * dt));
            if (snail.Fainted) return;
            model.localPosition += Vector3.up * (hop * Height / scale);
            model.localRotation *= Quaternion.Euler(nod, 0f, roll);
            model.localScale = Vector3.Scale(model.localScale, new Vector3(1f + squash * 0.6f, 1f - squash, 1f + squash * 0.6f));
        }

        // ---- 바라는 것

        void Wish(float dt)
        {
            sayLeft -= dt;
            if (want != Want.None || act != Act.None || (wantLeft -= dt) > 0f) return;
            want = record.food < Low ? Want.Food : record.clean < Low ? Want.Wash : record.mood < Low ? Want.Play
                : UnityEngine.Random.value < 0.6f ? Want.Pet : playLeft <= 0f ? Want.Play : Want.Pet;
        }

        void Say(string line)
        {
            said = line;
            sayLeft = 2f;
        }

        static string Ask(Want want)
        {
            switch (want)
            {
                case Want.Pet: return "쓰다듬어 줘";
                case Want.Food: return "배고파…";
                case Want.Wash: return "씻고 싶어";
                case Want.Play: return "놀아 줘!";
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
            Fill(food, record.food, dt);
            Fill(clean, record.clean, dt);
            Fill(mood, record.mood, dt);

            int fiber = Home.Whole(Mat.Fiber), water = Home.Whole(Mat.Water), cakes = game.Workshop.Count(Craft.Cake);
            bool free = act == Act.None || act == Act.Pet;
            Offer(pet, "문질러도 됩니다", free, want == Want.Pet);
            Offer(feed, $"풀 {fiber}", free && fiber > 0, want == Want.Food);
            Offer(cake, $"꿀떡 {cakes}", free && cakes > 0, want == Want.Food && cakes > 0);
            Offer(wash, $"물 {water}", free && water > 0, want == Want.Wash);
            Offer(play, playLeft > 0f ? $"{Mathf.CeilToInt(playLeft)}초 쉬기" : "공놀이", free && playLeft <= 0f, want == Want.Play);

            string line = sayLeft > 0f ? said : act == Act.None ? Ask(want) : "";
            bool speaking = line != "" && camera.Settled;
            if (speaking)
            {
                bubbleText.text = line;
                bubble.sizeDelta = new Vector2(bubbleText.preferredWidth + 56f, 74f);
            }
            bubbleGroup.alpha = Mathf.MoveTowards(bubbleGroup.alpha, speaking ? 1f : 0f, 6f * dt);
            if (PlusUi.Project(camera.Camera, root, World(Center + Vector3.up * (Height * 0.62f)), out var above))
                bubble.anchoredPosition = above + Vector2.up * (10f + Mathf.Sin(time * 3f) * 4f);
            FlyHearts(dt);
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
