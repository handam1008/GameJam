using System.Collections.Generic;
using System.Linq;
using SnailPlus;
using TinyWorld;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace BasePlus
{
    /// 거점 마당: 놓인 비바리움을 보여 주고, 새로 놓을 자리를 고르고, 다가가면 여닫는다.
    public class JarYard
    {
        const float YardRadius = WorldLayout.BaseRadius + 3f, Reach = 2.6f, Ahead = 2.8f, Apart = 2.3f;

        readonly Host host;
        readonly Dictionary<Jar, (JarView view, GlowSpot glow)> views = new Dictionary<Jar, (JarView, GlowSpot)>();
        readonly Text status;
        JarView ghost;
        GameObject ghostRing;
        Material ringMaterial;
        Jar moving;
        bool placing, fits;
        Vector3 spot;
        float yaw;

        GameManager Game => host.Game;
        JarStore Jars => host.Jars;
        Vector3 Here => Game.player.transform.position;

        public bool Placing => placing;
        public bool AtHome => Vector3.Distance(Here, Game.basePoint.position) < YardRadius;
        public Jar Near { get; private set; }

        public JarYard(Host host)
        {
            this.host = host;
            status = PlusUi.Label("JarStatus", host.Hud, new Vector2(1f, 0f), new Vector2(-40f, 72f), new Vector2(700f, 32f), 22, TextAnchor.LowerRight);
        }

        public void Update()
        {
            var keyboard = Keyboard.current;
            Near = !Game.CanControl || placing || Game.NearLandmark != null ? null
                : Jars.Placed.Where(j => Flat(j.position - Here) < Reach).OrderBy(j => Flat(j.position - Here)).FirstOrDefault();
            if (keyboard == null || !Game.CanControl) return;

            if (placing)
            {
                Aim();
                if (keyboard.hKey.wasPressedThisFrame) Place();
                else if (keyboard.xKey.wasPressedThisFrame) StopPlacing();
                return;
            }
            if (Near != null && keyboard.eKey.wasPressedThisFrame || AtHome && keyboard.hKey.wasPressedThisFrame) Game.TogglePage(Host.JarPage);
            else if (keyboard.xKey.wasPressedThisFrame) Switch();
        }

        void Switch()
        {
            if (host.InBattle) { GameUI.Instance.Toast("전투 중에는 바꿀 수 없습니다"); return; }
            if (Jars.Carried.Count() < 2) return;
            Jars.UseNext();
        }

        static float Flat(Vector3 v) => new Vector2(v.x, v.z).magnitude;

        // ---------- 놓기 ----------
        /// jar가 null이면 새로 만든 것을 놓는다.
        public void StartPlacing(Jar jar)
        {
            StopPlacing();
            placing = true;
            moving = jar;
            ghost = jar == null ? new JarView(Game.tank, Jars.Starter().Snapshot(), new PlacedProp[0], new CreatureInstance[0])
                : new JarView(Game.tank, jar == Jars.Active ? Game.tank.Sim.Snapshot() : jar.sim, jar == Jars.Active ? Game.Vivarium.Props : jar.props, Jars.Residents(jar));
            ringMaterial = new Material(Game.database.glowRing);
            ghostRing = Glow.Quad("PlaceRing", null, ringMaterial, JarView.Width * 1.9f);
        }

        public void StopPlacing()
        {
            if (!placing) return;
            placing = false;
            ghost.Destroy();
            Object.Destroy(ghostRing);
            Object.Destroy(ringMaterial);
        }

        void Aim()
        {
            var forward = Quaternion.Euler(0f, Game.view.Yaw, 0f) * Vector3.forward;
            spot = Here + forward * Ahead;
            bool ground = Physics.Raycast(spot + Vector3.up * 2.5f, Vector3.down, out var hit, 6f, WorldLayout.Solid, QueryTriggerInteraction.Ignore);
            spot.y = ground ? hit.point.y : WorldLayout.Height(spot.x, spot.z);
            yaw = Game.view.Yaw + 180f;
            var turn = Quaternion.Euler(0f, yaw, 0f);
            fits = CanPlace(spot, turn);
            ghost.root.SetPositionAndRotation(spot, turn);
            ghostRing.transform.position = spot + Vector3.up * 0.1f;
            ringMaterial.color = (fits ? Palette.Heal : Palette.Danger).Bright(1.6f);
        }

        public bool CanPlace(Vector3 at, Quaternion turn)
        {
            if (Flat(at - Game.basePoint.position) > YardRadius || !WorldLayout.CanStand(at.x, at.z)) return false;
            if (Jars.Placed.Any(j => Flat(j.position - at) < Apart)) return false;
            var half = new Vector3(JarView.Width * 0.5f, 0.6f, JarView.Width * 0.5f);
            return Physics.OverlapBox(at + Vector3.up * 1f, half, turn, WorldLayout.Solid, QueryTriggerInteraction.Ignore).All(c => c.GetComponentInParent<Combatant>() != null);
        }

        void Place()
        {
            if (!fits)
            {
                Sfx.Play(Sound.Deny, 0.6f);
                GameUI.Instance.Toast(AtHome ? "여기에는 놓을 수 없습니다" : "집 마당에만 놓을 수 있습니다");
                return;
            }
            PlaceAt(spot, yaw);
        }

        public void PlaceAt(Vector3 at, float turn)
        {
            var jar = moving;
            StopPlacing();
            if (jar == null) jar = Jars.Unpack(at, turn);
            else Jars.PutDown(jar, at, turn);
            Fx.Burst(at + Vector3.up, Palette.Water, 24, 4f);
            Fx.Ring(at, Palette.Water, 2.4f, 0.6f);
            Sfx.Play(Sound.Summon);
            GameUI.Instance.Toast($"{jar.name} 놓음   다가가서 E로 바꿔 멥니다");
            host.SaveAll();
        }

        // ---------- 보여 주기 ----------
        public void Late()
        {
            Show();
            foreach (var v in views.Values) v.view.Tick();
            if (placing && !AtHome && Flat(Here - Game.basePoint.position) > YardRadius * 2f) StopPlacing();
            if (!Game.ShowHud) return;
            var prompt = host.Ui.prompt;
            if (placing) Say(prompt, fits ? "H 여기에 놓기   X 취소" : "놓을 수 없는 자리   X 취소", fits ? Palette.Cream : Palette.Danger);
            else if (Near != null) Say(prompt, $"E {Near.name}", Palette.Cream);
            int carried = Jars.Carried.Count();
            string line = carried > 1 || Jars.CarryLimit > 1 ? $"{Jars.Active.name} {carried}/{Jars.CarryLimit}{(carried > 1 ? "   X 바꾸기" : "")}" : "";
            if (Jars.Kits > 0) line = $"{line}   새 비바리움 {Jars.Kits}   {(AtHome ? "H로 놓기" : "집에 가서 놓기")}".Trim();
            else if (AtHome && Jars.All.Count > 1) line = $"{line}   H 비바리움 관리".Trim();
            status.text = line;
        }

        static void Say(Text prompt, string text, Color color)
        {
            prompt.text = text;
            prompt.color = color;
        }

        void Show()
        {
            foreach (var gone in views.Keys.Where(j => !j.placed).ToList()) Hide(gone);
            foreach (var jar in Jars.Placed)
            {
                if (views.TryGetValue(jar, out var shown))
                {
                    if ((shown.view.root.position - jar.position).sqrMagnitude < 0.01f) continue;
                    Hide(jar);
                    AddView(jar);
                    return;
                }
                AddView(jar);
                return; // 한 프레임에 하나씩 만든다.
            }
        }

        void AddView(Jar jar)
        {
            var view = new JarView(Game.tank, jar.sim, jar.props, jar.slots);
            view.root.SetPositionAndRotation(jar.position, Quaternion.Euler(0f, jar.yaw, 0f));
            view.MakeSolid();
            views[jar] = (view, host.Glow.Add(jar.position, 1.7f, 5f, () => true));
        }

        void Hide(Jar jar)
        {
            views[jar].view.Destroy();
            host.Glow.Remove(views[jar].glow);
            views.Remove(jar);
        }
    }
}
