using System.Reflection;
using TinyWorld;
using UnityEngine;

namespace BasePlus
{
    /// 원래 게임의 판정(0) 앞뒤에 붙어 규칙만 바꾼다. 탄 달팽이가 지형 피해를 대신 받고, 보스가 더 일찍 포기한다.
    public class Rules
    {
        const float ArenaRatio = 0.8f, GuardianLeash = 24f;
        const float Tick = 0.35f;

        static readonly BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
        static readonly PropertyInfo Hp = typeof(Combatant).GetProperty("Hp", Hidden);
        static readonly MethodInfo Down = typeof(Creature).GetMethod("OnDown", Hidden);
        static readonly FieldInfo Home = typeof(Creature).GetField("home", Hidden), Wander = typeof(Creature).GetField("wanderPoint", Hidden);

        readonly Host host;
        readonly float heat, poison, lava, drown;
        Creature mount, strayed;
        Vector3 home;
        float breath = 1f, air = 1f, pending, tickLeft;
        string status = "";
        bool warned;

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
            bool carried = mount != null;
            Hazards.heatPerSecond = carried ? 0f : heat;
            Hazards.poisonPerSecond = carried ? 0f : poison;
            Hazards.lavaPerSecond = carried ? 0f : lava;
            // 물 달팽이는 숨이 막히지 않으니, 깊이 잠수했을 때 막히는 것은 플레이어의 숨이다.
            Hazards.drownPerSecond = carried && Breathes(mount) ? 0f : drown;
            PullLeash();
        }

        public void After()
        {
            LetLeash();
            status = "";
            if (!Game.CanControl) return;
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

        // ---------- 수호신 ----------
        /// 수호신이 제자리에서 포기하는 거리는 고정이라, 판정하는 동안만 제자리를 그만큼 멀리 둔다.
        void PullLeash()
        {
            LetLeash();
            foreach (var c in Combatant.All)
            {
                if (!(c is Creature guardian) || !guardian.IsGuardian || guardian.Team != Team.Wild) continue;
                var at = guardian.transform.position;
                var real = (Vector3)Home.GetValue(guardian);
                float away = Vector3.Distance(at, real);
                if (away <= GuardianLeash * ArenaRatio || away > GuardianLeash) continue;
                strayed = guardian;
                home = real;
                Home.SetValue(guardian, at + (real - at) * ((GuardianLeash + 0.1f) / away));
                return;
            }
        }

        void LetLeash()
        {
            if (strayed == null) return;
            Home.SetValue(strayed, home);
            Wander.SetValue(strayed, home);
            strayed = null;
        }
    }

    [DefaultExecutionOrder(-2)]
    public class RulesBefore : MonoBehaviour
    {
        public Rules rules;
        void Update() => rules.Before();
    }

    [DefaultExecutionOrder(2)]
    public class RulesAfter : MonoBehaviour
    {
        public Rules rules;
        void Update() => rules.After();
    }
}
