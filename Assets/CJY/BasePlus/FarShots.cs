using System.Collections.Generic;
using System.Reflection;
using TinyWorld;
using UnityEngine;

namespace BasePlus
{
    /// 그물 총처럼 쏘는 무기는 버섯 북과 낙엽 더미도 휘두르지 않고 쏘아 맞힌다.
    /// 원래 게임은 코앞에 북이 있으면 무기와 상관없이 잠자리채처럼 휘두르므로, 판정하는 동안 북을 잠깐 치워 둔다.
    public class FarShots
    {
        const float Range = 40f, AimAngle = 14f, Tall = 2.6f, Middle = 1f;

        static readonly BindingFlags Hidden = BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
        static readonly List<Hittable> things = (List<Hittable>)typeof(Hittable).GetField("all", Hidden).GetValue(null);
        static readonly PropertyInfo Ready = typeof(Hittable).GetProperty("Ready", Hidden);

        /// 날아가는 것 두 종류의 숨은 값
        class Kind
        {
            public FieldInfo source, velocity;
            public MethodInfo end;
        }

        static readonly Kind Ball = Of(typeof(Projectile), "Hit"), Shot = Of(typeof(WeaponShot), "End");
        static readonly FieldInfo ShotKindField = typeof(WeaponShot).GetField("kind", Hidden);

        static Kind Of(System.Type type, string end) => new Kind { source = type.GetField("source", Hidden), velocity = type.GetField("velocity", Hidden), end = type.GetMethod(end, Hidden) };

        readonly Host host;
        readonly List<Hittable> held = new List<Hittable>();
        readonly HashSet<Component> flying = new HashSet<Component>(), now = new HashSet<Component>();
        bool far;

        GameManager Game => host.Game;

        public FarShots(Host host) => this.host = host;

        public void Before()
        {
            far = Game.Workshop.Weapon.Far && Near();
            if (!far) return;
            held.AddRange(things);
            things.Clear();
        }

        bool Near()
        {
            foreach (var thing in things)
                if ((thing.transform.position - Game.player.transform.position).sqrMagnitude < Range * Range) return true;
            return false;
        }

        public void After()
        {
            if (held.Count > 0)
            {
                // 그 사이 새로 켜진 것이 있을 수 있어 뒤에 다시 붙인다.
                foreach (var thing in held)
                    if (thing != null && thing.isActiveAndEnabled && !things.Contains(thing)) things.Add(thing);
                held.Clear();
            }
            if (!far) { flying.Clear(); return; }
            now.Clear();
            foreach (var ball in Object.FindObjectsByType<Projectile>()) Fly(ball, Ball);
            foreach (var shot in Object.FindObjectsByType<WeaponShot>())
                if ((ShotKind)ShotKindField.GetValue(shot) != ShotKind.Wave) Fly(shot, Shot);
            flying.Clear();
            flying.UnionWith(now);
        }

        void Fly(Component shot, Kind kind)
        {
            if (!ReferenceEquals(kind.source.GetValue(shot), Game.player)) return;
            now.Add(shot);
            var from = shot.transform.position;
            var velocity = (Vector3)kind.velocity.GetValue(shot);
            // 막 쏘았을 때 북을 겨누고 있었으면 그쪽으로 곧게 날린다.
            if (!flying.Contains(shot) && Aimed() is Hittable goal)
            {
                velocity = (goal.transform.position + Vector3.up * Middle - from).normalized * velocity.magnitude;
                kind.velocity.SetValue(shot, velocity);
            }
            var step = velocity * (Time.deltaTime * 1.5f);
            foreach (var thing in things)
            {
                if (!(bool)Ready.GetValue(thing) || !Touches(thing, from, from + step)) continue;
                thing.Hit();
                now.Remove(shot);
                kind.end.Invoke(shot, new object[] { null });
                return;
            }
        }

        Hittable Aimed()
        {
            if (Game.player.AimedEnemy() != null) return null;
            var eye = Game.view.transform;
            Hittable best = null;
            float least = AimAngle;
            foreach (var thing in things)
            {
                if (!(bool)Ready.GetValue(thing)) continue;
                var at = thing.transform.position + Vector3.up * Middle;
                if (Vector3.Distance(at, Game.player.transform.position) > Game.Workshop.Weapon.reach + thing.radius) continue;
                // 큰 북은 가장자리를 겨눠도 겨눈 것으로 친다.
                var to = at - eye.position;
                float angle = Vector3.Angle(eye.forward, to) - Mathf.Atan2(thing.radius * 0.6f, to.magnitude) * Mathf.Rad2Deg;
                if (angle >= least) continue;
                (least, best) = (angle, thing);
            }
            return best;
        }

        static bool Touches(Hittable thing, Vector3 from, Vector3 to)
        {
            var at = thing.transform.position;
            for (int i = 0; i <= 4; i++)
            {
                var p = Vector3.Lerp(from, to, i / 4f) - at;
                if (p.y > -0.5f && p.y < Tall && p.x * p.x + p.z * p.z < thing.radius * thing.radius) return true;
            }
            return false;
        }
    }
}
