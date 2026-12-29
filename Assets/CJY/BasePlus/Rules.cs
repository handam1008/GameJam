using System.Collections.Generic;
using System.Reflection;
using TinyWorld;
using UnityEngine;

namespace BasePlus
{
    /// 원래 게임의 판정(0) 앞뒤에 붙어 규칙만 바꾼다. 탄 달팽이가 지형 피해를 대신 받고, 보스와 야생 달팽이가 더 일찍 포기한다.
    public class Rules
    {
        const float ArenaRatio = 0.8f;
        // 야생 달팽이가 제자리에서 이만큼 벗어나면 쫓기를 그만둔다. FixedLeash는 원래 게임에 박혀 있는 거리
        const float FixedLeash = 24f, Leash = 12f, Care = 24f;
        const float Tick = 0.35f;

        static readonly BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
        static readonly PropertyInfo Hp = typeof(Combatant).GetProperty("Hp", Hidden);
        static readonly MethodInfo Down = typeof(Creature).GetMethod("OnDown", Hidden);
        static readonly FieldInfo Home = typeof(Creature).GetField("home", Hidden), Wander = typeof(Creature).GetField("wanderPoint", Hidden);

        readonly Host host;
        readonly float heat, poison, lava, drown;
        readonly List<(Creature who, Vector3 home, Vector3 moved)> strayed = new List<(Creature, Vector3, Vector3)>();
        Creature mount;
        float breath = 1f, air = 1f, pending, tickLeft;
        string status = "";
        bool warned;

        /// 원래 게임이 정한 초당 용암 피해
        public float Lava => lava;

        GameManager Game => host.Game;
        Hazards Hazards => Game.Hazards;

        public Rules(Host host)
        {
            this.host = host;
            (heat, poison, lava, drown) = (Hazards.heatPerSecond, Hazards.poisonPerSecond, Hazards.lavaPerSecond, Hazards.drownPerSecond);
            // 들어설 때와 벗어날 때가 같은 거리여야 경계에서 싸움이 켜졌다 꺼졌다 하지 않는다.
            if (Game.boss != null) Game.boss.arenaRadius *= ArenaRatio;
        }

        static bool Breathes(Creature c) => SnailTypes.Of(c.Species) != SnailType.Water;

        public void Before()
        {
            var ridden = Game.player.Mount;
            if (ridden != mount)
            {
                mount = ridden;
                breath = Hazards.Air;
                pending = 0f;
                warned = false;
            }
            bool carried = mount != null, passing = host.Tempers.Lapping;
            Hazards.heatPerSecond = carried ? 0f : heat;
            Hazards.poisonPerSecond = carried ? 0f : poison;
            Hazards.lavaPerSecond = carried ? 0f : lava;
            // 물 달팽이는 숨이 막히지 않으니, 깊이 잠수했을 때 막히는 것은 플레이어의 숨이다.
            Hazards.drownPerSecond = passing || carried && Breathes(mount) ? 0f : drown;
            PullLeash();
        }

        public void After()
        {
            LetLeash();
            status = "";
            if (!Game.CanControl || host.Tempers.Lapping) return;
            float airNow = Hazards.Air;
            bool venting = Game.player.Submerged && airNow > air;
            air = airNow;
            if (mount == null || !mount.isActiveAndEnabled || mount.IsDown) return;

            // 용암 웅덩이도 물 높이보다 낮아 헤엄치는 것으로 친다.
            var at = Game.player.transform.position;
            bool under = Breathes(mount) && Game.player.Swimming && !venting && WorldLayout.SurfaceAt(at.x, at.z) != Surface.Lava;
            if (under) breath = Mathf.Max(0f, breath - Time.deltaTime / Hazards.airSeconds);
            else breath = Mathf.Min(1f, breath + Time.deltaTime / Hazards.airRefillSeconds);
            if (under && !warned)
            {
                warned = true;
                GameUI.Instance.Toast("물 달팽이가 아니라서 물속에서 숨이 찹니다");
            }

            string danger = Hazards.Status;
            if (under && breath <= 0f) Hurt(drown, 0f, Element.Water, "달팽이 숨이 막힘");
            else if (danger == "용암") Hurt(lava, 0f, Element.Fire, null);
            else if (danger == "열기") Hurt(heat, Hazards.floor, Element.Fire, null);
            else if (danger == "독웅덩이") Hurt(poison, Hazards.floor, Element.Earth, null);
        }

        void Hurt(float perSecond, float floor, Element element, string label)
        {
            if (label != null) status = label;
            float least = mount.MaxHp * floor;
            float hp = mount.Hp <= least ? mount.Hp : Mathf.Max(least, mount.Hp - perSecond * Time.deltaTime);
            pending += mount.Hp - hp;
            Hp.SetValue(mount, hp);
            mount.Instance.HpRatio = mount.HpRatio;
            if (mount.IsDown)
            {
                Down.Invoke(mount, null);
                return;
            }
            if ((tickLeft -= Time.deltaTime) > 0f || pending < 1f) return;
            tickLeft = Tick;
            Fx.DamageText(mount.Center, pending, 1f);
            pending = 0f;
            if (floor > 0f) return;
            Fx.Burst(mount.Center, ElementChart.Color(element), 8, 4f);
            Sfx.Play(Sound.Hit, 0.5f);
        }

        /// 원래 화면이 숨 막대를 그린 뒤에, 탄 달팽이의 숨이 더 적으면 그것으로 바꿔 그린다.
        public void Late()
        {
            if (!Game.ShowHud) return;
            var ui = host.Ui;
            if (status != "") ui.danger.text = status;
            if (mount == null || breath >= Hazards.Air) return;
            ui.airBar.gameObject.SetActive(true);
            ui.airBar.Set(breath);
            ui.airBar.fill.color = breath < 0.35f ? Palette.Danger : Palette.Cream;
        }

        // ---------- 쫓기를 그만두는 거리 ----------
        /// 포기하는 거리는 원래 게임에 고정돼 있어, 너무 멀리 나온 달팽이만 판정하는 동안 제자리를 그 거리 밖에 둔다.
        void PullLeash()
        {
            LetLeash();
            var player = Game.player.transform.position;
            foreach (var c in Combatant.All)
            {
                if (!(c is Creature wild) || wild.Team != Team.Wild || Tempers.Runs(wild)) continue;
                var at = wild.transform.position;
                if (!wild.IsAggressive && (at - player).sqrMagnitude > Care * Care) continue;
                var home = (Vector3)Home.GetValue(wild);
                float away = Vector3.Distance(at, home);
                if (away <= Leash || away > FixedLeash) continue;
                var moved = at + (home - at) * ((FixedLeash + 0.1f) / away);
                Home.SetValue(wild, moved);
                strayed.Add((wild, home, moved));
            }
        }

        void LetLeash()
        {
            foreach (var (who, home, moved) in strayed)
            {
                // 그 사이 사라졌다가 다른 자리에 새로 나온 달팽이는 건드리지 않는다.
                if (who == null || (Vector3)Home.GetValue(who) != moved) continue;
                Home.SetValue(who, home);
                Wander.SetValue(who, home);
            }
            strayed.Clear();
        }
    }

    [DefaultExecutionOrder(-2)]
    public class RulesBefore : MonoBehaviour
    {
        public Host host;
        void Update() => host.BeforeGame();
    }

    [DefaultExecutionOrder(2)]
    public class RulesAfter : MonoBehaviour
    {
        public Host host;
        void Update() => host.AfterGame();
    }
}
