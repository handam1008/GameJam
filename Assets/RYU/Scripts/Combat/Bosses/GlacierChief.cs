using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace TinyWorld
{
    /// 소라산 빙하달팽이 우두머리 (레벨 99).
    /// 1. 고드름 비: 그림자가 깔린 자리에 고드름이 떨어지고 서리 바닥이 남는다. 서리 위에서는 느려진다.
    /// 2. 얼음 입김: 앞쪽 부채꼴로 1.5초 동안 얼음 입김을 뿜고 서리 바닥을 남긴다.
    /// 3. (화났을 때) 얼음 고리: 보스 둘레 넓은 고리가 얼어붙는다. 이번엔 보스 곁(안쪽 원)이 안전하다.
    public class GlacierChief : BossBrain
    {
        static readonly Color Frost = new Color(0.72f, 0.9f, 1f);
        static readonly Color Snow = new Color(0.96f, 0.98f, 1f);

        protected override int Patterns => 2;
        protected override Color Tone => Palette.Ice;

        protected override IEnumerator Pattern(int index)
        {
            switch (index)
            {
                case 0: return Icicles();
                case 1: return Breath();
                default: return Ring();
            }
        }

        IEnumerator Icicles()
        {
            int count = Angry ? 8 : 5;
            Fx.WorldText(Me.Center + Vector3.up * (Me.Radius + 1.2f), "머리 위를 조심!", Frost, 0.18f);
            yield return Charge(0.5f);
            for (int i = 0; i < count; i++)
            {
                var at = i == 0 ? FoeAt : Around(FoeAt, 6f);
                at.y = WorldLayout.Height(at.x, at.z);
                StartCoroutine(Icicle(at, Tempo(1.1f)));
                yield return new WaitForSeconds(Tempo(0.25f));
            }
            yield return new WaitForSeconds(Tempo(1.2f));
        }

        IEnumerator Icicle(Vector3 at, float warn)
        {
            const float radius = 1.8f;
            Fx.Shadow(at, radius, warn);
            Fx.Circle(at, Palette.Danger.Alpha(0.9f), radius, warn);
            yield return new WaitForSeconds(warn - 0.35f);
            var sky = at + Vector3.up * 18f;
            for (float t = 0f; t < 0.35f; t += Time.deltaTime)
            {
                var p = Vector3.Lerp(sky, at, t / 0.35f);
                Fx.Particle(FxKind.Crystal, p, Vector3.down * 40f, Frost, 1.4f, 0.06f);
                Fx.Particle(FxKind.Streak, p + Vector3.up, Vector3.down * 10f, Snow, 0.5f, 0.15f);
                yield return null;
            }
            Fx.Skill(Element.Ice, at, radius);
            Fx.Ring(at, Snow, radius * 1.6f, 0.4f);
            for (int i = 0; i < 14; i++)
            {
                var v = Random.onUnitSphere * 5f;
                Fx.Particle(FxKind.Crystal, at + Vector3.up * 0.3f, new Vector3(v.x, Random.Range(4f, 8f), v.z), Random.value < 0.5f ? Frost : Snow, Random.Range(0.2f, 0.45f), 0.8f);
            }
            Sfx.Play(Sound.ShieldBreak, 0.6f, 0.15f, 1.4f);
            Feel.Shake(0.25f, at);
            Combatant.DamageArea(at, radius, Power(1f), Element.Ice, Team.Player, Me);
            Floor(at, radius * 1.1f, 3f);
        }

        /// 서리 바닥: 밟으면 느려지고 조금씩 언다.
        void Floor(Vector3 at, float radius, float seconds)
        {
            Fx.Puddle(at, radius, Frost.Alpha(0.6f), Snow, seconds);
            var floor = BossHazard.Open(Me, at, radius, seconds, Power(0.15f), Element.Ice);
            floor.slowSeconds = 0.8f;
            floor.paint = (center, r) =>
            {
                if (Random.value < 0.4f) Fx.Particle(FxKind.Crystal, Around(center, r * 0.9f) + Vector3.up * 0.1f, Vector3.up * 0.3f, Random.value < 0.5f ? Frost : Snow, Random.Range(0.12f, 0.25f), 0.8f);
                if (Random.value < 0.25f) Fx.Particle(FxKind.Cloud, Around(center, r * 0.7f), Vector3.up * 0.2f, Frost.Alpha(0.4f), Random.Range(0.8f, 1.2f), 1f);
            };
        }

        IEnumerator Breath()
        {
            const float reach = 12f, degrees = 60f;
            var forward = FoeAt - Ground;
            forward.y = 0f;
            forward.Normalize();
            Me.TurnTo(FoeAt);
            Fx.WarnCone(Ground, forward, reach, degrees, Tempo(0.9f), Palette.Danger);
            Sfx.Play(Sound.Warning, 0.7f);
            for (float t = 0f; t < Tempo(0.9f); t += Time.deltaTime)
            {
                Me.Pulse(Mathf.Lerp(0.4f, 1.6f, t / Tempo(0.9f)));
                var from = Me.Center + Random.onUnitSphere * 3f;
                Fx.Particle(FxKind.Streak, from, (Me.Center - from) * 3f, Frost, 0.3f, 0.3f);
                yield return null;
            }
            Sfx.Play(Sound.Wind, 1f, 0.1f, 1.4f);
            var tick = new Dictionary<Combatant, float>();
            var mouth = Me.Center + forward * Me.Radius;
            for (float t = 0f; t < 1.5f; t += Time.deltaTime)
            {
                for (int i = 0; i < 5; i++)
                {
                    var dir = Quaternion.Euler(0f, Random.Range(-degrees, degrees) * 0.5f, 0f) * forward;
                    Fx.Particle(i % 2 == 0 ? FxKind.Cloud : FxKind.Crystal, mouth, dir * Random.Range(10f, 16f) + Vector3.up * Random.Range(-0.5f, 1f), i % 2 == 0 ? Frost.Alpha(0.7f) : Snow, i % 2 == 0 ? Random.Range(0.8f, 1.4f) : 0.3f, 0.8f);
                }
                for (int i = Combatant.All.Count - 1; i >= 0; i--)
                {
                    var c = Combatant.All[i];
                    if (c.Team != Team.Player || !c.Targetable) continue;
                    var to = c.transform.position - Ground;
                    to.y = 0f;
                    if (to.magnitude > reach + c.Radius || Vector3.Angle(forward, to) > degrees * 0.5f) continue;
                    if (tick.TryGetValue(c, out var next) && Time.time < next) continue;
                    tick[c] = Time.time + 0.4f;
                    c.TakeDamage(Power(0.5f), Element.Ice, Me);
                    c.Slow(1.2f);
                }
                yield return null;
            }
            for (int i = 0; i < 3; i++)
            {
                var at = Ground + Quaternion.Euler(0f, (i - 1) * 18f, 0f) * forward * (5f + i % 2 * 3f);
                at.y = WorldLayout.Height(at.x, at.z);
                Floor(at, 2.2f, 4f);
            }
        }

        IEnumerator Ring()
        {
            const float inner = 4f, outer = 13f;
            Fx.Circle(Ground, Palette.Danger.Alpha(0.9f), outer, Tempo(1.4f));
            Fx.Circle(Ground, Palette.Heal.Alpha(0.9f), inner, Tempo(1.4f));
            Fx.Ring(Ground, Snow, outer, Tempo(1.4f));
            Fx.WorldText(Me.Center + Vector3.up * (Me.Radius + 1.2f), "곁으로 붙어라!", Palette.Heal, 0.2f);
            Sfx.Play(Sound.Warning, 1f);
            for (float t = 0f; t < Tempo(1.4f); t += Time.deltaTime)
            {
                Me.Pulse(Mathf.Lerp(0.5f, 2f, t / Tempo(1.4f)));
                if (Random.value < 40f * Time.deltaTime)
                {
                    float a = Random.value * Mathf.PI * 2f, r = Random.Range(inner, outer);
                    var p = Ground + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * r;
                    Fx.Particle(FxKind.Crystal, p, Vector3.up * 1.5f, Frost, 0.25f, 0.5f);
                }
                yield return null;
            }
            Fx.Rage(Ground, inner, Palette.Ice);
            for (int i = 0; i < 36; i++)
            {
                float a = i / 36f * Mathf.PI * 2f;
                var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                for (int k = 0; k < 3; k++)
                {
                    var p = Ground + dir * Mathf.Lerp(inner + 0.5f, outer, (k + Random.value) / 3f);
                    p.y = WorldLayout.Height(p.x, p.z);
                    Fx.Particle(FxKind.Crystal, p, Vector3.up * 0.5f, Random.value < 0.5f ? Frost : Snow, Random.Range(1f, 1.8f), 1f);
                }
            }
            Sfx.Play(Sound.ShieldBreak, 1f, 0f, 0.7f);
            Feel.Shake(0.8f, Ground);
            for (int i = Combatant.All.Count - 1; i >= 0; i--)
            {
                var c = Combatant.All[i];
                if (c.Team != Team.Player || !c.Targetable) continue;
                var to = c.transform.position - Ground;
                to.y = 0f;
                float d = to.magnitude;
                if (d < inner || d > outer + c.Radius) continue;
                c.TakeDamage(Power(1.5f), Element.Ice, Me);
                c.Slow(3f);
                if (!c.Evading) Fx.WorldText(c.Center + Vector3.up, "얼어붙음", Frost, 0.16f);
            }
            yield return new WaitForSeconds(0.5f);
        }

        protected override void Ambient(Vector3 ground, float radius, bool angry)
        {
            int flakes = angry ? 5 : 3;
            for (int i = 0; i < flakes; i++)
                Fx.Particle(FxKind.Chip, Around(ground, radius * 1.3f) + Vector3.up * (Me.Radius * 2f + Random.Range(1f, 3f)), new Vector3(Random.Range(-0.5f, 0.5f), -1.2f, Random.Range(-0.5f, 0.5f)), Snow, Random.Range(0.1f, 0.2f), 2.5f);
            if (Random.value < 0.4f) Fx.Particle(FxKind.Cloud, Around(ground, radius), Vector3.up * 0.2f, Frost.Alpha(0.4f), Random.Range(1f, 1.6f), 1.8f);
            if (Random.value < 0.3f) Fx.Particle(FxKind.Crystal, Me.Center + Random.insideUnitSphere * Me.Radius, Vector3.up * 0.5f, Frost, 0.15f, 0.6f);
        }
    }
}
