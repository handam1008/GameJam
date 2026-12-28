using System.Linq;
using TinyWorld;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace VivariumPlus
{
    /// <summary>
    /// 꾸미기 조작. 붓기·파기·되돌리기의 실제 처리는 RYU의 TankEditor에 맡기고,
    /// 고르기, 미리보기, 겹침 검사, 높이 조절을 더한다. TankEditor의 Update는 꺼 둔다.
    /// </summary>
    public class DecorEditor
    {
        static readonly Color Good = Palette.Heal, Bad = Palette.Danger, Chosen = Palette.Gold;

        readonly VivariumTank tank;
        readonly TankEditor basic;
        readonly Camera camera;
        readonly Material ringMaterial;
        Transform ghost;
        PropData ghostOf;
        float yaw = 25f, pitch = 38f, distance, ghostYaw, ghostScale = 1f, ghostLift;
        float grabX, grabZ, homeX, homeZ;
        float aside;
        bool stroking, dragging, moved;

        public PlacedProp Selected { get; private set; }
        public bool Locked;

        static Vivarium Home => GameManager.Instance.Vivarium;
        TankSim Sim => tank.Sim;
        bool UsesBrush => basic.Tool == TankTool.Dig || basic.Tool == TankTool.Suck || basic.Tool == TankTool.Smooth || basic.Tool == TankTool.Pour;

        public DecorEditor(VivariumTank tank, Camera camera)
        {
            this.tank = tank;
            this.camera = camera;
            basic = tank.Editor;
            basic.enabled = false;
            // 원래 재질은 항상 하얗게 빛나서 고른 색이 보이지 않는다. 복사본에 색을 준다.
            ringMaterial = new Material(basic.ring.sharedMaterial);
            basic.ring.sharedMaterial = ringMaterial;
        }

        public void Opened()
        {
            distance = Sim.size * 2.1f;
            aside = 0f;
        }

        public void Closed()
        {
            stroking = dragging = false;
            Selected = null;
            DropGhost();
        }

        void DropGhost()
        {
            if (ghost != null) Object.Destroy(ghost.gameObject);
            ghost = null;
            ghostOf = null;
        }

        public void Update()
        {
            var mouse = Mouse.current;
            var keyboard = Keyboard.current;
            if (mouse == null || keyboard == null) return;
            if (Selected != null && (!Home.Props.Contains(Selected) || basic.Tool != TankTool.Move)) { Selected = null; dragging = false; }

            bool overUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
            float wheel = overUi ? 0f : mouse.scroll.ReadValue().y;
            bool shift = keyboard.leftShiftKey.isPressed;
            Orbit(mouse, keyboard, overUi, shift ? 0f : wheel);
            basic.stream.gameObject.SetActive(false);
            basic.ring.gameObject.SetActive(false);
            if (Locked) { stroking = dragging = false; DropGhost(); return; }

            Keys(keyboard, shift ? wheel : 0f);
            var ray = camera.ScreenPointToRay(mouse.position.ReadValue());
            ray = new Ray(tank.transform.InverseTransformPoint(ray.origin), tank.transform.InverseTransformDirection(ray.direction));
            bool hit = Raycast(ray, out var point) && !overUi;
            bool pressed = mouse.leftButton.wasPressedThisFrame && !overUi, holding = mouse.leftButton.isPressed;

            if (basic.Tool != TankTool.Place) DropGhost();
            if (UsesBrush) Brush(point, hit, pressed, holding);
            else if (basic.Tool == TankTool.Place) Preview(point, hit, pressed);
            else if (basic.Tool == TankTool.Collect) { if (pressed) { Selected = Pick(ray); CollectSelected(); } }
            else Move(ray, point, hit, pressed, holding);
        }

        void Keys(Keyboard keyboard, float resize)
        {
            if (keyboard.zKey.wasPressedThisFrame) basic.Undo();
            if (keyboard.leftBracketKey.wasPressedThisFrame) basic.SetBrush(basic.Brush - 0.15f);
            if (keyboard.rightBracketKey.wasPressedThisFrame) basic.SetBrush(basic.Brush + 0.15f);
            if (keyboard.qKey.wasPressedThisFrame) Turn(-15f);
            if (keyboard.eKey.wasPressedThisFrame) Turn(15f);
            if (keyboard.rKey.wasPressedThisFrame) Turn(45f);
            if (keyboard.tKey.wasPressedThisFrame) Lift(0.1f);
            if (keyboard.gKey.wasPressedThisFrame) Lift(-0.1f);
            if (keyboard.xKey.wasPressedThisFrame || keyboard.deleteKey.wasPressedThisFrame) CollectSelected();
            if (keyboard.vKey.wasPressedThisFrame) DuplicateSelected();
            if (Mathf.Abs(resize) > 0.01f)
            {
                if (UsesBrush) basic.SetBrush(basic.Brush * (resize > 0f ? 1.1f : 0.9f));
                else Resize(resize > 0f ? 1.1f : 0.9f);
            }
        }

        bool Placing => basic.Tool == TankTool.Place;

        public void Turn(float degrees)
        {
            if (Placing) ghostYaw += degrees;
            else if (Selected != null) { basic.Remember(); Selected.yaw += degrees; }
        }

        public void Resize(float factor)
        {
            if (Placing) { ghostScale = Mathf.Clamp(ghostScale * factor, 0.4f, 2.2f); return; }
            if (Selected == null) return;
            float scale = Mathf.Clamp(Selected.scale * factor, 0.4f, 2.2f);
            if (Mathf.Approximately(scale, Selected.scale)) return;
            if (factor > 1f && Decor.Overlap(Home.Props, Selected.data, Selected.x, Selected.z, scale, LiftOf(Selected), Selected) != null)
            {
                GameUI.Instance.Toast("옆에 자리가 없어 더 키울 수 없습니다");
                return;
            }
            basic.Remember();
            Selected.scale = scale;
        }

        public void Lift(float amount)
        {
            if (Placing) { ghostLift = Mathf.Clamp(ghostLift + amount, Decor.MinLift, Decor.MaxLift); return; }
            if (Selected == null) return;
            if (Selected.data.floats) { GameUI.Instance.Toast("물에 뜨는 것은 높이를 바꿀 수 없습니다"); return; }
            float lift = Mathf.Clamp(LiftOf(Selected) + amount, Decor.MinLift, Decor.MaxLift);
            if (Mathf.Approximately(lift, LiftOf(Selected))) return;
            basic.Remember();
            Selected = Raised(Selected, lift);
        }

        public void CollectSelected()
        {
            if (Selected == null) return;
            basic.Remember();
            basic.Collect(Selected);
            Selected = null;
            dragging = false;
        }

        public void DuplicateSelected()
        {
            if (Selected == null) return;
            var p = Selected;
            if (Home.CountOf(p.data) < 1) { GameUI.Instance.Toast($"{p.data.displayName}: 가방에 남은 것이 없습니다"); return; }
            float lift = LiftOf(p);
            basic.Select(p.data);
            MakeGhost();
            ghostScale = p.scale;
            ghostYaw = p.yaw;
            ghostLift = lift;
        }

        static float LiftOf(PlacedProp p) => (p as DecorProp)?.lift ?? 0f;

        PlacedProp Raised(PlacedProp p, float lift)
        {
            var decor = DecorProp.From(p);
            decor.lift = lift;
            if (decor == p) return p;
            tank.Remove(p);
            tank.Spawn(decor);
            return decor;
        }

        void Brush(Vector3 point, bool hit, bool pressed, bool holding)
        {
            if (hit) Ring(point.x, point.z, basic.Brush, Palette.Cream);
            if (pressed && hit) { basic.Remember(); stroking = true; }
            if (!holding) stroking = false;
            if (stroking && hit) basic.Stroke(point.x, point.z, Mathf.Min(Time.deltaTime, 0.05f));
        }

        void MakeGhost()
        {
            DropGhost();
            ghostOf = basic.Prop;
            ghost = tank.CreateModel(ghostOf);
            ghostScale = 1f;
            ghostLift = 0f;
        }

        void Preview(Vector3 point, bool hit, bool pressed)
        {
            if (ghost == null || ghostOf != basic.Prop) MakeGhost();
            var data = basic.Prop;
            bool have = Home.CountOf(data) > 0;
            ghost.gameObject.SetActive(hit && have);
            if (!hit) return;
            float x = Mathf.Clamp(point.x, -tank.Inner, tank.Inner), z = Mathf.Clamp(point.z, -tank.Inner, tank.Inner);
            float lift = data.floats ? 0f : ghostLift;
            bool blocked = Decor.Overlap(Home.Props, data, x, z, ghostScale, lift, null) != null;
            ghost.localPosition = new Vector3(x, tank.RestHeight(data, x, z, ghostScale) + lift + 0.05f, z);
            ghost.localEulerAngles = Vector3.up * ghostYaw;
            ghost.localScale = Vector3.one * data.tankScale * ghostScale;
            if (have) Ring(x, z, Decor.Radius(data, ghostScale), blocked ? Bad : Good);
            if (!pressed) return;
            if (blocked && have) { GameUI.Instance.Toast("다른 것과 겹칩니다"); Sfx.Play(Sound.Deny, 0.5f); return; }
            if (!basic.Place(data, x, z, ghostYaw, ghostScale)) return;
            if (lift != 0f) Raised(Home.Props[Home.Props.Count - 1], lift);
            ghostYaw = Random.Range(0, 24) * 15f;
        }

        void Move(Ray ray, Vector3 point, bool hit, bool pressed, bool holding)
        {
            if (pressed)
            {
                Selected = Pick(ray);
                dragging = Selected != null && hit;
                moved = false;
                if (dragging)
                {
                    homeX = Selected.x; homeZ = Selected.z;
                    grabX = Selected.x - point.x; grabZ = Selected.z - point.z;
                    Sfx.Play(Sound.Click, 0.5f);
                }
            }
            bool blocked = false;
            if (dragging)
            {
                float x = Mathf.Clamp(point.x + grabX, -tank.Inner, tank.Inner), z = Mathf.Clamp(point.z + grabZ, -tank.Inner, tank.Inner);
                if (holding && hit)
                {
                    if (!moved && new Vector2(x - homeX, z - homeZ).magnitude > 0.08f) { basic.Remember(); moved = true; }
                    if (moved) { Selected.x = x; Selected.z = z; }
                }
                blocked = moved && Decor.Overlap(Home.Props, Selected.data, Selected.x, Selected.z, Selected.scale, LiftOf(Selected), Selected) != null;
                if (!holding)
                {
                    dragging = false;
                    if (blocked)
                    {
                        Selected.x = homeX; Selected.z = homeZ;
                        blocked = false;
                        GameUI.Instance.Toast("다른 것과 겹쳐서 제자리로 돌렸습니다");
                    }
                    else if (moved) Fx.Burst(tank.ViewOf(Selected).position, Palette.Path, 8, 2f);
                }
            }
            if (Selected != null) Ring(Selected.x, Selected.z, Decor.Radius(Selected.data, Selected.scale) + 0.08f, blocked ? Bad : Chosen);
        }

        /// <summary>VivariumTank가 매 프레임 바닥에 붙여 놓은 뒤 높이를 다시 준다.</summary>
        public void ApplyLift()
        {
            foreach (var p in Home.Props)
            {
                if (!(p is DecorProp d) || d.lift == 0f || d.data.floats) continue;
                var view = tank.ViewOf(p);
                var at = view.localPosition;
                at.y = tank.RestHeight(p.data, p.x, p.z, p.scale) + d.lift;
                view.localPosition = at;
            }
        }

        void Orbit(Mouse mouse, Keyboard keyboard, bool overUi, float wheel)
        {
            if (mouse.rightButton.isPressed && !overUi)
            {
                var delta = mouse.delta.ReadValue();
                yaw += delta.x * 0.25f;
                pitch -= delta.y * 0.2f;
            }
            yaw += ((keyboard.aKey.isPressed ? 1f : 0f) - (keyboard.dKey.isPressed ? 1f : 0f)) * 90f * Time.deltaTime;
            pitch += ((keyboard.wKey.isPressed ? 1f : 0f) - (keyboard.sKey.isPressed ? 1f : 0f)) * 60f * Time.deltaTime;
            pitch = Mathf.Clamp(pitch, 6f, 86f);
            // 오른쪽에 넓은 창이 열리면 비바리움을 왼쪽으로 비켜 글자와 겹치지 않게 한다.
            aside = Mathf.MoveTowards(aside, Locked ? 1f : 0f, 4f * Time.deltaTime);
            float k = Mathf.SmoothStep(0f, 1f, aside), far = distance * (1f + 0.4f * k);
            if (Mathf.Abs(wheel) > 0.01f) distance = Mathf.Clamp(distance * (wheel > 0f ? 0.9f : 1.1f), 5f, Sim.size * 3f);
            var rotation = Quaternion.Euler(pitch, yaw, 0f);
            camera.transform.SetPositionAndRotation(tank.transform.position + Vector3.up * 1.2f + rotation * new Vector3(far * 0.055f * k, 0f, -far), rotation);
        }

        void Ring(float x, float z, float radius, Color color)
        {
            var ring = basic.ring;
            ring.gameObject.SetActive(true);
            ringMaterial.SetColor("_BaseColor", color);
            ringMaterial.SetColor("_EmissionColor", color.linear * 0.6f);
            for (int i = 0; i < ring.positionCount; i++)
            {
                float a = i * Mathf.PI * 2f / ring.positionCount;
                float px = Mathf.Clamp(x + Mathf.Cos(a) * radius, -tank.Half, tank.Half), pz = Mathf.Clamp(z + Mathf.Sin(a) * radius, -tank.Half, tank.Half);
                ring.SetPosition(i, new Vector3(px, Sim.Surface(px, pz) + 0.06f, pz));
            }
        }

        bool Raycast(Ray ray, out Vector3 p)
        {
            float length = distance * 1.4f + Sim.size * 2f;
            for (float d = 0f; d < length; d += 0.08f)
            {
                p = ray.GetPoint(d);
                if (Mathf.Abs(p.x) > tank.Half || Mathf.Abs(p.z) > tank.Half) continue;
                if (p.y <= Sim.Surface(p.x, p.z)) return p.y > -0.3f;
            }
            p = default;
            return false;
        }

        /// <summary>보이는 모델의 상자에 맞은 것 중 가장 가까운 것.</summary>
        PlacedProp Pick(Ray local)
        {
            var ray = new Ray(tank.transform.TransformPoint(local.origin), tank.transform.TransformDirection(local.direction));
            PlacedProp best = null;
            float nearest = float.MaxValue;
            foreach (var p in Home.Props)
                foreach (var r in tank.ViewOf(p).GetComponentsInChildren<MeshRenderer>())
                    if (r.bounds.IntersectRay(ray, out float d) && d < nearest) { nearest = d; best = p; }
            return best;
        }
    }
}
