using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using TinyWorld;
using UnityEngine;

namespace BasePlus
{
    /// 야생 달팽이와 보스가 싸움에서 벗어나도 체력을 한꺼번에 되찾지 않게 한다.
    /// 일반 달팽이는 깎인 채로 돌아가고, 보스는 더 멀리까지 싸우다가 쉬는 동안에만 서서히 회복한다.
    public class BossRules
    {
        // Built는 원래 게임에 박혀 있는 거리. 보스는 Chase까지 쫓아온다.
        const float Built = 24f, Chase = 45f, Sight = 22f;
        const float HealPerSecond = 0.015f;
        const float ArenaIn = 28f, ArenaOut = 48f, ArenaWalk = 19f;

        static readonly BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
        static readonly PropertyInfo Hp = typeof(Combatant).GetProperty("Hp", Hidden);
        static readonly FieldInfo SinceHit = typeof(Combatant).GetField("sinceHit", Hidden);
        static readonly FieldInfo Home = Field("home"), Target = Field("target"), HomeUntil = Field("homeUntil"), Alerted = Field("alerted");
        static readonly MethodInfo Withdraw = typeof(Boss).GetMethod("Withdraw", Hidden), Reset = typeof(Boss).GetMethod("ResetFight", Hidden);
        static readonly FieldInfo Spots = typeof(WildZone).GetField("spots", Hidden);

        static FieldInfo Field(string name) => typeof(Creature).GetField(name, Hidden);

        /// 지역이 잠들면 보스도 치워지므로, 그동안의 체력을 따로 기억한다.
        class Lair
        {
            public WildZone zone;
            public object spot;
            public Creature live;
            public float ratio = 1f, at;
            public bool scarred;
        }

        readonly Host host;
        readonly List<(Creature who, float hp, bool leaving)> hurt = new List<(Creature, float, bool)>();
        readonly List<(Creature who, Vector3 home, Vector3 moved)> pulled = new List<(Creature, Vector3, Vector3)>();
        readonly List<Lair> lairs = new List<Lair>();
        FieldInfo live, hpLeft;

        GameManager Game => host.Game;

        public BossRules(Host host)
        {
            this.host = host;
            foreach (var zone in WildZone.All)
                foreach (var spot in (IEnumerable)Spots.GetValue(zone))
                {
                    var type = spot.GetType();
                    live ??= type.GetField("live", Hidden);
                    hpLeft ??= type.GetField("hpLeft", Hidden);
                    if ((Rank)type.GetField("rank", Hidden).GetValue(spot) != Rank.Normal) lairs.Add(new Lair { zone = zone, spot = spot });
                }
            if (Game.boss != null) Game.boss.arenaRadius = ArenaIn;
        }

        // ---------- 원래 판정 앞 ----------
        public void Before()
        {
            hurt.Clear();
            foreach (var c in Combatant.All)
            {
                if (!(c is Creature wild) || wild.Team != Team.Wild || wild.IsDown) continue;
                if (wild.HpRatio < 1f) hurt.Add((wild, wild.Hp, Leaving(wild)));
                if (wild.Rank == Rank.Normal || wild.Covered) continue;
                // 10초 동안 안 맞으면 다 낫는 원래 규칙이 돌지 않게 한다.
                SinceHit.SetValue(wild, 0f);
                Notice(wild);
                Pull(wild);
            }
            Arena();
        }

        /// 보스는 원래(14)보다 먼 곳에서 알아챈다.
        void Notice(Creature boss)
        {
            if (!boss.IsGuardian || boss.IsAggressive || Leaving(boss)) return;
            var prey = Combatant.Nearest(boss.transform.position, Sight, c => c.Team == Team.Player);
            if (prey == null) return;
            Target.SetValue(boss, prey);
            Game.Dex.See(boss.Species);
            if ((bool)Alerted.GetValue(boss)) return;
            Alerted.SetValue(boss, true);
            Fx.WorldText(boss.transform.position + Vector3.up * (boss.Species.height * boss.transform.localScale.y + 0.9f), "!", Palette.Danger, 0.22f);
            Sfx.Play(Sound.Roar, 0.7f);
            Feel.Shake(0.2f);
        }

        /// 돌아가는 거리는 원래 게임에 고정돼 있어, 판정하는 동안만 제자리를 가까이 옮겨 둔다.
        void Pull(Creature boss)
        {
            if (!boss.IsAggressive) return;
            Vector3 at = boss.transform.position, home = (Vector3)Home.GetValue(boss);
            float away = Vector3.Distance(at, home);
            if (away <= Built || away > Chase) return;
            var moved = at + (home - at) * ((Built - 0.5f) / away);
            Home.SetValue(boss, moved);
            pulled.Add((boss, home, moved));
        }

        // ---------- 원래 판정 뒤 ----------
        public void After()
        {
            foreach (var (who, home, moved) in pulled)
                if (who != null && (Vector3)Home.GetValue(who) == moved) Home.SetValue(who, home);
            pulled.Clear();

            // 싸움을 그만두고 돌아가는 달팽이에게 채워진 체력을 되돌린다. 기술로 회복한 것은 그대로 둔다.
            foreach (var (who, hp, leaving) in hurt)
                if (who != null && who.isActiveAndEnabled && who.Hp > hp && (leaving || Leaving(who)))
                    Hp.SetValue(who, Mathf.Max(0f, hp - (who.MaxHp - who.Hp)));
            hurt.Clear();

            Rest(Time.deltaTime);
        }

        static bool Leaving(Creature c) => Time.time < (float)HomeUntil.GetValue(c);

        void Rest(float dt)
        {
            foreach (var lair in lairs)
            {
                var now = live.GetValue(lair.spot) as Creature;
                if (now != null)
                {
                    lair.live = now;
                    if (!now.IsAggressive && !now.Covered && !now.IsDown && now.HpRatio < 1f && !now.KeepsWounds) Heal(now, dt);
                    (lair.ratio, lair.at, lair.scarred) = (now.HpRatio, Time.time, now.KeepsWounds);
                    continue;
                }
                if (ReferenceEquals(lair.live, null)) continue;
                // 지역이 잠들어 사라진 보스만 기억한다. 이기거나 잡았으면 다음에는 멀쩡한 보스가 나온다.
                if (!Far(lair.zone)) { lair.live = null; continue; }
                hpLeft.SetValue(lair.spot, Mathf.Min(1f, lair.ratio + (lair.scarred ? 0f : Time.time - lair.at) * HealPerSecond));
            }
        }

        static readonly FieldInfo Awake = typeof(WildZone).GetField("awake", Hidden);
        static bool Far(WildZone zone) => !(bool)Awake.GetValue(zone);

        static void Heal(Combatant who, float dt) => Hp.SetValue(who, Mathf.Min(who.MaxHp, who.Hp + who.MaxHp * HealPerSecond * dt));

        // ---------- 거대 군소 ----------
        /// 한 번 싸우기 시작하면 소라산 비탈까지 싸움터로 친다. 벗어나면 물러나 쉬고, 다 나으면 처음 보호막부터 다시 시작한다.
        void Arena()
        {
            var boss = Game.boss;
            if (boss == null || !boss.isActiveAndEnabled) return;
            SinceHit.SetValue(boss, 0f);
            if (boss.Engaged)
            {
                boss.arenaRadius = ArenaOut;
                var centre = boss.arenaCenter.position;
                bool inside = !Game.VivariumOpen && Vector3.Distance(Game.player.transform.position, centre) < ArenaOut;
                if (!inside)
                {
                    boss.arenaRadius = ArenaIn;
                    Withdraw.Invoke(boss, null);
                    return;
                }
                // 멀리 있는 상대를 쫓다가 산 아래로 떨어지지 않게 한다.
                var away = Vector3.ProjectOnPlane(boss.transform.position - centre, Vector3.up);
                if (away.magnitude <= ArenaWalk) return;
                var edge = centre + away.normalized * ArenaWalk;
                boss.Teleport(new Vector3(edge.x, boss.transform.position.y, edge.z));
                return;
            }
            boss.arenaRadius = ArenaIn;
            if (boss.HpRatio >= 1f && boss.ShieldRatio >= 1f || boss.MaxHp <= 0f) return;
            if (boss.HpRatio < 1f) Heal(boss, Time.deltaTime);
            else Reset.Invoke(boss, null);
        }
    }
}
