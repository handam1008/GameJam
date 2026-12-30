using System;
using System.Collections.Generic;
using System.Reflection;
using TinyWorld;
using UnityEngine;

namespace BasePlus
{
    /// 태양팽이 둘레의 열기. 가까이 있으면 용암에 닿은 것과 같은 피해를 입는다. 태양팽이 자신과 불 달팽이는 괜찮다.
    public class SunHeat
    {
        const string Sun = "Snail_Sun";
        const float Tick = 0.35f, Care = 60f, Tall = 3f, Grace = 1f, Shy = 6f;
        // 따라오는 달팽이는 플레이어에게서 3.5m 떨어져 멈춘다. 내 태양팽이의 열기는 그보다 좁게 두고, 너무 가까우면 스스로 물러난다.
        const float Spread = 2.6f, OwnReach = 3.2f;
        const int Slices = 28, Rings = 4;

        static readonly BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
        static readonly PropertyInfo Hp = typeof(Combatant).GetProperty("Hp", Hidden);
        static readonly MethodInfo Down = typeof(Creature).GetMethod("OnDown", Hidden);
        static readonly FieldInfo Removed = typeof(Creature).GetField("onRemoved", Hidden);

        readonly Host host;
        readonly float perSecond;
        readonly Material material;
        readonly List<Creature> suns = new List<Creature>();
        readonly List<Combatant> bodies = new List<Combatant>();
        readonly List<Mesh> discs = new List<Mesh>();
        readonly Vector3[] points = new Vector3[(Rings + 1) * (Slices + 1)];
        float left, close, burnt = float.NegativeInfinity;

        GameManager Game => host.Game;

        public SunHeat(Host host, float lavaPerSecond)
        {
            this.host = host;
            perSecond = lavaPerSecond;
            material = new Material(Resources.Load<Shader>("SunHeat"));
        }

        public void Dispose()
        {
            foreach (var disc in discs) UnityEngine.Object.Destroy(disc);
            UnityEngine.Object.Destroy(material);
        }

        public static float Reach(Creature sun) => sun.Team == Team.Player ? Mathf.Min(sun.Radius + Spread, OwnReach) : sun.Radius + Spread;

        public void After()
        {
            suns.Clear();
            var here = Game.player.transform.position;
            foreach (var body in Combatant.All)
                if (body is Creature c && Tempers.Name(c) == Sun && !c.Covered && !c.IsDown && (c.transform.position - here).sqrMagnitude < Care * Care) suns.Add(c);
            if (suns.Count == 0 || Time.deltaTime <= 0f) return;
            KeepAway();
            if ((left -= Time.deltaTime) > 0f) return;
            left = Tick;

            bodies.Clear();
            bodies.AddRange(Combatant.All);
            foreach (var body in bodies)
            {
                if (body == null || body.IsDown || !body.isActiveAndEnabled) continue;
                if (body is PlayerController player) Scorch(player);
                else if (body is Creature c && !c.Ridden && !c.Covered && c.Element != Element.Fire && Heating(c, c) is Creature sun) Scorch(c, sun);
            }
        }

        /// 내 태양팽이는 주인이 데지 않게 비켜선다. 비켜설 틈도 없이 붙어 있으면 그때부터 덴다.
        void KeepAway()
        {
            var player = Game.player;
            bool near = false;
            foreach (var sun in suns)
            {
                if (sun.Team != Team.Player || player.Mount != null) continue;
                var gap = sun.transform.position - player.transform.position;
                gap.y = 0f;
                if (gap.magnitude > OwnReach + 0.15f) continue;
                near = true;
                var way = gap.sqrMagnitude > 0.01f ? gap.normalized : player.transform.right;
                sun.GetComponent<CharacterController>().Move(way * (Shy * Time.deltaTime));
            }
            close = near ? close + Time.deltaTime : 0f;
        }

        /// 이 자리를 달구는 태양팽이
        Creature Heating(Combatant body, Creature self)
        {
            foreach (var sun in suns)
            {
                if (sun == self || sun == null || !sun.isActiveAndEnabled || sun.IsDown) continue;
                var gap = body.transform.position - sun.transform.position;
                if (Mathf.Abs(gap.y) > Tall) continue;
                gap.y = 0f;
                float reach = Reach(sun);
                if (gap.sqrMagnitude < reach * reach) return sun;
            }
            return null;
        }

        /// 달팽이를 타고 있으면 용암처럼 달팽이가 대신 받는다.
        void Scorch(PlayerController player)
        {
            if (!Game.CanControl || !Game.CanTakeDamage) return;
            var mount = player.Mount;
            var sun = Heating(player, mount);
            if (sun == null || mount != null && mount.Element == Element.Fire || mount == null && sun.Team == Team.Player && close < Grace) return;
            burnt = Time.time;
            if (mount != null) { Scorch(mount, sun); return; }
            player.Drain(perSecond * Tick, 0f);
            Fx.Burst(player.transform.position + Vector3.up * 0.4f, Palette.Fire, 10, 4f);
            Sfx.Play(Sound.Hurt, 0.6f);
            GameUI.Instance.HurtFlash(0.45f);
        }

        void Scorch(Creature c, Creature sun)
        {
            if (c.Team == Team.Player && !Game.CanTakeDamage) return;
            // 수호신은 플레이어가 쓰러뜨려야 축복이 나오므로, 야생 태양팽이 때문에 쓰러지지는 않는다.
            float least = c.IsGuardian && sun.Team == Team.Wild ? 1f : 0f, damage = Mathf.Min(perSecond * Tick, c.Hp - least);
            if (damage <= 0f) return;
            Hp.SetValue(c, c.Hp - damage);
            if (c.Instance != null) c.Instance.HpRatio = c.HpRatio;
            Fx.DamageText(c.Center + Vector3.up * 0.5f, damage, 1f);
            Fx.Burst(c.Center, Palette.Fire, 6, 4f);
            if (!c.IsDown) return;
            if (c.Team == Team.Player || sun.Team == Team.Player) { Down.Invoke(c, null); return; }
            // 플레이어가 한 일이 아니므로 경험치 없이 사라진다.
            Sfx.Play(Sound.Faint, 0.5f);
            Fx.Burst(c.Center, ElementChart.Color(c.Element), 24);
            (Removed.GetValue(c) as Action<bool>)?.Invoke(false);
            c.Release();
        }

        public void Late()
        {
            if (Game.ShowHud && Time.time - burnt < Tick * 1.5f) host.Ui.danger.text = "태양열";
            for (int i = 0; i < suns.Count; i++)
                if (suns[i] != null && suns[i].isActiveAndEnabled && !suns[i].Covered) Draw(suns[i], i);
        }

        /// 열기가 닿는 자리를 땅의 굴곡을 따라 그린다.
        void Draw(Creature sun, int index)
        {
            if (index == discs.Count) discs.Add(Disc());
            var at = sun.transform.position;
            float reach = Reach(sun);
            for (int r = 0; r <= Rings; r++)
                for (int s = 0; s <= Slices; s++)
                {
                    float turn = s * Mathf.PI * 2f / Slices, far = reach * r / Rings;
                    var p = at + new Vector3(Mathf.Cos(turn) * far, 0f, Mathf.Sin(turn) * far);
                    float floor = Mathf.Max(WorldLayout.Height(p.x, p.z), WorldLayout.WaterLevel);
                    p.y = (Mathf.Abs(floor - at.y) < 2f ? floor : at.y) + 0.4f;
                    points[r * (Slices + 1) + s] = p;
                }
            var disc = discs[index];
            disc.vertices = points;
            disc.RecalculateBounds();
            Graphics.RenderMesh(new RenderParams(material) { layer = sun.gameObject.layer }, disc, 0, Matrix4x4.identity);
        }

        Mesh Disc()
        {
            var uv = new Vector2[points.Length];
            var faces = new int[Rings * Slices * 6];
            int n = 0;
            for (int r = 0; r <= Rings; r++)
                for (int s = 0; s <= Slices; s++)
                {
                    float turn = s * Mathf.PI * 2f / Slices;
                    int here = r * (Slices + 1) + s, next = here + Slices + 1;
                    uv[here] = new Vector2(Mathf.Cos(turn), Mathf.Sin(turn)) * ((float)r / Rings);
                    if (r == Rings || s == Slices) continue;
                    foreach (int k in new[] { here, here + 1, next, next, here + 1, next + 1 }) faces[n++] = k;
                }
            var mesh = new Mesh { name = "Sun Heat" };
            mesh.MarkDynamic();
            mesh.vertices = points;
            mesh.uv = uv;
            mesh.triangles = faces;
            return mesh;
        }
    }
}
