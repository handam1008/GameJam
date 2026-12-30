using System;
using System.Reflection;
using DG.Tweening;
using SnailPlus;
using TinyWorld;
using UnityEngine;
using UnityEngine.UI;

namespace BasePlus
{
    /// 체력이 다하면 앞으로 쓰러지고, 어두워진 사이 시작 지점으로 옮겨져 엎드린 채 깨어나 일어난다.
    /// 원래 게임은 쓰러지자마자 화면을 어둡게 한다. 쓰러지는 동안만 그 전환을 멈춰 두므로 어두워지고 밝아지는 시간은 그대로다.
    public class Collapse
    {
        // HitAt은 쓰러지는 동작 가운데 몸이 땅에 닿는 때(0~1)
        const float FallSeconds = 1.15f, HitAt = 0.72f, FallEnd = 1.5f, BlackSeconds = 1f;
        const float OpenEyes = 0.35f, RiseAt = 0.6f, RiseEnd = 2.9f;
        const float WordsIn = 0.35f, WordsHold = 3.6f, WordsOut = 0.5f;

        enum Stage { None, Fall, Dark, Wake }

        static readonly FieldInfo StateField = typeof(GameManager).GetField("state", BindingFlags.Instance | BindingFlags.NonPublic);

        readonly Host host;
        readonly HeroRig hero;
        readonly EggLoss eggs;
        readonly GoldLoss gold;
        readonly HeroRig.Faint faint = new HeroRig.Faint { topple = true };
        readonly object busy, field;
        readonly Text words;
        Stage stage;
        bool down, broken, wet;
        float clock, spoken = -1f;

        GameManager Game => host.Game;
        Image Curtain => host.Ui.fade;

        public Collapse(Host host, HeroRig hero)
        {
            this.host = host;
            this.hero = hero;
            eggs = new EggLoss(host);
            gold = new GoldLoss(host);
            if (StateField != null)
            {
                busy = Enum.Parse(StateField.FieldType, "Busy");
                field = Enum.Parse(StateField.FieldType, "Field");
            }
            // 어두운 막보다 앞에 보여야 한다.
            words = PlusUi.Label("EggWords", Curtain.transform.parent, Vector2.one * 0.5f, Vector2.zero, new Vector2(1200f, 120f), 46, TextAnchor.MiddleCenter);
            words.text = "알이 전부 깨지고 말았다..";
            // 화면이 밝아진 뒤에도 읽히게 한다.
            var edge = words.gameObject.AddComponent<Shadow>();
            edge.effectColor = Palette.Ink.Alpha(0.8f);
            edge.effectDistance = new Vector2(2f, -3f);
            words.gameObject.SetActive(false);
        }

        public void Late()
        {
            bool now = Game.player.IsDown;
            if (now != down)
            {
                down = now;
                if (down) Begin();
                else
                {
                    eggs.Keep();
                    gold.Keep();
                }
            }
            float dt = Time.deltaTime;
            if (stage == Stage.Fall) Fall(dt);
            else if (stage == Stage.Dark) Dark();
            else if (stage == Stage.Wake) Wake(dt);
            if (stage != Stage.None) Cursor.visible = false;
            gold.Fade(dt);
            Speak();
        }

        void Begin()
        {
            // 원래 게임이 되돌아가기를 시작하지 않았으면 연출도 하지 않는다.
            if (StateField == null || !StateField.GetValue(Game).Equals(busy))
            {
                if (eggs.Break()) spoken = 0f;
                return;
            }
            (stage, clock, broken) = (Stage.Fall, 0f, false);
            wet = Game.player.Swimming;
            faint.rising = false;
            (faint.act, faint.weight, faint.height, faint.shut) = (wet ? -1f : 0f, 0f, 0f, 0f);
            faint.heading = Ahead();
            if (hero != null) hero.faint = faint;
            Hold();
        }

        /// 휘청하다 다리가 풀려 철푸덕 엎어진다. 물에서는 디딜 땅이 없어 그대로 힘이 빠진다.
        void Fall(float dt)
        {
            clock += dt;
            float t = Mathf.Clamp01(clock / FallSeconds);
            if (wet) faint.weight = Mathf.SmoothStep(0f, 1f, t);
            else faint.act = t;
            faint.height = Afloat();
            faint.shock = 0.6f * (1f - Mathf.Clamp01(t * 2f));
            faint.shut = Mathf.InverseLerp(0.4f, 0.72f, t);
            if (t >= HitAt && !broken)
            {
                broken = true;
                Fx.Dust(Game.player.transform.position + faint.heading * 0.4f, 10);
                Sfx.Play(Sound.Step, 1f);
                Feel.Shake(0.2f);
                if (eggs.Break()) spoken = -2f;
            }
            if (clock < FallEnd) { Hold(); return; }
            stage = Stage.Dark;
            DOTween.Play(Curtain);
            if (spoken < -1f) spoken = 0f;
        }

        void Hold() => DOTween.Pause(Curtain);

        /// 물 위에서는 가라앉지 않고 엎드린 채 뜬다.
        float Afloat()
        {
            var player = Game.player;
            return player.Swimming && !player.Submerged ? Mathf.Max(0f, WorldLayout.WaterLevel - player.transform.position.y - 0.15f) : 0f;
        }

        /// 시작 지점으로 옮겨지면 원래 게임은 바로 밝아지며 움직이게 한다. 까만 채로 조금 더 머물고, 다 일어날 때까지 조작을 미룬다.
        void Dark()
        {
            if (!StateField.GetValue(Game).Equals(field)) return;
            StateField.SetValue(Game, busy);
            (stage, clock) = (Stage.Wake, -BlackSeconds);
            gold.Take();
            gold.Show(0f);
            faint.heading = Ahead();
            faint.rising = true;
            (faint.act, faint.weight, faint.height, faint.shock, faint.shut) = (0f, 1f, 0f, 0f, 1f);
            Hold();
        }

        void Wake(float dt)
        {
            bool dark = clock < 0f;
            clock += dt;
            gold.Show(Mathf.InverseLerp(RiseAt, RiseEnd, clock));
            if (clock < 0f) { Hold(); return; }
            if (dark) DOTween.Play(Curtain);
            faint.shut = 1f - Mathf.InverseLerp(OpenEyes, OpenEyes + 0.3f, clock);
            faint.act = Mathf.InverseLerp(RiseAt, RiseEnd, clock);
            if (clock < RiseEnd) return;
            stage = Stage.None;
            if (hero != null) hero.faint = null;
            if (StateField.GetValue(Game).Equals(busy)) StateField.SetValue(Game, field);
        }

        Vector3 Ahead()
        {
            var way = Game.player.transform.forward;
            way.y = 0f;
            return way.sqrMagnitude > 0.001f ? way.normalized : Vector3.forward;
        }

        void Speak()
        {
            if (spoken < 0f) return;
            spoken += Time.unscaledDeltaTime;
            float left = WordsIn + WordsHold + WordsOut - spoken;
            words.gameObject.SetActive(left > 0f);
            words.color = Palette.Cream.Alpha(Mathf.Min(Mathf.Clamp01(spoken / WordsIn), Mathf.Clamp01(left / WordsOut)));
            if (left <= 0f) spoken = -1f;
        }
    }
}
