using System.Collections;
using UnityEngine;

namespace TinyWorld
{
    /// 물 수호신 거북팽이 (거울 바다 궁전, 레벨 42).
    /// 1. 물방울 세 갈래: 줄이 번쩍인 뒤 세 갈래(화나면 다섯 갈래) 물탄을 세 번 쏜다.
    /// 2. 물기둥: 플레이어를 따라 원이 차례로 깔리고 물기둥이 솟는다.
    /// 3. (화났을 때) 회복 주문: 물 구슬을 모으는 2.5초 안에 체력 8%만큼 때리면 끊기고 3초 기절한다. 못 끊으면 15% 회복.
    public class WaterGuardian : BossBrain
    {
        const float BreakRatio = 0.08f;

        static readonly Color Foam = new Color(0.86f, 0.96f, 1f);

        bool channeling;
        float taken;

        protected override int Patterns => 2;
        protected override Color Tone => Palette.Water;

        protected override IEnumerator Pattern(int index)
        {
            switch (index)
            {
                case 0: return Volleys();
                case 1: return Geysers();
                default: return Heal();
            }
        }

        IEnumerator Volleys()
        {
            int ways = Angry ? 5 : 3;
            for (int round = 0; round < 3; round++)
            {
                var aim = FoeAt - Ground;
                aim.y = 0f;
                aim.Normalize();
                Me.TurnTo(FoeAt);
                for (int w = 0; w < ways; w++)
                    Fx.WarnLine(Ground, Quaternion.Euler(0f, (w - (ways - 1) * 0.5f) * 15f, 0f) * aim, 14f, 0.8f, Tempo(0.5f), Palette.Danger);
                yield return Charge(0.5f);
                Me.Pulse(1.6f);
                var mouth = Me.Center + aim * Me.Radius;
                for (int w = 0; w < ways; w++)
                {
                    var dir = Quaternion.Euler(0f, (w - (ways - 1) * 0.5f) * 15f, 0f) * aim;
                    Projectile.Launch(Me, mouth, dir, 16f, Power(0.7f), Element.Water);
                }
                for (int i = 0; i < 14; i++)
                    Fx.Particle(FxKind.Drop, mouth, (aim * 6f + Random.insideUnitSphere * 3f + Vector3.up * 2f), Random.value < 0.5f ? Palette.Water : Foam, Random.Range(0.15f, 0.3f), 0.6f);
                Fx.Ring(mouth, Foam, 1.6f, 0.3f);
                Sfx.Play(Sound.Water, 0.8f);
                yield return new WaitForSeconds(Tempo(0.35f));
            }
        }

        IEnumerator Geysers()
        {
            int count = Angry ? 5 : 3;
            for (int i = 0; i < count; i++)
            {
                var at = FoeAt;
                at.y = WorldLayout.Height(at.x, at.z);
                StartCoroutine(Geyser(at, Tempo(0.9f)));
                Sfx.Play(Sound.Warning, 0.5f, 0.1f, 1.2f);
                yield return new WaitForSeconds(Tempo(0.55f));
            }
            yield return new WaitForSeconds(Tempo(1f));
        }

        IEnumerator Geyser(Vector3 at, float warn)
        {
            const float radius = 2.8f;
            Fx.Warn(at, radius, warn, Palette.Danger);
            for (float t = 0f; t < warn; t += Time.deltaTime)
            {
                if (Random.value < 30f * Time.deltaTime)
                    Fx.Particle(FxKind.Blob, Around(at, radius * 0.8f), Vector3.up * Random.Range(1f, 2.5f), Foam, Random.Range(0.15f, 0.3f), 0.4f);
                yield return null;
            }
            Sfx.Play(Sound.Water, 1f, 0.1f, 0.8f);
            Fx.Skill(Element.Water, at, radius);
            Fx.Ring(at, Foam, radius * 1.5f, 0.4f);
            for (int i = 0; i < 36; i++)
            {
                var v = Random.insideUnitCircle * 2.5f;
                Fx.Particle(FxKind.Drop, at + new Vector3(v.x, 0.3f, v.y) * 0.5f, new Vector3(v.x, Random.Range(10f, 18f), v.y), Random.value < 0.6f ? Palette.Water : Foam, Random.Range(0.2f, 0.45f), 1.2f);
            }
            for (int i = 0; i < 6; i++) Fx.Particle(FxKind.Cloud, at + Vector3.up * (i * 1.2f), Vector3.up * 3f, Foam.Alpha(0.7f), 1.4f, 0.6f);
            Feel.Shake(0.3f, at);
            for (int i = Combatant.All.Count - 1; i >= 0; i--)
            {
                var c = Combatant.All[i];
                if (c.Team != Team.Player || !c.Targetable) continue;
                var to = c.transform.position - at;
                to.y = 0f;
                if (to.magnitude > radius + c.Radius) continue;
                c.TakeDamage(Power(1.1f), Element.Water, Me);
                c.Push(to.sqrMagnitude > 0.01f ? to : Random.insideUnitSphere, 7f);
                c.Slow(1.2f);
            }
        }

        IEnumerator Heal()
        {
            channeling = true;
            taken = 0f;
            float seconds = 2.5f;
            Fx.Warn(Ground, Me.Radius + 2f, seconds, Palette.Heal);
            Fx.WorldText(Me.Center + Vector3.up * (Me.Radius + 1.2f), "회복 주문! 끊어라", Palette.Heal, 0.2f);
            Sfx.Play(Sound.Summon, 0.9f);
            var orb = Me.Center + Vector3.up * (Me.Radius + 1.5f);
            bool broken = false;
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                Me.Pulse(0.5f + t / seconds);
                for (int i = 0; i < 3; i++)
                {
                    var from = orb + Random.onUnitSphere * Random.Range(4f, 7f);
                    Fx.Particle(FxKind.Drop, from, (orb - from) * 1.6f, Random.value < 0.5f ? Palette.Water : Palette.Heal, 0.25f, 0.6f);
                }
                Fx.Particle(FxKind.Blob, orb, Vector3.zero, Palette.Water, 1f + t / seconds * 1.5f, 0.08f);
                if (taken >= Me.MaxHp * BreakRatio) { broken = true; break; }
                yield return null;
            }
            channeling = false;
            if (broken)
            {
                Fx.Burst(orb, Foam, 40, 9f);
                Fx.Ring(Ground, Palette.Water, Me.Radius * 3f, 0.5f);
                Fx.WorldText(orb, "회복 끊김!", Palette.Gold, 0.24f);
                Sfx.Play(Sound.ShieldBreak);
                Feel.Shake(0.5f, Ground);
                Me.Stun(3f);
                for (float t = 0f; t < 3f; t += 0.5f)
                {
                    Fx.Dizzy(Me.Center + Vector3.up * Me.Radius, Me.Radius * 0.8f);
                    yield return new WaitForSeconds(0.5f);
                }
                yield break;
            }
            Me.HealBy(0.15f);
            Fx.Flash(orb, Palette.Heal, 4f, 0.4f);
            Fx.Burst(Me.Center, Palette.Heal, 30, 5f);
            Fx.Ring(Ground, Palette.Heal, Me.Radius * 3f, 0.6f);
            Sfx.Play(Sound.LevelUp, 0.8f);
        }

        public override float Guard(float amount, Combatant source)
        {
            if (channeling) taken += amount;
            return amount;
        }

        protected override void Ambient(Vector3 ground, float radius, bool angry)
        {
            int bubbles = angry ? 4 : 2;
            for (int i = 0; i < bubbles; i++)
                Fx.Particle(FxKind.Blob, Around(ground, radius) + Vector3.up * Random.Range(0.1f, 1f), new Vector3(Random.Range(-0.3f, 0.3f), Random.Range(0.8f, 1.8f), Random.Range(-0.3f, 0.3f)), Foam.Alpha(0.8f), Random.Range(0.12f, 0.3f), 2f);
            if (Random.value < 0.5f) Fx.Particle(FxKind.Drop, Me.Center + Random.insideUnitSphere * Me.Radius + Vector3.up * Me.Radius, Vector3.down * 2f, Palette.Water, 0.15f, 0.8f);
            if (Random.value < 0.08f) Fx.Ring(Around(ground, radius * 0.7f), Foam.Alpha(0.6f), 1.2f, 0.8f);
            if (channeling) Fx.Particle(FxKind.Streak, Around(ground, radius), Vector3.up * 5f, Palette.Heal, 0.4f, 0.4f);
        }
    }
}
