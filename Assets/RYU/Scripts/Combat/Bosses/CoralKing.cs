using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace TinyWorld
{
    /// 산호 군도 우두머리 산호 왕달팽이 (레벨 32). 모델은 LMY 폴더의 SanHooKing.
    /// 1. 껍데기 구르기: 플레이어 쪽으로 줄이 깔린 뒤 산호 껍데기째 굴러 돌진한다. 지나간 자리에 산호 가시가 솟는다.
    /// 2. 산호 껍데기 닫기: 3초 동안 받는 피해를 30%로 줄이고 절반을 때린 쪽에 되돌려 준다. 몸 둘레로 산호 가시가 솟는다.
    /// 3. (화났을 때) 세 번 구르기: 매번 다시 겨눠서 세 번 돌진한다.
    public class CoralKing : BossBrain
    {
        const float CloseSeconds = 3f;

        static readonly Color Coral = new Color(1f, 0.55f, 0.6f);
        static readonly Color Pearl = new Color(1f, 0.93f, 0.88f);

        float closedUntil;
        bool Closed => Time.time < closedUntil;

        protected override void Halted() => closedUntil = 0f;
        protected override int Patterns => 2;
        protected override Color Tone => Coral;

        protected override IEnumerator Pattern(int index)
        {
            switch (index)
            {
                case 0: return Roll(1);
                case 1: return Close();
                default: return Roll(3);
            }
        }

        IEnumerator Roll(int times)
        {
            for (int n = 0; n < times; n++)
            {
                var way = FoeIn(n == 0 ? 1.4f : 1.1f) - Ground;
                way.y = 0f;
                float length = Mathf.Clamp(way.magnitude + 6f, 10f, 20f);
                way.Normalize();
                Me.TurnTo(FoeAt);
                Fx.WarnLine(Ground, way, length, Me.Radius * 2f + 0.6f, Tempo(n == 0 ? 0.9f : 0.6f), Palette.Danger);
                Sfx.Play(Sound.Warning, 0.6f);
                yield return Charge(n == 0 ? 0.9f : 0.6f);
                yield return Dash(way, length);
                drive = Vector3.zero;
                aimless = false;
                yield return new WaitForSeconds(Tempo(0.35f));
            }
        }

        IEnumerator Dash(Vector3 way, float length)
        {
            const float speed = 22f;
            var hit = new HashSet<Combatant>();
            aimless = true;
            Sfx.Play(Sound.Dodge, 1f, 0.1f, 0.7f);
            float travelled = 0f, mark = 0f;
            var last = Ground;
            var trail = new List<Vector3>();
            while (travelled < length)
            {
                drive = way * speed;
                Me.Pulse(0.8f);
                yield return null;
                var now = Ground;
                float step = (now - last).magnitude;
                travelled += Mathf.Max(step, speed * Time.deltaTime * 0.3f);
                last = now;
                if (travelled - mark >= 2f) { mark = travelled; trail.Add(now); }
                Fx.Particle(FxKind.Puff, now + Random.insideUnitSphere * Me.Radius * 0.5f, -way * 2f + Vector3.up, Palette.Path, Random.Range(0.6f, 1f), 0.6f);
                Fx.Particle(FxKind.Chip, now + Vector3.up * 0.3f, (-way + Random.insideUnitSphere) * 5f + Vector3.up * 3f, Random.value < 0.5f ? Coral : Pearl, Random.Range(0.15f, 0.3f), 0.7f);
                if (Random.value < 0.4f) Fx.Particle(FxKind.Swoosh, Me.Center, -way * 3f, Pearl.Alpha(0.7f), Me.Radius * 1.4f, 0.25f);
                for (int i = Combatant.All.Count - 1; i >= 0; i--)
                {
                    var c = Combatant.All[i];
                    if (c.Team != Team.Player || !c.Targetable || hit.Contains(c)) continue;
                    var to = c.transform.position - now;
                    to.y = 0f;
                    if (to.magnitude > Me.Radius + c.Radius + 0.4f) continue;
                    hit.Add(c);
                    c.TakeDamage(Power(1.3f), Element.Water, Me);
                    var side = Vector3.Cross(Vector3.up, way);
                    c.Push(Vector3.Dot(side, to) >= 0f ? side + way : -side + way, 10f);
                    Fx.Flash(c.Center, Pearl, 2f);
                    Fx.Burst(c.Center, Coral, 14, 6f);
                    Feel.Shake(0.3f, now);
                }
            }
            drive = Vector3.zero;
            Fx.Ring(Ground, Coral, Me.Radius * 2.5f, 0.35f);
            Fx.Dust(Ground, 10);
            StartCoroutine(Spikes(trail));
        }

        /// 지나간 자리에 0.6초 뒤 산호 가시가 솟는다. 구르기를 피한 뒤 바로 그 줄로 들어가면 맞는다.
        IEnumerator Spikes(List<Vector3> points)
        {
            foreach (var p in points) Fx.Circle(p, Palette.Danger.Alpha(0.9f), 1.2f, 0.6f);
            yield return new WaitForSeconds(0.6f);
            var hit = new HashSet<Combatant>();
            Sfx.Play(Sound.Earth, 0.6f, 0.1f, 1.3f);
            foreach (var p in points)
            {
                for (int i = 0; i < 3; i++)
                    Fx.Particle(FxKind.Crystal, p + Random.insideUnitSphere * 0.5f, Vector3.up * 0.5f, Random.value < 0.6f ? Coral : Pearl, Random.Range(0.8f, 1.4f), 0.8f);
                Fx.Particle(FxKind.Blob, p, Vector3.up * 3f, Pearl.Alpha(0.7f), 0.3f, 0.5f);
                for (int i = Combatant.All.Count - 1; i >= 0; i--)
                {
                    var c = Combatant.All[i];
                    if (c.Team != Team.Player || !c.Targetable || hit.Contains(c)) continue;
                    var to = c.transform.position - p;
                    to.y = 0f;
                    if (to.magnitude > 1.2f + c.Radius) continue;
                    hit.Add(c);
                    c.TakeDamage(Power(0.5f), Element.Water, Me);
                }
                yield return new WaitForSeconds(0.03f);
            }
        }

        IEnumerator Close()
        {
            Fx.WorldText(Me.Center + Vector3.up * (Me.Radius + 1.2f), "산호 반사! 때리지 마", Pearl, 0.2f);
            Fx.Warn(Ground, Me.Radius + 1.5f, Tempo(0.5f), Palette.Danger);
            yield return Charge(0.5f);
            closedUntil = Time.time + CloseSeconds;
            Sfx.Play(Sound.ShieldBlock, 1f, 0f, 0.8f);
            Fx.Ring(Ground, Pearl, Me.Radius * 2.5f, 0.5f);
            float next = 0.4f;
            for (float t = 0f; t < CloseSeconds; t += Time.deltaTime)
            {
                if (t >= next)
                {
                    next += 1f;
                    float reach = Me.Radius + 2.2f;
                    for (int i = 0; i < 10; i++)
                    {
                        float a = (i + t) / 10f * Mathf.PI * 2f;
                        var p = Ground + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * reach;
                        Fx.Particle(FxKind.Crystal, p, Vector3.up, i % 2 == 0 ? Coral : Pearl, 1.1f, 0.6f);
                    }
                    Fx.Ring(Ground, Coral, reach, 0.3f);
                    Combatant.DamageArea(Ground, reach, Power(0.4f), Element.Water, Team.Player, Me);
                }
                Me.Pulse(0.3f);
                if (Random.value < 20f * Time.deltaTime)
                {
                    var p = Me.Center + Random.onUnitSphere * (Me.Radius + 0.4f);
                    Fx.Particle(FxKind.Crystal, p, (p - Me.Center).normalized * 0.6f, Random.value < 0.5f ? Coral : Pearl, Random.Range(0.25f, 0.45f), 0.4f);
                }
                yield return null;
            }
            closedUntil = 0f;
            Fx.Burst(Me.Center, Coral, 24, 6f);
            Sfx.Play(Sound.ShieldBreak, 0.6f);
        }

        public override float Guard(float amount, Combatant source)
        {
            if (!Closed) return amount;
            Fx.Ring(Me.Center, Pearl, Me.Radius * 2f, 0.25f);
            Sfx.Play(Sound.ShieldBlock, 0.5f);
            if (source != null && source != Me && source.Targetable && source.Team == Team.Player)
            {
                source.TakeDamage(amount * 0.5f, Element.Water, Me);
                for (int i = 0; i < 6; i++)
                {
                    var dir = (source.Center - Me.Center).normalized;
                    Fx.Particle(FxKind.Streak, Me.Center + dir * Me.Radius, dir * 18f + Random.insideUnitSphere * 2f, Pearl, 0.4f, 0.25f);
                }
                Fx.WorldText(source.Center + Vector3.up, "반사!", Coral, 0.16f);
            }
            return amount * 0.3f;
        }

        protected override void Ambient(Vector3 ground, float radius, bool angry)
        {
            Fx.Particle(FxKind.Chip, Around(ground, radius) + Vector3.up * Random.Range(1f, 3f), new Vector3(Random.Range(-0.4f, 0.4f), -0.6f, Random.Range(-0.4f, 0.4f)), Random.value < 0.5f ? Coral : Pearl, Random.Range(0.12f, 0.22f), 1.8f);
            if (Random.value < 0.5f) Fx.Particle(FxKind.Blob, Around(ground, radius) + Vector3.up * 0.3f, Vector3.up * Random.Range(0.8f, 1.5f), Pearl.Alpha(0.7f), Random.Range(0.12f, 0.25f), 1.6f);
            if (angry && Random.value < 0.5f) Fx.Particle(FxKind.Crystal, Around(ground, radius * 0.7f), Vector3.up * 1.5f, Coral, 0.3f, 0.8f);
            if (Closed) Fx.Particle(FxKind.Streak, Around(ground, radius), Vector3.up * 4f, Pearl, 0.35f, 0.3f);
        }
    }
}
