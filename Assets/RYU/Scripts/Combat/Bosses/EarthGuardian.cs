using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace TinyWorld
{
    /// 땅 수호신 화석 달팽이 (거목 숲, 레벨 22). 껍데기 사막 우두머리 '잠든 화석 달팽이'도 같은 패턴을 쓴다.
    /// 1. 내려찍기: 발밑에 원이 깔리고 1초 뒤 땅이 터진다. 화나면 세 번 이어서.
    /// 2. 화석 가시 줄: 보스에서 플레이어 쪽으로 줄이 그어지고 가시가 차례로 솟는다.
    /// 3. (화났을 때) 껍데기 숨기: 4초 동안 앞에서 오는 공격을 막고 둘레에 돌을 돌린다. 뒤에서 때려야 한다.
    public class EarthGuardian : BossBrain
    {
        const float ShellSeconds = 4f;

        float shellUntil;
        bool Shelled => Time.time < shellUntil;

        protected override int Patterns => 2;
        protected override Color Tone => Palette.Earth;

        protected override IEnumerator Pattern(int index)
        {
            switch (index)
            {
                case 0: return Stomps();
                case 1: return Spikes();
                default: return Shell();
            }
        }

        IEnumerator Stomps()
        {
            int count = Angry ? 3 : 1;
            for (int i = 0; i < count; i++)
            {
                var at = FoeAt;
                float radius = 4.5f;
                Fx.Warn(at, radius, Tempo(1f), Palette.Danger);
                Sfx.Play(Sound.Warning, 0.7f);
                StartCoroutine(Rumble(at, radius, Tempo(1f)));
                yield return Charge(1f);
                Me.Pulse(2.5f);
                Fx.Skill(Element.Earth, at, radius);
                Fx.Ring(at, Palette.Cream, radius * 1.8f, 0.6f);
                for (int r = 0; r < 18; r++)
                {
                    var v = Random.onUnitSphere * 5f;
                    Fx.Particle(FxKind.Rock, at + Vector3.up * 0.4f, new Vector3(v.x, Random.Range(6f, 12f), v.z), Color.Lerp(Palette.Earth, Palette.StoneDark, Random.value), Random.Range(0.25f, 0.6f), 1.1f);
                }
                Sfx.Play(Sound.Slam);
                Feel.Shake(0.8f, at);
                Combatant.DamageArea(at, radius, Power(1.3f), Element.Earth, Team.Player, Me);
                yield return new WaitForSeconds(0.25f);
            }
        }

        IEnumerator Spikes()
        {
            var from = Ground;
            var way = FoeAt - from;
            way.y = 0f;
            way.Normalize();
            float length = 18f, width = 2.4f;
            Fx.WarnLine(from, way, length, width, Tempo(0.9f), Palette.Danger);
            Sfx.Play(Sound.Warning, 0.7f);
            yield return Charge(0.9f);
            var hit = new HashSet<Combatant>();
            Sfx.Play(Sound.Earth, 0.9f);
            for (float d = Me.Radius + 1f; d <= length; d += 1.5f)
            {
                var at = from + way * d;
                at.y = WorldLayout.Height(at.x, at.z);
                for (int i = 0; i < 3; i++)
                {
                    Fx.Particle(FxKind.Crystal, at + Random.insideUnitSphere * 0.5f, Vector3.zero, Color.Lerp(Palette.Earth, Palette.Cream, Random.value * 0.4f), Random.Range(1.4f, 2.4f), 0.9f);
                }
                Fx.Dust(at, 4);
                Fx.Particle(FxKind.Rock, at + Vector3.up * 0.3f, Vector3.up * 7f + Random.insideUnitSphere * 2f, Palette.StoneDark, 0.35f, 0.9f);
                for (int i = Combatant.All.Count - 1; i >= 0; i--)
                {
                    var c = Combatant.All[i];
                    if (c.Team != Team.Player || !c.Targetable) continue;
                    var to = c.transform.position - at;
                    to.y = 0f;
                    if (to.magnitude <= width * 0.6f + c.Radius && hit.Add(c)) c.TakeDamage(Power(1.1f), Element.Earth, Me);
                }
                Feel.Shake(0.15f, at);
                yield return new WaitForSeconds(0.05f);
            }
        }

        IEnumerator Shell()
        {
            Fx.Warn(Ground, Me.Radius + 2.5f, Tempo(0.6f), Palette.Danger);
            yield return Charge(0.6f);
            aimless = true;
            shellUntil = Time.time + ShellSeconds;
            Sfx.Play(Sound.ShieldBlock, 1f, 0f);
            Fx.Ring(Ground, Palette.Earth, Me.Radius * 3f, 0.6f);
            float next = 0f;
            for (float t = 0f; t < ShellSeconds; t += Time.deltaTime)
            {
                Me.Pulse(0.6f);
                float angle = t * 5f;
                for (int i = 0; i < 4; i++)
                {
                    float a = angle + i * Mathf.PI * 0.5f;
                    var side = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                    Fx.Particle(FxKind.Rock, Ground + side * (Me.Radius + 2f) + Vector3.up * (0.8f + Mathf.Sin(t * 6f + i) * 0.3f), new Vector3(-side.z, 0f, side.x) * 4f, Color.Lerp(Palette.Earth, Palette.StoneDark, 0.4f), 0.45f, 0.15f);
                }
                if (t >= next)
                {
                    next += 0.8f;
                    Fx.Ring(Ground, Palette.Earth, Me.Radius + 2.5f, 0.4f);
                    Fx.Dust(Ground, 6);
                    Combatant.DamageArea(Ground, Me.Radius + 2.5f, Power(0.5f), Element.Earth, Team.Player, Me);
                }
                yield return null;
            }
            shellUntil = 0f;
        }

        protected override void Halted() => shellUntil = 0f;

        /// 껍데기에 숨은 동안 앞에서 온 공격은 15%만 들어간다.
        public override float Guard(float amount, Combatant source)
        {
            if (!Shelled || source == null) return amount;
            var to = source.transform.position - Ground;
            to.y = 0f;
            if (Vector3.Dot(Facing, to.normalized) < -0.2f) return amount * 1.3f;
            Fx.Ring(Me.Center, Palette.Cream, Me.Radius * 2f, 0.25f);
            Fx.WorldText(Me.Center + Vector3.up * (Me.Radius + 0.8f), "막힘! 뒤로", Palette.Cream, 0.16f);
            Sfx.Play(Sound.ShieldBlock, 0.6f);
            return amount * 0.15f;
        }

        IEnumerator Rumble(Vector3 at, float radius, float seconds)
        {
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                if (Random.value < 25f * Time.deltaTime)
                {
                    var p = Around(at, radius);
                    Fx.Particle(FxKind.Rock, p + Vector3.up * 0.1f, Vector3.up * Random.Range(2f, 4f), Palette.StoneDark, Random.Range(0.12f, 0.25f), 0.5f);
                    Fx.Particle(FxKind.Puff, p, Vector3.up * 0.6f, Palette.Path, Random.Range(0.4f, 0.7f), 0.5f);
                }
                yield return null;
            }
        }

        protected override void Ambient(Vector3 ground, float radius, bool angry)
        {
            var top = Around(ground, radius * 0.8f) + Vector3.up * (Me.Radius * 2f + Random.Range(0f, 1.5f));
            Fx.Particle(FxKind.Rock, top, new Vector3(Random.Range(-1f, 1f), -2f, Random.Range(-1f, 1f)), Color.Lerp(Palette.Earth, Palette.StoneDark, Random.value), Random.Range(0.1f, 0.22f), 1.2f);
            Fx.Particle(FxKind.Chip, Around(ground, radius) + Vector3.up * Random.Range(0.5f, 2.5f), Vector3.up * 0.5f, Color.Lerp(Palette.Earth, Palette.Gold, Random.value * 0.4f), Random.Range(0.12f, 0.2f), 1.5f);
            if (angry || Random.value < 0.3f) Fx.Particle(FxKind.Puff, Around(ground, radius), Vector3.up * 0.4f, Palette.Path, Random.Range(0.5f, 0.9f), 0.8f);
            if (Shelled) Fx.Particle(FxKind.Crystal, Around(ground, radius * 0.6f), Vector3.up * 2f, Palette.Gold, 0.4f, 0.4f);
        }
    }
}
