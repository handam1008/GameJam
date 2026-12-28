using UnityEngine;

namespace TinyPalworld
{
    /// <summary>월드에 나와 있는 생물. 야생이면 배회/도주/공격, 동료면 따라다니며 함께 싸웁니다.</summary>
    public class Creature : MonoBehaviour
    {
        public Pal pal;
        public bool ally, caught;
        public float stun;

        Species S => pal.species;
        Transform model, stars;
        Transform[] wings;
        Renderer[] renderers;
        Vector3 home, dest;
        Creature foe;
        bool foeIsPlayer;
        float waitT, atkT, windT = -1, fleeT, lungeT, flashT, animT;
        bool moving;

        public Vector3 Center => transform.position + Vector3.up * S.size * 0.5f;
        public bool Alive => this && !caught && stun <= 0 && pal.hp > 0;
        public bool Hostile => foeIsPlayer || foe;

        public static Creature Spawn(Pal pal, Vector3 pos, bool ally)
        {
            var go = new GameObject((ally ? "Ally_" : "Wild_") + pal.species.id);
            var c = go.AddComponent<Creature>();
            c.pal = pal; c.ally = ally;
            c.model = BuildModel(pal.species, go.transform, ally);
            c.model.localScale = Vector3.one * pal.species.size;
            c.wings = FindWings(c.model);
            c.renderers = c.model.GetComponentsInChildren<Renderer>();
            c.home = c.dest = pos;
            c.animT = Random.value * 10;
            c.waitT = Random.value * 3;
            pos.y = c.SurfaceY(pos);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0, Random.Range(0, 360), 0);
            return c;
        }

        /// <summary>물 밖의 물고기는 물방울 안에 넣어 줍니다.</summary>
        public static Transform BuildModel(Species s, Transform parent, bool onLand)
        {
            var m = Shapes.Creature(s.id, parent);
            if (s.swims && onLand)
                Shapes.Part(m, Shape.Sphere, Shapes.Glass("#9BE1FF", 0.28f), Vector3.up * 0.52f, Vector3.one * 1.55f, default, "Bubble");
            return m;
        }

        public static Transform[] FindWings(Transform m)
            => System.Array.FindAll(m.GetComponentsInChildren<Transform>(), t => t.name == "WingL" || t.name == "WingR");

        public static void Flap(Transform[] wings, float t, float speed)
        {
            float a = Mathf.Sin(t * speed) * 38;
            foreach (var w in wings) w.localEulerAngles = new Vector3(0, 0, w.name == "WingR" ? a + 12 : -a - 12);
        }

        float SurfaceY(Vector3 p)
        {
            float h = World.Height(p);
            if (S.swims && !ally) return Mathf.Clamp(World.WaterY - S.size * 1.05f, h + 0.05f, World.WaterY);
            if (World.InWater(p)) h = World.WaterY;
            return h + S.hover + (S.swims ? 0.35f : 0);
        }

        // ---------- 피해 ----------
        public void TakeDamage(float dmg, Creature from)
        {
            if (caught || stun > 0 || pal.hp <= 0) return;
            pal.hp = Mathf.Max(0, pal.hp - Mathf.Round(dmg));
            flashT = 0.1f;
            Game.I.ui.Popup(Center + Vector3.up * S.size * 0.6f, Mathf.Round(dmg).ToString(), ally ? "#FF9C8A" : "#FFFFFF");
            Burst.Spawn(Center, ally ? "#FF7A66" : "#FFF3C4", 5, 3.5f, 0.12f);
            Sfx.Play("hit");
            if (pal.hp <= 0)
            {
                if (ally) { Game.I.AllyFainted(this); return; }
                Stun();
                return;
            }
            if (ally) { if (from && !foe) foe = from; }
            else Provoke(from);
        }

        public void Provoke(Creature from)
        {
            if (S.timid) { fleeT = 4; return; }
            foe = from; foeIsPlayer = !from;
        }

        void Stun()
        {
            stun = 9; foe = null; foeIsPlayer = false; windT = -1;
            Game.I.WildDefeated(this);
            Game.I.ui.Popup(Center + Vector3.up * S.size, "기절! 그물을 던지세요", "#FFE066");
            stars = new GameObject("Stars").transform;
            stars.SetParent(transform, false);
            stars.localPosition = Vector3.up * S.size * 1.2f;
            for (int i = 0; i < 3; i++)
                Shapes.Part(stars, Shape.Sphere, Shapes.Glow("#FFE066"), Quaternion.Euler(0, i * 120, 0) * Vector3.forward * S.size * 0.5f, Vector3.one * 0.18f * S.size);
        }

        public float CatchChance()
        {
            if (stun > 0) return S.boss ? 0.75f : 0.97f;
            float missing = 1 - pal.hp / pal.MaxHp;
            return Mathf.Clamp(S.catchRate * (0.35f + 0.65f * missing) - (pal.level - 1) * 0.015f, 0.03f, 0.95f);
        }

        // ---------- 행동 ----------
        void Update()
        {
            float dt = Time.deltaTime;
            Flash(dt);
            if (caught) return;
            animT += dt;
            if (stun > 0)
            {
                stun -= dt;
                model.localRotation = Quaternion.Euler(0, 0, 160 + Mathf.Sin(animT * 5) * 6);
                model.localPosition = Vector3.up * S.size * 0.85f;
                stars.Rotate(0, 200 * dt, 0);
                if (stun <= 0)
                {
                    for (int i = 0; i < (S.boss ? 6 : 2); i++)
                        Game.I.world.Drop(S.gathers[Random.Range(0, S.gathers.Length)], transform.position + new Vector3(Random.Range(-1f, 1f), 0, Random.Range(-1f, 1f)));
                    Burst.Spawn(Center, "#FFFFFF", 12);
                    Game.I.world.RemoveWild(this);
                }
                return;
            }
            atkT -= dt;
            moving = false;
            if (ally) AllyBrain(); else WildBrain();
            Animate(dt);
        }

        void AllyBrain()
        {
            var player = Game.I.player.transform.position;
            float toPlayer = Flat(player - transform.position).magnitude;
            if (toPlayer > 28) { Place(player - Game.I.player.transform.forward * 2); foe = null; }
            if (!foe || !foe.Alive) foe = null;
            var focus = Game.I.focus;
            if (focus && focus.Alive && Vector3.Distance(focus.transform.position, player) < 24) foe = focus;
            if (foe) { Fight(foe.transform.position, foe.S.size * 0.5f); return; }
            if (toPlayer > 3.2f) MoveTo(player, S.speed * (toPlayer > 8 ? 2.4f : 1.6f));
        }

        void WildBrain()
        {
            var player = Game.I.player;
            var pp = player.transform.position;
            float dp = Vector3.Distance(pp, transform.position);

            if (fleeT > 0)
            {
                fleeT -= Time.deltaTime;
                MoveTo(transform.position + Flat(transform.position - pp).normalized * 5, S.speed * 1.35f);
                return;
            }
            if (!foeIsPlayer && !foe && S.aggressive && dp < (S.boss ? 14 : 9) && Game.I.PlayerVulnerable)
            {
                foeIsPlayer = true;
                Game.I.ui.Popup(Center + Vector3.up * S.size, "!", "#FF5544");
                if (!Game.I.focus) Game.I.focus = this;
            }
            bool foeLost = foe ? !foe.Alive : !foeIsPlayer || !Game.I.PlayerVulnerable;
            if (Flat(transform.position - home).magnitude > 30) foeLost = true;
            if (Hostile && foeLost) { foe = null; foeIsPlayer = false; windT = -1; dest = home; waitT = 0; }
            if (foe) { Fight(foe.transform.position, foe.S.size * 0.5f); return; }
            if (foeIsPlayer) { Fight(pp, 0.4f); return; }

            // 배회 + 자연 회복
            pal.hp = Mathf.Min(pal.MaxHp, pal.hp + pal.MaxHp * 0.01f * Time.deltaTime);
            if (Flat(dest - transform.position).magnitude < 0.6f)
            {
                waitT -= Time.deltaTime;
                if (waitT > 0) return;
                waitT = Random.Range(1f, 4f);
                var r = Random.insideUnitCircle * 9;
                dest = home + new Vector3(r.x, 0, r.y);
            }
            else MoveTo(dest, S.speed * 0.5f);
        }

        void Fight(Vector3 target, float targetRadius)
        {
            var to = Flat(target - transform.position);
            float reach = S.range + targetRadius;
            if (windT >= 0) // 공격 예비 동작 후 돌진
            {
                Face(to, 14);
                windT -= Time.deltaTime;
                if (windT > 0) return;
                windT = -1; lungeT = 0.22f; atkT = 1.1f;
                if (to.magnitude > reach + 0.8f || Mathf.Abs(target.y - transform.position.y) > 4.5f) return;
                if (foe) foe.TakeDamage(pal.Atk * Random.Range(0.9f, 1.1f), this);
                else if (foeIsPlayer) Game.I.player.TakeDamage(pal.Atk, this);
                return;
            }
            if (to.magnitude > reach) MoveTo(target, S.speed * (ally ? 1.5f : 1.15f));
            else { Face(to, 10); if (atkT <= 0) windT = ally ? 0.22f : 0.45f; }
        }

        static Vector3 Flat(Vector3 v) { v.y = 0; return v; }

        void Face(Vector3 dir, float speed)
        {
            if (dir.sqrMagnitude > 0.001f)
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), speed * Time.deltaTime);
        }

        void MoveTo(Vector3 target, float speed)
        {
            var dir = Flat(target - transform.position);
            if (dir.magnitude < 0.05f) return;
            var next = transform.position + dir.normalized * Mathf.Min(speed * Time.deltaTime, dir.magnitude);
            if (!ally && !Allowed(next)) { dest = transform.position; return; }
            Face(dir, 8);
            Place(next);
            moving = true;
        }

        bool Allowed(Vector3 p)
        {
            float r = Flat(p).magnitude;
            if (r > World.Radius || r < World.BaseRadius) return false;
            return S.swims ? World.Height(p) < -1.6f : S.hover > 0 || !World.InWater(p);
        }

        void Place(Vector3 p)
        {
            float y = SurfaceY(p);
            p.y = Mathf.Abs(y - transform.position.y) > 5 ? y : Mathf.Lerp(transform.position.y, y, 12 * Time.deltaTime);
            transform.position = p;
        }

        void Animate(float dt)
        {
            lungeT -= dt;
            float hop = moving && S.hover <= 0 && !S.swims ? Mathf.Abs(Mathf.Sin(animT * 9)) * 0.13f : Mathf.Sin(animT * 2.2f) * (S.hover > 0 || S.swims ? 0.12f : 0.015f) + 0.02f;
            float z = lungeT > 0 ? Mathf.Sin(lungeT / 0.22f * Mathf.PI) * 0.8f : windT >= 0 ? -0.25f : 0;
            float squash = windT >= 0 ? 0.86f : 1 + Mathf.Sin(animT * (moving ? 18 : 3)) * 0.025f;
            model.localPosition = new Vector3(0, hop, z) * S.size;
            model.localScale = new Vector3(2 - squash, squash, 2 - squash) * S.size;
            model.localRotation = Quaternion.Euler(windT >= 0 ? -12 : 0, S.swims && moving ? Mathf.Sin(animT * 10) * 9 : 0, 0);
            Flap(wings, animT, S.id == "firefly" ? 45 : S.swims ? 7 : 14);
        }

        static MaterialPropertyBlock white;
        void Flash(float dt)
        {
            if (flashT <= 0) return;
            if (white == null) { white = new MaterialPropertyBlock(); white.SetColor("_BaseColor", new Color(3, 3, 3, 1)); }
            flashT -= dt;
            foreach (var r in renderers) if (r) r.SetPropertyBlock(flashT > 0 ? white : null);
        }
    }
}
