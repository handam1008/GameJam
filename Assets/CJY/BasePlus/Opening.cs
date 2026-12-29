using System.Reflection;
using SnailPlus;
using TinyWorld;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace BasePlus
{
    /// 저장이 없을 때만 나오는 시작 연출: 비행기 폭발 → 추락해서 기절 → 얼굴을 훑는 카메라 → 시작 화면.
    /// 시작 화면은 마지막 장면을 그대로 배경으로 쓴다. 시작하기를 누르면 눈을 뜨고, 어두운 동안 일어나는 소리가 난 뒤 게임이 보인다.
    /// HeroRig(200)가 자세를 잡은 뒤에 카메라를 옮긴다.
    [DefaultExecutionOrder(250)]
    public class Opening : MonoBehaviour
    {
        /// 이미 본 연출. 마지막 장면만 시작 화면의 배경으로 쓴다.
        public bool played;

        const float FadeOut = 5.9f, FallAt = 6.9f, HitAt = 8.7f, FaceAt = 11.6f, TitleAt = 18.4f;
        const float Altitude = 75f, FallHeight = 46f;
        /// 시작하기를 누른 뒤: 눈을 뜬다 → 어두워진다 → 일어나는 소리 → 밝아진다
        const float DarkAt = 1.9f, RiseAt = 2.6f, LightAt = 4.4f, WakeEnd = 5.2f;
        static readonly FieldInfo Reveal = typeof(ThirdPersonCamera).GetField("reveal", BindingFlags.Instance | BindingFlags.NonPublic);
        const float PressGain = 0.2f, PressDrain = 0.45f, SkipFade = 0.25f;
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        static readonly float[] Blasts = { 2.6f, 3.1f, 3.5f, 3.85f, 4.15f, 4.4f, 4.65f, 4.85f, 5.05f, 5.4f };
        /// 비행기에서 폭발이 일어나는 자리
        static readonly Vector3[] BlastSpots =
        {
            new Vector3(-2.6f, 0f, 0.7f), new Vector3(0.6f, 0.4f, -2.6f), new Vector3(0.5f, 0.2f, 2.6f), new Vector3(2.8f, 0.1f, 0.6f), new Vector3(0f, 0.8f, -0.8f),
            new Vector3(-1.4f, -0.4f, 1.4f), new Vector3(0f, 0.6f, -3.4f), new Vector3(1.6f, 0.3f, 0.2f), new Vector3(-0.4f, 0.5f, 1.8f), Vector3.zero,
        };

        GameManager game;
        GameUI ui;
        Camera cam;
        HeroRig hero;
        readonly HeroRig.Faint faint = new HeroRig.Faint { weight = 1f };
        Transform plane, blades, snail;
        Renderer blur, bare;
        OpeningFire fire;
        MaterialPropertyBlock burnt;
        Transform[] pieces;
        Renderer[] skins;
        Vector3[] drift;
        AudioSource voice, engine;
        AudioClip boom, whistle, rise;
        RectTransform top, bottom, hint;
        Image gauge;
        float clock, pressed, skipping = -1f, shown, wake, smokeLeft;
        int blasts;
        bool fell, hit, bounced, titled, risen;
        Vector3 ground, heading, side;
        Renderer mark;

        void Start()
        {
            game = GameManager.Instance;
            ui = GameUI.Instance;
            cam = game.view.GetComponent<Camera>();
            hero = game.player.GetComponentInChildren<HeroRig>();
            if (hero == null || !hero.enabled) { Destroy(this); return; }
            hero.faint = faint;
            heading = Quaternion.Euler(0f, game.player.transform.eulerAngles.y + 90f, 0f) * Vector3.forward;
            faint.heading = heading;
            // 얼굴은 왼쪽을 보고 눕는다. 그쪽에서 찍으면 몸이 화면 오른쪽으로 뻗는다.
            side = Vector3.Cross(heading, Vector3.up);
            BuildProps();
            BuildSound();
            BuildScreen();
            Hide();
            Black(1f);
            // 거점 바닥의 흰 원은 연출 동안 감춘다.
            var circle = GameObject.Find("BaseCircle");
            if (circle != null && circle.TryGetComponent(out mark)) mark.enabled = false;
            if (!played) return;
            skipping = 0f;
            Finish();
        }

        void BuildProps()
        {
            plane = Instantiate(Resources.Load<GameObject>("Opening/Plane")).transform;
            plane.name = "Opening Plane";
            skins = plane.GetComponentsInChildren<Renderer>();
            BuildBlur();
            burnt = new MaterialPropertyBlock();
            fire = OpeningFire.Make();
            pieces = new Transform[plane.childCount];
            drift = new Vector3[pieces.Length];
            for (int i = 0; i < pieces.Length; i++)
            {
                pieces[i] = plane.GetChild(i);
                drift[i] = pieces[i].localPosition.normalized * 7f + Random.insideUnitSphere * 3f + Vector3.up * 3f;
            }
            snail = new GameObject("Opening Snail").transform;
            var model = Instantiate(Resources.Load<GameObject>("Opening/Snail"), snail, false).transform;
            // 모델은 머리가 -Z를 보고 크기도 제각각이라, 앞을 보게 돌리고 바닥에 붙여 길이를 1로 맞춘다.
            model.SetLocalPositionAndRotation(Vector3.zero, Quaternion.Euler(0f, 180f, 0f));
            var parts = model.GetComponentsInChildren<Renderer>();
            var box = parts[0].bounds;
            foreach (var part in parts) box.Encapsulate(part.bounds);
            float fit = 1f / box.size.z;
            model.localScale *= fit;
            model.localPosition = new Vector3(-box.center.x, -box.min.y, -box.center.z) * fit;
            snail.gameObject.SetActive(false);
        }

        /// 빠르게 도는 프로펠러는 날개 대신 번진 원판으로 보인다.
        void BuildBlur()
        {
            blades = plane.Find("Blades");
            bare = blades.GetComponent<Renderer>();
            bare.enabled = false;
            var disc = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Destroy(disc.GetComponent<Collider>());
            disc.name = "Blur";
            disc.transform.SetParent(blades, false);
            disc.transform.localScale = Vector3.one * 2.6f;
            blur = disc.GetComponent<Renderer>();
            blur.sharedMaterial = Resources.Load<Material>("Opening/Spin");
            blur.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        void BuildSound()
        {
            voice = gameObject.AddComponent<AudioSource>();
            engine = gameObject.AddComponent<AudioSource>();
            voice.playOnAwake = engine.playOnAwake = false;
            var hum = new Synth(1f);
            for (int i = 0; i < 16; i++) hum.Tone(i / 16f, 0.06f, 118f, 84f, 0.8f, 16f, Synth.Wave.Triangle).Hiss(i / 16f, 0.05f, 700f, 300f, 0.35f, 30f);
            engine.clip = Clip("Engine", hum, 0.5f);
            engine.loop = true;
            engine.Play();
            boom = Clip("Boom", new Synth(1.5f).Hiss(0f, 1.4f, 2600f, 120f, 1.2f, 3.6f).Tone(0f, 0.9f, 120f, 30f, 1f, 4.5f), 0.9f);
            whistle = Clip("Whistle", new Synth(HitAt - FallAt).Tone(0f, HitAt - FallAt, 1900f, 420f, 0.4f, 0f, Synth.Wave.Triangle, 0.25f, 0.012f), 0.35f);
            // 손으로 땅을 짚고 → 옷이 스치며 몸을 일으키고 → 두 발로 디디고 → 먼지를 턴다.
            rise = Clip("Rise", new Synth(1.8f)
                .Tone(0f, 0.12f, 150f, 80f, 0.5f, 22f).Hiss(0f, 0.16f, 900f, 300f, 0.5f, 16f)
                .Hiss(0.18f, 0.5f, 700f, 2600f, 0.55f, 3.5f, 0.16f)
                .Tone(0.66f, 0.12f, 130f, 62f, 0.8f, 20f).Hiss(0.66f, 0.14f, 1300f, 300f, 0.5f, 20f)
                .Tone(0.92f, 0.13f, 118f, 55f, 0.95f, 18f).Hiss(0.92f, 0.16f, 1200f, 260f, 0.6f, 18f)
                .Hiss(1.22f, 0.1f, 3000f, 1200f, 0.6f, 26f).Hiss(1.42f, 0.1f, 3200f, 1300f, 0.5f, 26f), 0.8f);
        }

        static AudioClip Clip(string name, Synth synth, float peak)
        {
            var samples = synth.Finish(peak);
            var clip = AudioClip.Create(name, samples.Length, 1, Synth.Rate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        void BuildScreen()
        {
            var screen = ui.title.transform.parent;
            top = Bar("OpeningTop", screen, 1f);
            bottom = Bar("OpeningBottom", screen, 0f);
            hint = PlusUi.Rect("OpeningSkip", screen, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-36f, 22f), new Vector2(330f, 40f));
            var label = PlusUi.Label("Label", hint, new Vector2(1f, 0.5f), new Vector2(0f, 4f), hint.sizeDelta, 24, TextAnchor.MiddleRight);
            label.text = "Enter 연타로 건너뛰기";
            PlusUi.Picture("Track", hint, new Vector2(1f, 0f), Vector2.zero, new Vector2(230f, 4f), null, Palette.Cream.Alpha(0.25f));
            gauge = PlusUi.Picture("Gauge", hint, new Vector2(1f, 0f), Vector2.zero, new Vector2(0f, 4f), null, Palette.Gold);
        }

        static RectTransform Bar(string name, Transform screen, float edge)
        {
            var bar = PlusUi.Picture(name, screen, new Vector2(0.5f, edge), Vector2.zero, Vector2.zero, null, Palette.Ink).rectTransform;
            (bar.anchorMin, bar.anchorMax) = (new Vector2(0f, edge), new Vector2(1f, edge));
            return bar;
        }

        void Update()
        {
            if (titled) { Wake(); return; }
            Mash();
            clock += Time.deltaTime;
            if (skipping >= 0f && (skipping += Time.deltaTime) >= SkipFade) Finish();
            if (clock >= TitleAt) ShowTitle();
        }

        /// 엔터를 빠르게 여러 번 누르면 게이지가 차고, 쉬면 줄어든다.
        void Mash()
        {
            var keys = Keyboard.current;
            pressed = Mathf.Max(0f, pressed - PressDrain * Time.deltaTime);
            if (keys != null && (keys.enterKey.wasPressedThisFrame || keys.numpadEnterKey.wasPressedThisFrame))
            {
                pressed += PressGain;
                UiMotion.Punch(hint, 0.08f);
            }
            gauge.rectTransform.sizeDelta = new Vector2(230f * Mathf.Clamp01(pressed), 4f);
            if (pressed >= 1f && skipping < 0f) skipping = 0f;
        }

        /// 남은 장면을 건너뛰고 마지막 장면으로 간다.
        void Finish()
        {
            blasts = Blasts.Length;
            fell = hit = bounced = true;
            voice.Stop();
            clock = TitleAt;
        }

        void ShowTitle()
        {
            titled = true;
            engine.Stop();
            Destroy(plane.gameObject);
            Destroy(fire.gameObject);
            Destroy(hint.gameObject);
            UiMotion.Pop(ui.titleLogo, 0.5f);
            UiMotion.Pop(ui.startButton.transform, 0f, 0.35f);
            UiMotion.Pop(ui.settingsButton.transform, 0f, 0.4f);
            UiMotion.Pop(ui.resetButton.transform, 0f, 0.45f);
        }

        void Wake()
        {
            if (game.InTitle)
            {
                clock += Time.deltaTime;
                shown = Mathf.MoveTowards(shown, 1f, Time.deltaTime / 0.5f);
                ui.title.alpha = shown;
                // 건너뛰려고 두드리던 엔터가 시작 버튼까지 누르지 않게, 다 나타난 뒤에 받는다.
                ui.title.interactable = ui.title.blocksRaycasts = shown >= 1f;
                return;
            }
            wake += Time.deltaTime;
            // 무거운 눈꺼풀이 반쯤 열렸다 감기고, 다시 천천히 떠진다.
            faint.shut = wake < 0.75f ? 1f - 0.55f * Mathf.Sin(Mathf.Clamp01((wake - 0.25f) / 0.5f) * Mathf.PI) : 1f - Ramp(0.85f, 1.3f, wake);
            if (wake >= RiseAt && !risen) Rise();
            // 카메라가 다 물러나야 조작이 시작되므로, 밝아질 때까지 붙잡아 둔다. 저장이 있으면 그 사이에 자리를 옮긴다.
            Reveal?.SetValue(game.view, wake < LightAt - (played ? 1f : 0.1f) ? 0f : 1f);
            if (wake < WakeEnd) return;
            Black(0f);
            Destroy(this);
        }

        /// 화면이 까만 동안 몸을 일으켜 세운다.
        void Rise()
        {
            risen = true;
            faint.weight = 0f;
            hero.faint = null;
            snail.gameObject.SetActive(false);
            if (mark != null) mark.enabled = true;
            voice.pitch = 1f;
            voice.PlayOneShot(rise, Settings.Effects);
        }

        void Hide()
        {
            ui.title.alpha = 0f;
            ui.title.interactable = ui.title.blocksRaycasts = false;
        }

        void Black(float amount) => ui.fade.color = Palette.Ink.Alpha(amount);

        static float Ramp(float from, float to, float t) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from, to, t));

        void LateUpdate()
        {
            ground = game.player.transform.position + Vector3.down * 0.08f;
            if (!titled) Hide();
            Screen();
            if (clock < FallAt) Fly();
            else if (clock < FaceAt) Fall();
            else if (!risen) Face();
        }

        void Screen()
        {
            float bars = 92f * (1f - Ramp(TitleAt - 0.3f, TitleAt + 0.5f, clock));
            top.sizeDelta = bottom.sizeDelta = new Vector2(0f, bars);
            if (!game.InTitle)
            {
                Black(Ramp(DarkAt, RiseAt - 0.1f, wake) * (1f - Ramp(LightAt, WakeEnd, wake)));
                return;
            }
            float dark = 1f - Ramp(0f, 0.7f, clock);
            dark = Mathf.Max(dark, Ramp(FadeOut, FallAt - 0.15f, clock) * (1f - Ramp(FallAt, FallAt + 0.5f, clock)));
            dark = Mathf.Max(dark, Ramp(FaceAt - 0.45f, FaceAt - 0.05f, clock) * (1f - Ramp(FaceAt, FaceAt + 0.7f, clock)));
            if (skipping >= 0f) dark = Mathf.Max(dark, titled ? 1f - Ramp(TitleAt, TitleAt + 0.5f, clock) : skipping / SkipFade);
            Black(dark);
        }

        void Aim(Vector3 from, Vector3 at, float fov)
        {
            cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(at - from));
            Feel.Apply(cam, fov);
        }

        // ---------- 1. 비행기 ----------
        void Fly()
        {
            float dt = Time.deltaTime, hurt = Mathf.InverseLerp(Blasts[0], Blasts[Blasts.Length - 1], clock);
            var middle = ground + Vector3.up * Altitude;
            bool broken = blasts == Blasts.Length, puff = (smokeLeft -= dt) <= 0f;
            if (puff) smokeLeft = 0.045f;
            engine.volume = broken ? 0f : Settings.Effects * 0.55f * Ramp(0f, 0.8f, clock);
            engine.pitch = 1f + (blasts > 0 ? Mathf.Sin(clock * 31f) * 0.12f + hurt * 0.5f : 0f);
            faint.height = Altitude * 4f;

            if (!broken)
            {
                // 왼쪽으로 날다가, 맞을 때마다 흔들리며 고개를 떨군다.
                var at = middle + heading * (clock * 15f - 38f) + Vector3.up * (Mathf.Sin(clock * 1.7f) * 0.5f - hurt * hurt * 5f);
                float shake = blasts > 0 ? 1f : 0f;
                plane.SetPositionAndRotation(at, Quaternion.LookRotation(heading) * Quaternion.Euler(hurt * 24f + Mathf.Sin(clock * 23f) * 1.2f * shake, Mathf.Sin(clock * 17f) * 1.2f * shake, Mathf.Sin(clock * 1.3f) * 7f + Mathf.Sin(clock * 11f) * 12f * hurt));
                // 마지막 폭발 전에 엔진이 멎어 가며 날개가 하나하나 보이기 시작한다.
                bool slow = blasts >= 6;
                (blur.enabled, bare.enabled) = (!slow, slow);
                blades.localRotation = Quaternion.Euler(0f, 0f, clock * (slow ? 640f : 2100f));
            }
            else
                for (int i = 0; i < pieces.Length; i++)
                {
                    drift[i] += Vector3.down * (14f * dt);
                    pieces[i].position += (drift[i] + heading * 6f) * dt;
                    pieces[i].Rotate(new Vector3(130f + i * 40f, 90f, 60f * i) * dt, Space.Self);
                    if (puff) fire.Burn(pieces[i].position, 0.9f, drift[i] + heading * 6f, true);
                }

            while (blasts < Blasts.Length && clock >= Blasts[blasts]) Blast(plane.TransformPoint(BlastSpots[blasts]), ++blasts == Blasts.Length);
            if (puff && blasts > 0 && !broken)
                for (int i = 0; i < blasts; i += 2) fire.Burn(plane.TransformPoint(BlastSpots[i]), 0.75f + hurt * 0.35f, heading * 15f, i % 4 == 0);
            // 불길이 번질수록 겉면이 그을린다.
            burnt.SetColor(BaseColor, Color.Lerp(Color.white, new Color(0.3f, 0.27f, 0.25f), broken ? 1f : hurt * 0.75f));
            if (blasts > 0)
                foreach (var skin in skins) skin.SetPropertyBlock(burnt);

            var lead = middle + heading * (Mathf.Min(clock, Blasts[Blasts.Length - 1]) * 13.6f - 35f);
            var from = lead + side * 17f + heading * 5f + Vector3.up * (3.2f - clock * 0.3f);
            Aim(from, lead + Vector3.up * (0.4f - hurt * 3.2f), 46f);
        }

        void Blast(Vector3 at, bool last)
        {
            fire.Explode(at, last ? 2.3f : Random.Range(0.8f, 1.15f), heading * 15f);
            if (last)
                for (int i = 0; i < 4; i++) fire.Explode(at + heading * (i * 1.6f - 2.6f) + Random.insideUnitSphere, 1.2f, heading * 11f);
            Feel.Shake(last ? 2.4f : 0.9f);
            voice.pitch = last ? 0.75f : Random.Range(0.95f, 1.3f);
            voice.PlayOneShot(boom, Settings.Effects * (last ? 1f : 0.6f));
        }

        // ---------- 2. 추락 ----------
        void Fall()
        {
            if (!fell)
            {
                fell = true;
                plane.gameObject.SetActive(false);
                engine.Stop();
                voice.pitch = 1f;
                voice.PlayOneShot(whistle, Settings.Effects * 0.5f);
            }
            float t = Mathf.InverseLerp(FallAt, HitAt, clock), after = clock - HitAt;
            faint.flail = 1f - Mathf.InverseLerp(0f, 0.12f, after);
            faint.spin = (1f - t) * -500f;
            faint.shock = 1f - Mathf.InverseLerp(0f, 0.1f, after);
            faint.shut = after > 0f ? 1f : 0f;
            faint.wind = after < 0f ? 1f : 0.3f;
            // 한 번 튀어 올랐다가 다시 엎어진다.
            float hop = Mathf.Clamp01(after / 0.42f);
            faint.height = after < 0f ? FallHeight * (1f - Mathf.Pow(t, 1.4f)) : 0.5f * 4f * hop * (1f - hop);
            if (after >= 0f && !hit) { hit = true; Land(1f); }
            if (after >= 0.42f && !bounced) { bounced = true; Land(0.35f); }

            var body = ground + Vector3.up * (faint.height + 0.3f);
            // 떨어지는 동안에는 땅에서 올려다보고, 엎어진 뒤에는 기절한 모습을 내려다보며 다가간다.
            float near = Ramp(0.3f, 2.9f, after);
            var low = ground + side * 4.3f - heading * 2.4f + Vector3.up * 1.3f;
            var high = ground + side * 2.9f + heading * 0.5f + Vector3.up * 2.3f;
            Aim(Vector3.Lerp(low, high, near), Vector3.Lerp(body, ground + heading * 0.45f + Vector3.up * 0.25f, near), Mathf.Lerp(50f, 42f, near));
        }

        void Land(float strength)
        {
            fire.Dust(ground, heading, strength);
            Feel.Shake(1.8f * strength);
            Sfx.Play(strength > 0.5f ? Sound.Slam : Sound.Step, strength > 0.5f ? 1f : 0.8f);
            if (strength > 0.5f) voice.PlayOneShot(boom, Settings.Effects * 0.35f);
        }

        // ---------- 3. 얼굴 ----------
        void Face()
        {
            (faint.height, faint.flail, faint.spin, faint.wind, faint.shock) = (0f, 0f, 0f, 1f, 0f);
            if (game.InTitle) faint.shut = 1f;
            float t = clock - FaceAt, pan = Mathf.SmoothStep(0f, 1f, t / (TitleAt - FaceAt)), idle = Mathf.Max(0f, clock - TitleAt);
            var face = hero.Head.position;
            if (game.InTitle) still = face;
            face = still;
            face.y = ground.y;

            // 화면 오른쪽(발치)에서 왼쪽(얼굴)으로 나란히 지나간다. 도착한 뒤에도 숨 쉬듯 조금씩 움직인다.
            float along = Mathf.Lerp(StartAlong, EndAlong, pan) + Mathf.Sin(idle * 0.35f) * 0.02f;
            var from = face + heading * along + side * 2.15f + Vector3.up * (0.4f + Mathf.Sin(idle * 0.5f) * 0.008f);
            var look = Quaternion.LookRotation(-side + Vector3.up * EndPitch);
            Crawl(face, t);
            // 눈을 뜨는 동안 얼굴로 조금 다가간다.
            float near = Ramp(0f, RiseAt, wake);
            from += (heading * 0.22f - side * 0.45f) * near;
            cam.transform.SetPositionAndRotation(from, look);
            Feel.Apply(cam, FaceView);
        }

        const float StartAlong = -1.35f, EndAlong = -0.34f, EndPitch = 0.01f, FaceView = 36f;
        Vector3 still;

        /// 달팽이가 얼굴 앞을 지나 화면 왼쪽 밖으로 사라진다. 몸을 늘였다 줄이며 나아간다.
        void Crawl(Vector3 face, float t)
        {
            float wave = Mathf.Sin(t * 3f), gone = Mathf.LerpUnclamped(-1.15f, 0.8f, t / (TitleAt - FaceAt));
            snail.gameObject.SetActive(gone < 1.1f);
            var at = face + heading * (gone + Mathf.Sin(t * 3f - 0.6f) * 0.006f) + side * 0.5f;
            at.y = Floor(at);
            snail.SetPositionAndRotation(at, Quaternion.LookRotation(heading));
            const float size = 0.22f;
            snail.localScale = new Vector3(size, size * (1f - wave * 0.03f), size * (1f + wave * 0.05f));
        }

        float Floor(Vector3 at) =>
            Physics.Raycast(new Vector3(at.x, ground.y + 0.6f, at.z), Vector3.down, out var hit, 1.2f, WorldLayout.Solid, QueryTriggerInteraction.Ignore) && hit.collider.GetComponentInParent<Combatant>() == null ? hit.point.y : ground.y;

        void OnDestroy()
        {
            if (snail != null) Destroy(snail.gameObject);
            if (top != null) Destroy(top.gameObject);
            if (bottom != null) Destroy(bottom.gameObject);
            if (engine != null) Destroy(engine);
            if (voice != null) Destroy(voice);
            foreach (var clip in new[] { boom, whistle, rise }) if (clip != null) Destroy(clip);
        }
    }
}
