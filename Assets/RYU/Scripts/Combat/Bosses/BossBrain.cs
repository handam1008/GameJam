using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace TinyWorld
{
    /// 수호신과 우두머리의 공격 패턴. 종마다 이것을 이어받은 스크립트가 하나씩 있다.
    /// 흐름: 기본 공격을 몇 번 하다가 패턴 하나 → 예고(0.6~1.2초) → 공격 → 1.5초 쉬는 틈(머리 위에 별).
    /// 체력이 절반 밑이면 화가 나서 예고가 짧아지고, 쉬는 틈 사이가 줄고, 패턴이 하나 더 열린다.
    [DisallowMultipleComponent]
    public abstract class BossBrain : MonoBehaviour
    {
        public const float Recovery = 1.5f;
        const float CalmGap = 2.6f, AngryGap = 1.6f, AmbientRange = 70f;

        static readonly Dictionary<string, Type> Kinds = new Dictionary<string, Type>
        {
            ["Snail_WindBoss"] = typeof(WindGuardian),
            ["Snail_Fossil"] = typeof(EarthGuardian),
            ["Snail_Volcano"] = typeof(VolcanoGuardian),
            ["Snail_Apple"] = typeof(WaterGuardian),
            ["Snail_CoralKing"] = typeof(CoralKing),
            ["Snail_Sun"] = typeof(SunChief),
            ["Snail_Mushroom"] = typeof(MushroomChief),
            ["Snail_ForgotKing"] = typeof(ForgotKing),
            ["Snail_Glacier"] = typeof(GlacierChief),
        };

        /// 이 종에 맞는 패턴이 있으면 붙인다. 없으면 null.
        public static BossBrain Attach(GameObject body, SpeciesData species)
        {
            if (species == null || !Kinds.TryGetValue(species.name, out var kind)) return null;
            var brain = (BossBrain)body.AddComponent(kind);
            brain.enabled = false;
            return brain;
        }

        protected Creature Me { get; private set; }
        protected Combatant Foe { get; private set; }
        public bool Busy { get; private set; }
        public bool Angry { get; private set; }
        /// 패턴이 정한 이동. 바쁜 동안 매 프레임 이만큼 움직인다.
        protected Vector3 drive;
        /// true면 패턴 중 몸이 플레이어 대신 움직이는 쪽을 본다 (구르기 같은 돌진용).
        protected bool aimless;

        float rest, gap, ambientLeft;
        int turn;

        /// 처음부터 쓰는 패턴 수. 화나면 이 번호(Patterns)의 패턴이 하나 더 열린다.
        protected abstract int Patterns { get; }
        protected abstract Color Tone { get; }
        protected abstract IEnumerator Pattern(int index);
        /// 보스 둘레에 늘 떨어지는 파티클. 1초에 10번쯤 불린다.
        protected abstract void Ambient(Vector3 ground, float radius, bool angry);

        /// 예고 시간. 화나면 짧아진다.
        protected float Tempo(float seconds) => Angry ? seconds * 0.72f : seconds;
        protected float Power(float times) => Me.Power * times;
        protected Vector3 Ground => Me.transform.position;
        protected float Size => Me.transform.localScale.x;
        protected Vector3 FoeAt => Foe != null ? Foe.transform.position : Ground + Me.transform.forward * 4f;
        protected Vector3 Facing { get { var f = Me.transform.forward; f.y = 0f; return f.normalized; } }

        public void Wake(Creature me)
        {
            StopAllCoroutines();
            Me = me;
            Foe = null;
            Busy = Angry = false;
            rest = 0f;
            gap = CalmGap;
            turn = 0;
            drive = Vector3.zero;
        }

        /// 매 프레임 Creature.Fight에서 부른다. true면 이번 프레임은 패턴이 몸을 움직인다.
        public bool Steer(Combatant foe)
        {
            Foe = foe;
            if (!Angry && Me.HpRatio < 0.5f)
            {
                Angry = true;
                Enrage();
            }
            if (Busy)
            {
                Me.Drive(drive, aimless ? null : foe);
                return true;
            }
            if (rest > 0f)
            {
                rest -= Time.deltaTime;
                Me.Drive(Vector3.zero, null);
                if (Time.frameCount % 2 == 0) Fx.Dizzy(Me.Center + Vector3.up * (Me.Radius + 0.6f * Size), 0.5f * Size);
                return true;
            }
            if ((gap -= Time.deltaTime) > 0f) return false;
            int count = Patterns + (Angry ? 1 : 0);
            int pick = Angry && turn % 2 == 1 ? Patterns : turn % Patterns;
            turn++;
            StartCoroutine(Run(Mathf.Min(pick, count - 1)));
            return true;
        }

        IEnumerator Run(int index)
        {
            Busy = true;
            drive = Vector3.zero;
            yield return Pattern(index);
            drive = Vector3.zero;
            aimless = false;
            Busy = false;
            rest = Recovery;
            gap = Angry ? AngryGap : CalmGap;
        }

        /// 받는 피해를 바꾼다. 껍데기에 숨는 패턴 같은 데서 쓴다.
        public virtual float Guard(float amount, Combatant source) => amount;

        protected virtual void Enrage()
        {
            Fx.Rage(Ground, Me.Radius * 2f, Tone);
            Fx.WorldText(Me.Center + Vector3.up * (Me.Radius + 1.5f * Size), "화났다!", Palette.Danger, 0.26f);
            Sfx.Play(Sound.Roar, 1f, 0f);
            Me.Pulse(2.5f);
        }

        /// 예고하는 동안 몸을 부풀리며 기다린다.
        protected IEnumerator Charge(float seconds)
        {
            seconds = Tempo(seconds);
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                Me.Pulse(Mathf.Lerp(0.4f, 1.6f, t / seconds));
                yield return null;
            }
        }

        void Update()
        {
            if (Me == null) return;
            if (Busy && (Me.IsDown || Me.Covered))
            {
                StopAllCoroutines();
                Busy = false;
                drive = Vector3.zero;
                aimless = false;
            }
            if ((ambientLeft -= Time.deltaTime) > 0f) return;
            ambientLeft = 0.1f;
            var player = GameManager.Instance != null ? GameManager.Instance.player : null;
            if (player == null || Me.Covered || (player.transform.position - Ground).sqrMagnitude > AmbientRange * AmbientRange) return;
            Ambient(Ground, Me.Radius * 2.2f + 1f, Angry);
        }

        void OnDisable()
        {
            StopAllCoroutines();
            Busy = false;
        }

        /// 둘레의 무작위 한 점 (바닥 높이)
        protected static Vector3 Around(Vector3 center, float radius)
        {
            var p = UnityEngine.Random.insideUnitCircle * radius;
            return center + new Vector3(p.x, 0f, p.y);
        }
    }
}
