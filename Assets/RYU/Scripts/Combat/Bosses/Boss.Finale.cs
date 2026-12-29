using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace TinyWorld
{
    /// 거대 군소 마지막 판. 두 번째 보호막(땅)이 올라오면 지금까지 만난 수호신들의 기술을 빌려 쓴다.
    /// 원래 기술(물탄, 물탄 고리, 내려찍기) 사이사이에 회오리 / 운석 비 / 화석 가시가 끼어든다.
    /// 둘레에는 늘 네 속성 구슬이 돌고, 마지막 판에서는 더 크고 화려해진다.
    public partial class Boss
    {
        const float TornadoDps = 45f, MeteorDamage = 140f, SpikeDamage = 150f;
        const int AuraRange = 70;

        static readonly Element[] Borrowed = { Element.Wind, Element.Fire, Element.Earth };

        float auraLeft;

        bool Finale => Engaged && shieldIndex >= 1;

        /// 빌린 기술 하나를 시작하고, 다음 공격까지 더 기다릴 시간을 돌려준다.
        float FinaleMove(Combatant target, int turn)
        {
            raise = 0.8f;
            var element = Borrowed[turn % Borrowed.Length];
            Fx.WorldText(Center + Vector3.up * 4f, element == Element.Wind ? "바람 수호신의 힘!" : element == Element.Fire ? "불 수호신의 힘!" : "땅 수호신의 힘!", ElementChart.Color(element), 0.3f);
            Fx.Burst(Center + Vector3.up * 2f, ElementChart.Color(element), 50, 10f);
            Sfx.Play(Sound.Roar, 0.8f, 0f, 1.2f);
            switch (element)
            {
                case Element.Wind: StartCoroutine(Tornadoes(target)); return 3f;
                case Element.Fire: StartCoroutine(Meteors(target)); return 3.2f;
                default: StartCoroutine(Spikes(target)); return 2.4f;
            }
        }

        IEnumerator Tornadoes(Combatant target)
        {
            var aim = target.transform.position - transform.position;
            aim.y = 0f;
            aim.Normalize();
            for (int i = -1; i <= 1; i++) Fx.WarnLine(transform.position, Quaternion.Euler(0f, i * 30f, 0f) * aim, 18f, 3f, 1f, Palette.Wind);
            Sfx.Play(Sound.Warning);
            yield return new WaitForSeconds(1f);
            Sfx.Play(Sound.Wind, 1f, 0f, 0.7f);
            for (int i = -1; i <= 1; i++)
            {
                var dir = Quaternion.Euler(0f, i * 30f, 0f) * aim;
                var storm = BossHazard.Open(this, transform.position + dir * 4f, 2.6f, 6f, TornadoDps, Element.Wind);
                storm.velocity = dir * 6f;
                storm.follow = target;
                storm.speed = 5.5f;
                storm.followTurn = 1f;
                storm.pull = 4f;
                storm.paint = (c, r) =>
                {
                    for (int k = 0; k < 3; k++)
                    {
                        float a = Time.time * 9f + k * 2.1f, h = Random.Range(0f, 5f);
                        var p = c + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * r * (0.35f + h / 8f) + Vector3.up * h;
                        Fx.Particle(k == 0 ? FxKind.Leaf : FxKind.Streak, p, new Vector3(-Mathf.Sin(a), 0.8f, Mathf.Cos(a)) * 7f, k == 0 ? Palette.Leaf : Palette.Wind, Random.Range(0.3f, 0.6f), 0.35f);
                    }
                    if (Random.value < 0.5f) Fx.Particle(FxKind.Puff, c, Vector3.up * 2f, Palette.Cream, 1f, 0.5f);
                };
            }
        }

        IEnumerator Meteors(Combatant target)
        {
            for (int i = 0; i < 10; i++)
            {
                var at = target.transform.position + (i == 0 ? Vector3.zero : new Vector3(Random.Range(-8f, 8f), 0f, Random.Range(-8f, 8f)));
                at.y = arenaCenter.position.y + 0.05f;
                StartCoroutine(Meteor(at));
                yield return new WaitForSeconds(0.18f);
            }
        }

        IEnumerator Meteor(Vector3 at)
        {
            const float radius = 3f, warn = 1.2f;
            Fx.Shadow(at, radius, warn);
            Fx.Circle(at, Palette.Fire.Alpha(0.35f), radius, warn);
            yield return new WaitForSeconds(warn - 0.45f);
            var sky = at + new Vector3(Random.Range(-5f, 5f), 25f, Random.Range(-5f, 5f));
            for (float t = 0f; t < 0.45f; t += Time.deltaTime)
            {
                var p = Vector3.Lerp(sky, at, t / 0.45f);
                Fx.Particle(FxKind.Flame, p, Vector3.up * 2f, Palette.Fire, 1.6f, 0.35f);
                Fx.Particle(FxKind.Puff, p, Vector3.up, Palette.Ink.Alpha(0.6f), 1f, 0.7f);
                yield return null;
            }
            Fx.Skill(Element.Fire, at, radius);
            Fx.Flash(at + Vector3.up * 0.5f, Palette.Sun, radius * 2.4f);
            Fx.Ring(at, Palette.Fire, radius * 1.7f, 0.45f);
            Fx.Burst(at + Vector3.up * 0.3f, Palette.Fire, 18, 7f);
            Sfx.Play(Sound.Fire, 0.7f);
            Feel.Shake(0.35f);
            DamageArea(at, radius, MeteorDamage, Element.Fire, Team.Player, this);
        }

        IEnumerator Spikes(Combatant target)
        {
            const float length = 22f, width = 3f;
            var from = transform.position;
            var aim = target.transform.position - from;
            aim.y = 0f;
            aim.Normalize();
            var ways = new List<Vector3>();
            for (int i = -1; i <= 1; i++) ways.Add(Quaternion.Euler(0f, i * 24f, 0f) * aim);
            foreach (var w in ways) Fx.WarnLine(from, w, length, width, 0.9f, Palette.Earth);
            Sfx.Play(Sound.Warning);
            yield return new WaitForSeconds(0.9f);
            Sfx.Play(Sound.Earth);
            var hit = new HashSet<Combatant>();
            for (float d = 3f; d <= length; d += 1.6f)
            {
                foreach (var w in ways)
                {
                    var at = from + w * d;
                    at.y = arenaCenter.position.y + 0.05f;
                    for (int k = 0; k < 3; k++)
                        Fx.Particle(FxKind.Crystal, at + Random.insideUnitSphere * 0.6f, Vector3.zero, Color.Lerp(Palette.Earth, Palette.Cream, Random.value * 0.4f), Random.Range(1.8f, 3f), 0.9f);
                    Fx.Dust(at, 3);
                    for (int i = All.Count - 1; i >= 0; i--)
                    {
                        var c = All[i];
                        if (c.Team != Team.Player || !c.Targetable) continue;
                        var to = c.transform.position - at;
                        to.y = 0f;
                        if (to.magnitude <= width * 0.6f + c.Radius && hit.Add(c)) c.TakeDamage(SpikeDamage, Element.Earth, this);
                    }
                }
                Feel.Shake(0.15f);
                yield return new WaitForSeconds(0.04f);
            }
        }

        /// 보스 둘레에 늘 도는 네 속성 구슬과 떨어지는 빛가루
        void Aura()
        {
            if ((auraLeft -= Time.deltaTime) > 0f) return;
            auraLeft = 0.1f;
            var player = GameManager.Instance != null ? GameManager.Instance.player : null;
            if (player == null || (player.transform.position - transform.position).sqrMagnitude > AuraRange * AuraRange) return;
            float radius = Body.radius * transform.localScale.x * 1.6f + 2f;
            var ground = transform.position;
            int orbs = Finale ? 4 : 2;
            for (int i = 0; i < orbs; i++)
            {
                float a = Time.time * 1.3f + i * Mathf.PI * 2f / orbs;
                var e = i % 4 == 0 ? Element.Water : i % 4 == 1 ? Element.Fire : i % 4 == 2 ? Element.Wind : Element.Earth;
                var p = ground + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * radius + Vector3.up * (3f + Mathf.Sin(Time.time * 2f + i));
                Fx.Particle(FxKind.Blob, p, Vector3.zero, ElementChart.Color(e), Finale ? 1.1f : 0.7f, 0.15f);
                Fx.Particle(FxKind.Streak, p, Vector3.up * 1.5f, ElementChart.Color(e).Bright(1.4f), 0.4f, 0.4f);
            }
            var top = ground + new Vector3(Random.Range(-radius, radius), 8f + Random.value * 3f, Random.Range(-radius, radius));
            Fx.Particle(FxKind.Crystal, top, Vector3.down * 2.5f, Random.value < 0.5f ? Palette.Magic : Palette.Gold, Random.Range(0.15f, 0.3f), 3f);
            if (Engaged && Random.value < 0.5f)
                Fx.Particle(FxKind.Drop, ground + Random.insideUnitSphere * radius + Vector3.up, Vector3.up * 2f, ElementChart.Color(Element), 0.25f, 1f);
            if (Finale && Random.value < 0.3f)
                Fx.Particle(FxKind.Flame, ground + new Vector3(Random.Range(-radius, radius), 0.2f, Random.Range(-radius, radius)), Vector3.up * 3f, Palette.Fire, 0.5f, 0.8f);
        }
    }
}
