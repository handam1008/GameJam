using System.Collections.Generic;
using System.Linq;
using SnailPlus;
using TinyWorld;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace BasePlus
{
    /// 거점 책상: 만든 비바리움이 한 줄로 놓이고, 다가가서 E로 메고 있는 것과 바꾼다.
    public class JarDesk
    {
        const float Top = 1.18f, HalfLength = 4.1f, HalfDepth = 1.2f, Reach = 1.6f, Spacing = 1.33f;

        readonly Host host;
        readonly Transform table;
        readonly Dictionary<Jar, JarView> views = new Dictionary<Jar, JarView>();
        readonly List<Jar> gone = new List<Jar>();
        string statusName, statusMore;
        readonly Text status;
        int allowed;

        GameManager Game => host.Game;
        JarStore Jars => host.Jars;

        /// 책상 앞이고 바꿀 것이 있다.
        public bool Near { get; private set; }

        public JarDesk(Host host)
        {
            this.host = host;
            table = Game.basePoint.parent.Find("Table");
            allowed = Jars.Allowed;
            ClearTop();
            host.Glow.Add(table.position + Vector3.up * Top, 1.7f, 5f, () => Jars.AnyPlaced);
            status = PlusUi.Label("JarStatus", host.Hud, new Vector2(1f, 0f), new Vector2(-40f, 116f), new Vector2(700f, 32f), 22, TextAnchor.LowerRight);
        }

        public Vector3 SeatPoint(int seat) => table.TransformPoint(new Vector3((seat - (JarStore.MaxMade - 1) * 0.5f) * Spacing, Top, 0f));

        // ---------- 책상 비우기 ----------
        /// 책상 위 꽃과 산호는 게임이 시작될 때 거점의 다른 물건과 한 덩어리로 합쳐져서, 책상 위에 있는 면만 골라 뺀다.
        void ClearTop()
        {
            foreach (var renderer in table.parent.GetComponentsInChildren<MeshRenderer>())
            {
                if (!renderer.TryGetComponent(out MeshFilter filter) || filter.sharedMesh == null) continue;
                var box = renderer.bounds;
                if (OnTop(box.center) && box.size.magnitude < 4f) { renderer.enabled = false; continue; }
                if (!filter.sharedMesh.isReadable || filter.sharedMesh.subMeshCount != 1) continue;
                var toWorld = filter.transform.localToWorldMatrix;
                var above = filter.sharedMesh.vertices.Select(v => OnTop(toWorld.MultiplyPoint3x4(v))).ToArray();
                if (!above.Contains(true)) continue;
                var all = filter.sharedMesh.triangles;
                var kept = new List<int>(all.Length);
                for (int i = 0; i < all.Length; i += 3)
                    if (!above[all[i]] && !above[all[i + 1]] && !above[all[i + 2]]) kept.AddRange(new[] { all[i], all[i + 1], all[i + 2] });
                if (kept.Count < all.Length) filter.mesh.triangles = kept.ToArray();
            }
        }

        bool OnTop(Vector3 world)
        {
            var p = table.InverseTransformPoint(world);
            return Mathf.Abs(p.x) < HalfLength && Mathf.Abs(p.z) < HalfDepth && p.y > Top + 0.01f && p.y < 4f;
        }

        // ---------- 바꾸기 ----------
        public void Update()
        {
            Near = Game.CanControl && Game.NearLandmark == null && Jars.AnyPlaced && Distance(Game.player.transform.position) < Reach;
            if (Near && Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame) Game.TogglePage(Host.JarPage);
        }

        float Distance(Vector3 world)
        {
            var p = table.InverseTransformPoint(world);
            return new Vector2(Mathf.Max(0f, Mathf.Abs(p.x) - HalfLength), Mathf.Max(0f, Mathf.Abs(p.z) - HalfDepth)).magnitude;
        }

        // ---------- 보여 주기 ----------
        public void Late()
        {
            Show();
            foreach (var view in views.Values) view.Tick();
            if (!Game.ShowHud) return;
            if (Jars.Allowed > allowed && !host.Tutorial.Running) GameUI.Instance.Toast("비바리움을 하나 더 만들 수 있습니다   C 제작");
            allowed = Jars.Allowed;
            if (Near)
            {
                host.Ui.prompt.text = "E 비바리움 바꾸기";
                host.Ui.prompt.color = Palette.Cream;
                foreach (var view in views.Values) TargetMarker.Show(view.root);
            }
            string name = Jars.Made > 0 ? Jars.Active.name : "";
            string more = Jars.CanMake && !host.Tutorial.Running ? "C 새 비바리움 제작 가능" : "";
            if (name == statusName && more == statusMore) return;
            (statusName, statusMore) = (name, more);
            status.text = $"{name}   {more}".Trim();
        }

        void Show()
        {
            // 매 프레임 불리므로 LINQ 정렬 대신 반복문으로 찾는다. 고르는 순서(자리 번호 순)는 같다.
            gone.Clear();
            foreach (var jar in views.Keys)
                if (!jar.Placed) gone.Add(jar);
            foreach (var jar in gone)
            {
                views[jar].Destroy();
                views.Remove(jar);
            }
            Jar next = null;
            foreach (var jar in Jars.All)
                if (jar.Placed && !views.ContainsKey(jar) && (next == null || jar.seat < next.seat)) next = jar;
            if (next == null) return;
            var view = views[next] = new JarView(Game.tank, next.sim, next.props, next.slots); // 한 프레임에 하나씩 만든다.
            view.root.SetPositionAndRotation(SeatPoint(next.seat), table.rotation);
            view.MakeSolid();
        }
    }
}
