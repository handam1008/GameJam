using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace TinyWorld
{
    /// 껍데기 사막 껍데기 지킴이 태양팽이 (껍데기 투기장 마지막 판, 레벨 52).
    /// 1. 모래 잠수: 모래 속으로 파고들어 플레이어 밑까지 달려간 뒤 솟아오른다. 발밑 원을 보고 빠진다.
    /// 2. 햇빛 줄기: 보스에서 뻗은 빛줄기가 천천히 돈다. 도는 방향 반대로 돌거나 보스 뒤로 붙는다.
    /// 3. (화났을 때) 쌍 햇빛: 양쪽으로 뻗은 빛줄기 두 개가 더 넓게 돈다.
    public class SunChief : BossBrain
    {
        static readonly Color Sand = new Color(0.93f, 0.8f, 0.55f);

        protected override int Patterns => 2;
        protected override Color Tone => Palette.Gold;

        protected override IEnumerator Pattern(int index)
        {
            switch (index)
            {
                case 0: return Dive();
                case 1: return Beams(1, 120f, 3f);
                default: return Beams(2, 200f, 3.5f);
            }
        }

        IEnumerator Dive()
        {
            Fx.Warn(Ground, Me.Radius + 1.5f, Tempo(0.6f), Palette.Danger);
            Sfx.Play(Sound.Earth, 0.7f, 0.1f, 0.8f);
            yield return Charge(0.6f);
            for (int i = 0; i < 20; i++)
                Fx.Particle(FxKind.Cloud, Ground + Random.insideUnitSphere * Me.Radius, Vector3.up * Random.Range(1f, 3f), Sand, Random.Range(1f, 1.8f), 0.9f);
            var target = FoeIn(1.3f);
            Fx.Warn(target, 3.5f, Tempo(1.3f), Palette.Danger);
            Sfx.Play(Sound.Warning, 0.8f);
            aimless = true;
            for (float t = 0f; t < Tempo(1.3f); t += Time.deltaTime)
            {
                var to = target - Ground;
                to.y = 0f;
                drive = to.magnitude > 0.6f ? to.normalized * 16f : Vector3.zero;
                Me.Pulse(0.2f);
                Fx.Particle(FxKind.Cloud, Ground + Random.insideUnitSphere * Me.Radius, Vector3.up * 1.5f, Sand, Random.Range(1.2f, 2f), 0.6f);
                Fx.Particle(FxKind.Rock, Ground + Vector3.up * 0.2f, Random.insideUnitSphere * 3f + Vector3.up * 4f, Sand, 0.2f, 0.6f);
                yield return null;
            }
            drive = Vector3.zero;
            aimless = false;
            Me.Pulse(3f);
            Fx.Skill(Element.Earth, target, 3.5f);
            Fx.Flash(target + Vector3.up, Palette.Sun, 6f, 0.3f);
            Fx.Ring(target, Palette.Gold, 5f, 0.5f);
            for (int i = 0; i < 30; i++)
            {
                var v = Random.onUnitSphere * 5f;
                Fx.Particle(i % 3 == 0 ? FxKind.Crystal : FxKind.Rock, target + Vector3.up * 0.3f, new Vector3(v.x, Random.Range(6f, 12f), v.z), i % 3 == 0 ? Palette.Gold : Sand, Random.Range(0.2f, 0.5f), 1f);
            }
            Sfx.Play(Sound.Slam);
            Feel.Shake(0.7f, target);
            Combatant.DamageArea(target, 3.5f, Power(1.4f), Element.Earth, Team.Player, Me);
        }

        IEnumerator Beams(int count, float sweep, float seconds)
        {
            const float reach = 15f, width = 1.8f;
            var start = FoeAt - Ground;
            start.y = 0f;
            float from = Mathf.Atan2(start.x, start.z) * Mathf.Rad2Deg - (count == 1 ? 25f : 0f);
            float spin = Random.value < 0.5f ? 1f : -1f;
            for (int b = 0; b < count; b++)
                Fx.WarnLine(Ground, Quaternion.Euler(0f, from + b * 180f, 0f) * Vector3.forward, reach, width, Tempo(1f), Palette.Danger);
            Fx.WorldText(Me.Center + Vector3.up * (Me.Radius + 1.2f), spin > 0 ? "햇빛이 왼쪽으로 돈다" : "햇빛이 오른쪽으로 돈다", Palette.Sun, 0.18f);
            Sfx.Play(Sound.Beam, 0.7f, 0f, 0.8f);
            yield return Charge(1f);
            seconds = Tempo(seconds);
            var tick = new Dictionary<Combatant, float>();
            Sfx.Play(Sound.Beam, 1f);
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                Me.Pulse(0.6f);
                float angle = from + spin * sweep * (t / seconds);
                for (int b = 0; b < count; b++)
                {
                    var dir = Quaternion.Euler(0f, angle + b * 180f, 0f) * Vector3.forward;
                    var mouth = Me.Center + dir * Me.Radius;
                    for (int i = 0; i < 4; i++)
                    {
                        float d = Random.Range(0.5f, reach);
                        var p = Ground + dir * d;
                        p.y = WorldLayout.Height(p.x, p.z) + 0.6f;
                        Fx.Particle(FxKind.Streak, p, dir * 6f, Random.value < 0.5f ? Palette.Sun : Palette.Gold, 0.6f, 0.15f);
                    }
                    var end = Ground + dir * reach;
                    end.y = WorldLayout.Height(end.x, end.z) + 0.2f;
                    if (Random.value < 0.5f) Fx.Particle(FxKind.Flame, end, Vector3.up * 2f, Palette.Sun, 0.7f, 0.4f);
                    if (Random.value < 0.3f) Fx.Flash(mouth, Palette.Sun, 1.6f, 0.1f);
                    for (int i = Combatant.All.Count - 1; i >= 0; i--)
                    {
                        var c = Combatant.All[i];
                        if (c.Team != Team.Player || !c.Targetable) continue;
                        var to = c.transform.position - Ground;
                        to.y = 0f;
                        float along = Vector3.Dot(to, dir);
                        if (along < 0f || along > reach || (to - dir * along).magnitude > width * 0.5f + c.Radius) continue;
                        if (tick.TryGetValue(c, out var next) && Time.time < next) continue;
                        tick[c] = Time.time + 0.4f;
                        c.TakeDamage(Power(0.55f), Element.Fire, Me);
                        Fx.Burst(c.Center, Palette.Sun, 8, 4f);
                    }
                }
                yield return null;
            }
        }

        protected override void Ambient(Vector3 ground, float radius, bool angry)
        {
            Fx.Particle(FxKind.Puff, Around(ground, radius) + Vector3.up * 0.2f, new Vector3(Random.Range(-1.5f, 1.5f), 0.3f, Random.Range(-1.5f, 1.5f)), Sand.Alpha(0.8f), Random.Range(0.5f, 0.9f), 1.2f);
            int sparks = angry ? 3 : 2;
            for (int i = 0; i < sparks; i++)
                Fx.Particle(FxKind.Crystal, Around(ground, radius) + Vector3.up * Random.Range(0.3f, 2.5f), Vector3.up * Random.Range(0.5f, 1.2f), Random.value < 0.5f ? Palette.Gold : Palette.Sun, Random.Range(0.1f, 0.18f), 1.4f);
            if (Random.value < 0.3f) Fx.Particle(FxKind.Streak, Me.Center + Vector3.up * Me.Radius * 1.5f + Random.insideUnitSphere, Random.onUnitSphere * 3f, Palette.Sun, 0.4f, 0.3f);
        }
    }
}
