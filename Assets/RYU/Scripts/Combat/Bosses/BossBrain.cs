using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace TinyWorld
{
    /// 수호신과 우두머리의 공격 패턴. 종마다 이것을 이어받은 스크립트가 하나씩 있다.
    /// 흐름: 기본 공격을 몇 번 하다가 패턴 하나 → 예고(0.5~1초) → 공격 → 1.5초 쉬는 틈(머리 위에 별).
    /// 체력이 절반 밑이면 화가 나서 예고가 짧아지고, 쉬는 틈 사이가 줄고, 패턴이 하나 더 열린다.
    [DisallowMultipleComponent]
    public abstract class BossBrain : MonoBehaviour
    {
        public const float Recovery = 1.5f;
        const float CalmGap = 1.8f, AngryGap = 1f, AmbientRange = 70f, LeadSeconds = 0.9f;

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
        protected float Tempo(float seconds) => seconds * (Angry ? 0.65f : 0.85f);
        protected float Power(float times) => Me.Power * times;
        protected Vector3 Ground => Me.transform.position;
        protected float Size => Me.transform.localScale.x;
        protected Vector3 FoeAt => FoeIn(LeadSeconds);
        protected Vector3 Facing { get { var f = Me.transform.forward; f.y = 0f; return f.normalized; } }

        protected Vector3 FoeIn(float seconds)
        {
            if (Foe == null) return Ground + Me.transform.forward * 4f;
            var straight = Foe.Ahead(Tempo(seconds));
            var lead = straight - Foe.transform.position;
            var from = Foe.transform.position - Ground;
            from.y = 0f;
            var away = from.normalized;
            float turn = Vector3.Dot(lead, Vector3.Cross(Vector3.up, away)) / Mathf.Max(from.magnitude, 1f) * Mathf.Rad2Deg;
            var around = Ground + Quaternion.Euler(0f, turn, 0f) * (from + away * Vector3.Dot(lead, away));
            around.y = straight.y;
            return Vector3.Lerp(straight, around, 0.5f);
        }

        public void Wake(Creature me)
        {
            Halt();
            Me = me;
            Foe = null;
            Angry = false;
            rest = 0f;
            gap = CalmGap;
            turn = 0;
        }

        void Halt()
        {
            StopAllCoroutines();
            Busy = aimless = false;
            drive = Vector3.zero;
            Halted();
        }

        protected virtual void Halted() { }

        /// 매 프레임 Creature.Fight에서 부른다. true면 이번 프레임은 패턴이 몸을 움직인다.
        public bool Steer(Combatant foe)
        {
            Foe = foe;
            if (Angry && Me.HpRatio >= 1f) Angry = false;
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
            int pick = !Angry ? turn % Patterns : turn % 2 == 1 ? Patterns : turn / 2 % Patterns;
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
            if (Busy && (Me.IsDown || Me.Covered || Me.Stunned))
            {
                Halt();
                rest = 0f;
                gap = Angry ? AngryGap : CalmGap;
            }
            if (Me.Stunned && Time.frameCount % 2 == 0) Fx.Dizzy(Me.Center + Vector3.up * (Me.Radius + 0.6f * Size), 0.5f * Size);
            if ((ambientLeft -= Time.deltaTime) > 0f) return;
            ambientLeft = 0.1f;
            var player = GameManager.Instance != null ? GameManager.Instance.player : null;
            if (player == null || Me.Covered || (player.transform.position - Ground).sqrMagnitude > AmbientRange * AmbientRange) return;
            Ambient(Ground, Me.Radius * 2.2f + 1f, Angry);
        }

        void OnDisable() => Halt();

        /// 퍼져 나가는 충격파. 땅에 서 있는 것만 맞는다.
        public static IEnumerator Wave(Combatant source, Vector3 center, float reach, float seconds, float damage, Element element, Color color, Color spark)
        {
            var hit = new HashSet<Combatant>();
            float start = source.Radius + 1f, step = 0f;
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                float r = Mathf.Lerp(start, reach, t / seconds);
                if ((step -= Time.deltaTime) <= 0f)
                {
                    step = 0.05f;
                    Fx.Ring(center, color, r, 0.12f);
                    int n = Mathf.Clamp((int)(r * 2.5f), 12, 40);
                    for (int i = 0; i < n; i++)
                    {
                        float a = (i + UnityEngine.Random.value) / n * Mathf.PI * 2f;
                        var p = center + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * r;
                        p.y = WorldLayout.Height(p.x, p.z) + 0.2f;
                        Fx.Particle(FxKind.Flame, p, Vector3.up * 2.5f, i % 3 == 0 ? spark : color, 0.7f, 0.3f);
                    }
                }
                for (int i = Combatant.All.Count - 1; i >= 0; i--)
                {
                    var c = Combatant.All[i];
                    if (c.Team != Team.Player || !c.Targetable || hit.Contains(c)) continue;
                    if (c is PlayerController player && !player.Grounded) continue;
                    var to = c.transform.position - center;
                    to.y = 0f;
                    if (Mathf.Abs(to.magnitude - r) > 0.9f + c.Radius) continue;
                    hit.Add(c);
                    c.TakeDamage(damage, element, source);
                    c.Push(to.normalized, 6f);
                    Fx.Burst(c.Center, color, 12, 5f);
                }
                yield return null;
            }
        }

        /// 둘레의 무작위 한 점 (바닥 높이)
        protected static Vector3 Around(Vector3 center, float radius)
        {
            var p = UnityEngine.Random.insideUnitCircle * radius;
            return center + new Vector3(p.x, 0f, p.y);
        }
    }
}
