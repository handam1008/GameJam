using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace TinyWorld
{
    public enum TankTool { Move, Collect, Dig, Suck, Smooth, Pour, Place }

    [RequireComponent(typeof(VivariumTank))]
    public class TankEditor : MonoBehaviour
    {
        class Snapshot
        {
            public float[][] sim;
            public readonly float[] spent = new float[Materials.Count];
            public PropData prop;
            public int propsSpent;
            public List<PlacedProp> props;
        }

        const float UnitVolume = 0.4f;
        const int MaxUndo = 25;
        const float MinBrush = 0.3f, MaxBrush = 2.4f;
        const float MinScale = 0.4f, MaxScale = 2.2f;
        const float LiftStep = 0.1f, DragStart = 0.08f;

        static readonly int BaseColor = Shader.PropertyToID("_BaseColor"), Emission = Shader.PropertyToID("_EmissionColor");

        public LineRenderer ring;
        public Renderer stream;
        public Material waterStream, honeyStream;

        public TankTool Tool { get; private set; } = TankTool.Pour;
        public Mat Material { get; private set; } = Mat.Soil;
        public PropData Prop { get; private set; }
        public PlacedProp Held { get; private set; }
        public PlacedProp Selected { get; private set; }
        public float Brush { get; private set; } = 0.9f;
        public int UndoCount => undo.Count;
        public CreatureInstance Focused { get; private set; }

        readonly List<Snapshot> undo = new List<Snapshot>();
        VivariumTank tank;
        Transform ghost;
        float yaw = 25f, pitch = 38f, distance = 16f, reach = 16f, ghostYaw, ghostScale = 1f, ghostLift, effectTime;
        float closeDistance = 4f;
        Vector3 lookAt = Vector3.up * 1.2f;
        Vector3 grabbedAt, grabOffset;
        bool stroking, moved;

        TankSim Sim => tank.Sim;
        Vivarium Vivarium => GameManager.Instance.Vivarium;
        bool UsesBrush => Tool == TankTool.Dig || Tool == TankTool.Suck || Tool == TankTool.Smooth || Tool == TankTool.Pour;

        void Awake() => tank = GetComponent<VivariumTank>();

        public void ResetView()
        {
            distance = Sim.size * 2.1f;
            reach = distance * 1.3f;
            lookAt = Vector3.up * 1.2f;
            Focused = null;
        }

        public void Select(TankTool tool)
        {
            Cancel();
            Tool = tool;
        }

        public void Select(Mat material)
        {
            Select(TankTool.Pour);
            Material = material;
        }

        public void Select(PropData prop)
        {
            Select(TankTool.Place);
            Prop = prop;
            ghostScale = 1f;
            ghostLift = 0f;
            ghost = tank.CreateModel(prop);
            ghost.gameObject.SetActive(false);
        }

        public void Focus(CreatureInstance creature)
        {
            if (creature != null && tank.ViewOf(creature) == null) return;
            Focused = creature;
            Cancel();
            if (creature == null) return;
            closeDistance = 1.6f + tank.ViewOf(creature).localScale.x * creature.species.height * 3.4f;
            Sfx.Play(Sound.Page, 0.5f, 0f, 1.3f);
        }

        public void Cancel()
        {
            Held = Selected = null;
            stroking = false;
            if (ghost != null) Destroy(ghost.gameObject);
            ghost = null;
            ring.gameObject.SetActive(false);
            stream.gameObject.SetActive(false);
        }

        public void ClearUndo() => undo.Clear();
        public void SetBrush(float radius) => Brush = Mathf.Clamp(radius, MinBrush, MaxBrush);

        void Update()
        {
            var mouse = Mouse.current;
            var keyboard = Keyboard.current;
            if (!GameManager.Instance.VivariumOpen || mouse == null || keyboard == null) return;
            if (Tool == TankTool.Place && ghost == null) Select(Prop);

            if (Focused != null && tank.ViewOf(Focused) == null) Focused = null;
            bool overUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
            float wheel = overUi ? 0f : mouse.scroll.ReadValue().y;
            bool shift = keyboard.leftShiftKey.isPressed;
            Orbit(mouse, keyboard, overUi, shift && Focused == null ? 0f : wheel);

            var pointer = GameManager.Instance.view.GetComponent<Camera>().ScreenPointToRay(mouse.position.ReadValue());
            pointer = new Ray(transform.InverseTransformPoint(pointer.origin), transform.InverseTransformDirection(pointer.direction));
            if (mouse.leftButton.wasPressedThisFrame && !overUi)
            {
                var clicked = tank.PickResident(pointer);
                if (clicked != null || Focused != null) { Focus(clicked); return; }
            }
            if (Focused != null) return;
            UseTool(mouse, keyboard, pointer, overUi, wheel, shift);
        }

        void UseTool(Mouse mouse, Keyboard keyboard, Ray ray, bool overUi, float wheel, bool shift)
        {
            if (keyboard.zKey.wasPressedThisFrame) Undo();
            if (keyboard.rKey.wasPressedThisFrame) Turn(30f);
            if (keyboard.tKey.wasPressedThisFrame) Raise(LiftStep);
            if (keyboard.gKey.wasPressedThisFrame) Raise(-LiftStep);
            if (keyboard.vKey.wasPressedThisFrame) Duplicate();
            if (shift && Mathf.Abs(wheel) > 0.01f) Resize(wheel > 0f ? 1.1f : 0.9f);
            if (keyboard.leftBracketKey.wasPressedThisFrame) SetBrush(Brush - 0.15f);
            if (keyboard.rightBracketKey.wasPressedThisFrame) SetBrush(Brush + 0.15f);

            bool hit = Raycast(ray, out var point) && !overUi;
            bool pressed = mouse.leftButton.wasPressedThisFrame && hit, holding = mouse.leftButton.isPressed;

            stream.gameObject.SetActive(false);
            ring.gameObject.SetActive(false);
            if (hit && UsesBrush) DrawRing(point.x, point.z, Brush, Palette.Cream);
            if (ghost != null) DrawGhost(point, hit);

            if (UsesBrush)
            {
                if (pressed) { Remember(); stroking = true; }
                if (!holding) stroking = false;
                if (stroking && hit) Stroke(point.x, point.z, Mathf.Min(Time.deltaTime, 0.05f));
            }
            else if (Tool == TankTool.Place)
            {
                if (pressed && Place(Prop, point.x, point.z, ghostYaw, ghostScale, Prop.floats ? 0f : ghostLift)) ghostYaw = Random.Range(0f, 360f);
            }
            else
            {
                if (pressed) Grab(PickProp(ray), point);
                if (Held != null) Drag(point, hit, holding);
                if (Selected != null) DrawRing(Selected.x, Selected.z, Decor.Radius(Selected.data, Selected.scale) + 0.08f, moved && Held != null && Crowded(Held) ? Palette.Danger : Palette.Gold);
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
            float zoom = Mathf.Abs(wheel) > 0.01f ? wheel > 0f ? 0.9f : 1.1f : 1f;
            var goal = Vector3.up * 1.2f;
            float length = distance = Mathf.Clamp(distance * (Focused == null ? zoom : 1f), 5f, Sim.size * 3f);
            if (Focused != null)
            {
                var view = tank.ViewOf(Focused);
                goal = view.localPosition + Vector3.up * (Focused.species.height * 0.5f * view.localScale.x);
                length = closeDistance = Mathf.Clamp(closeDistance * zoom, 1.2f, 8f);
            }
            float ease = 1f - Mathf.Exp(-7f * Time.deltaTime);
            lookAt = Vector3.Lerp(lookAt, goal, ease);
            reach = Mathf.Lerp(reach, length, ease);
            var rotation = Quaternion.Euler(Focused != null ? Mathf.Min(pitch, 32f) : pitch, yaw, 0f);
            GameManager.Instance.view.transform.SetPositionAndRotation(transform.position + lookAt + rotation * Vector3.back * reach, rotation);
        }

        void Resize(float factor)
        {
            if (UsesBrush) SetBrush(Brush * factor);
            else if (Tool == TankTool.Place) ghostScale = Mathf.Clamp(ghostScale * factor, MinScale, MaxScale);
            else if (Selected != null)
            {
                float scale = Mathf.Clamp(Selected.scale * factor, MinScale, MaxScale);
                if (factor > 1f && Decor.Overlaps(Vivarium.Props, Selected.data, Selected.x, Selected.z, scale, Selected.lift, Selected))
                {
                    GameUI.Instance.Toast("옆에 자리가 없습니다");
                    return;
                }
                if (Held == null) Remember();
                Selected.scale = scale;
            }
        }

        void Turn(float degrees)
        {
            ghostYaw += degrees;
            if (Selected == null) return;
            if (Held == null) Remember();
            Selected.yaw += degrees;
        }

        void Raise(float amount)
        {
            var data = Tool == TankTool.Place ? Prop : Selected?.data;
            if (data == null) return;
            if (data.floats) { GameUI.Instance.Toast("물에 뜨는 것은 높이를 바꿀 수 없습니다"); return; }
            if (Tool == TankTool.Place) { ghostLift = Mathf.Clamp(ghostLift + amount, Decor.MinLift, Decor.MaxLift); return; }
            if (Held == null) Remember();
            Selected.lift = Mathf.Clamp(Selected.lift + amount, Decor.MinLift, Decor.MaxLift);
        }

        void Duplicate()
        {
            var source = Selected;
            if (source == null) return;
            if (Vivarium.CountOf(source.data) < 1) { GameUI.Instance.Toast("가방에 남은 것이 없습니다"); return; }
            Select(source.data);
            ghostScale = source.scale;
            ghostYaw = source.yaw;
            ghostLift = source.lift;
        }

        bool Crowded(PlacedProp p) => Decor.Overlaps(Vivarium.Props, p.data, p.x, p.z, p.scale, p.lift, p);

        void DrawRing(float centerX, float centerZ, float radius, Color color)
        {
            ring.gameObject.SetActive(true);
            ring.material.SetColor(BaseColor, color);
            ring.material.SetColor(Emission, color.linear * 0.6f);
            for (int i = 0; i < ring.positionCount; i++)
            {
                float a = i * Mathf.PI * 2f / ring.positionCount;
                float x = Mathf.Clamp(centerX + Mathf.Cos(a) * radius, -tank.Half, tank.Half), z = Mathf.Clamp(centerZ + Mathf.Sin(a) * radius, -tank.Half, tank.Half);
                ring.SetPosition(i, new Vector3(x, Sim.Surface(x, z) + 0.06f, z));
            }
        }

        void DrawGhost(Vector3 p, bool hit)
        {
            bool ready = hit && Vivarium.CountOf(Prop) > 0;
            float lift = Prop.floats ? 0f : ghostLift, x = Mathf.Clamp(p.x, -tank.Inner, tank.Inner), z = Mathf.Clamp(p.z, -tank.Inner, tank.Inner);
            ghost.gameObject.SetActive(ready);
            if (ready) DrawRing(x, z, Decor.Radius(Prop, ghostScale), Decor.Overlaps(Vivarium.Props, Prop, x, z, ghostScale, lift, null) ? Palette.Danger : Palette.Heal);
            ghost.localPosition = new Vector3(x, tank.RestHeight(Prop, x, z, ghostScale) + lift + 0.08f, z);
            ghost.localEulerAngles = Vector3.up * ghostYaw;
            ghost.localScale = Vector3.one * Prop.tankScale * ghostScale * (1f + Mathf.Sin(Time.time * 6f) * 0.03f);
        }

        bool Raycast(Ray ray, out Vector3 p)
        {
            float length = distance + Sim.size * 2f;
            for (float d = 0f; d < length; d += 0.08f)
            {
                p = ray.GetPoint(d);
                if (Mathf.Abs(p.x) > tank.Half || Mathf.Abs(p.z) > tank.Half) continue;
                if (p.y <= Sim.Surface(p.x, p.z)) return p.y > -0.3f;
            }
            p = default;
            return false;
        }

        PlacedProp PickProp(Ray ray)
        {
            PlacedProp best = null;
            float bestScore = float.MaxValue;
            foreach (var p in Vivarium.Props)
            {
                var center = tank.ViewOf(p).localPosition + Vector3.up * (p.data.tree ? 0.9f : 0.3f) * p.scale;
                float along = Vector3.Dot(center - ray.origin, ray.direction), off = Vector3.Cross(ray.direction, center - ray.origin).magnitude;
                float score = off + along * 0.2f;
                if (off > (p.data.tree ? 0.8f : 0.45f) * Mathf.Max(0.6f, p.scale) || along < 0f || score >= bestScore) continue;
                bestScore = score;
                best = p;
            }
            return best;
        }

        void Grab(PlacedProp p, Vector3 point)
        {
            Selected = p;
            if (p == null) return;
            if (Tool == TankTool.Collect) { Remember(); Collect(p); return; }
            Held = p;
            moved = false;
            grabbedAt = new Vector3(p.x, 0f, p.z);
            grabOffset = grabbedAt - point;
            Sfx.Play(Sound.Click, 0.5f);
        }

        void Drag(Vector3 point, bool hit, bool holding)
        {
            if (!holding)
            {
                if (moved) Drop();
                Held = null;
                return;
            }
            if (!hit) return;
            var to = point + grabOffset;
            if (!moved)
            {
                if (new Vector2(to.x - grabbedAt.x, to.z - grabbedAt.z).magnitude < DragStart) return;
                Remember();
                moved = true;
            }
            Held.x = Mathf.Clamp(to.x, -tank.Inner, tank.Inner);
            Held.z = Mathf.Clamp(to.z, -tank.Inner, tank.Inner);
            tank.Settle(Held, 1f);
            tank.ViewOf(Held).localPosition += Vector3.up * 0.25f;
        }

        void Drop()
        {
            if (!Crowded(Held)) { Fx.Burst(tank.ViewOf(Held).position, Palette.Path, 8, 2f); return; }
            Held.x = grabbedAt.x;
            Held.z = grabbedAt.z;
            GameUI.Instance.Toast("다른 것과 겹칩니다");
            Sfx.Play(Sound.Deny, 0.5f);
        }

        public void Remember()
        {
            undo.Add(new Snapshot { sim = Sim.Snapshot(), props = Vivarium.Props.Select(p => p.Copy()).ToList() });
            if (undo.Count > MaxUndo) undo.RemoveAt(0);
        }

        void Spend(Mat mat, float units)
        {
            Vivarium.Give(mat, -units);
            if (undo.Count > 0) undo[undo.Count - 1].spent[(int)mat] += units;
        }

        void Spend(PropData prop, int count)
        {
            Vivarium.Give(prop, -count);
            undo[undo.Count - 1].prop = prop;
            undo[undo.Count - 1].propsSpent = count;
        }

        public void Undo()
        {
            if (undo.Count == 0) { GameUI.Instance.Toast("되돌릴 작업이 없습니다"); return; }
            var last = undo[undo.Count - 1];
            undo.RemoveAt(undo.Count - 1);
            Held = Selected = null;
            stroking = false;
            Sim.Restore(last.sim);
            for (int i = 0; i < Materials.Count; i++) Vivarium.Give((Mat)i, last.spent[i]);
            if (last.prop != null) Vivarium.Give(last.prop, last.propsSpent);
            foreach (var p in Vivarium.Props.ToList()) tank.Remove(p);
            foreach (var p in last.props) tank.Spawn(p);
            Sfx.Play(Sound.Click);
        }

        public void Stroke(float x, float z, float dt)
        {
            float volume = (0.9f + 2.2f * Brush * Brush) * dt;
            bool effect = (effectTime += dt) > 0.05f;
            if (effect) effectTime = 0f;
            var at = transform.TransformPoint(new Vector3(x, Sim.Surface(x, z), z));
            switch (Tool)
            {
                case TankTool.Dig:
                    var dug = Sim.Dig(x, z, Brush, volume * 1.3f);
                    Spend(Mat.Stone, -dug[TankSim.Stone] / UnitVolume);
                    Spend(Mat.Soil, -dug[TankSim.Soil] / UnitVolume);
                    Spend(Mat.Sand, -dug[TankSim.Sand] / UnitVolume);
                    if (effect) Fx.Burst(at, Palette.Wood, 2, 2.5f);
                    break;
                case TankTool.Suck:
                    var sucked = Sim.Suck(x, z, Brush, volume * 1.8f);
                    Spend(Mat.Water, -sucked.x / UnitVolume);
                    Spend(Mat.Honey, -sucked.y / UnitVolume);
                    if (effect && sucked.x + sucked.y > 0f) Fx.Burst(at, Materials.Color(sucked.x > sucked.y ? Mat.Water : Mat.Honey), 2, 2.5f);
                    break;
                case TankTool.Smooth:
                    Sim.Smooth(x, z, Brush);
                    break;
                default:
                    Pour(x, z, volume, at, effect);
                    break;
            }
        }

        void Pour(float x, float z, float volume, Vector3 at, bool effect)
        {
            float have = Vivarium.Mats[(int)Material];
            Color color = Materials.Color(Material);
            if (Material == Mat.Fiber)
            {
                int seeded = Sim.Seed(x, z, Brush, Mathf.Min(6, Mathf.FloorToInt(have * 12f)));
                Spend(Mat.Fiber, seeded / 12f);
                if (effect && seeded > 0) Fx.Burst(at, color, 2, 2f);
                return;
            }
            if (have < 0.02f)
            {
                if (effect) GameUI.Instance.Toast($"{Materials.Name(Material)}이(가) 부족합니다. 밖에서 E로 모으세요");
                return;
            }
            bool liquid = Material == Mat.Water || Material == Mat.Honey;
            float put = Sim.Add(Target(Material), x, z, liquid ? Brush * 0.6f : Brush, Mathf.Min(volume, have * UnitVolume));
            Spend(Material, put / UnitVolume);
            if (put <= 0f)
            {
                if (effect) GameUI.Instance.Toast("벽 높이까지 가득 찼습니다");
                return;
            }
            if (liquid)
            {
                const float height = 2.6f;
                float width = 0.12f + Brush * 0.1f;
                stream.gameObject.SetActive(true);
                stream.sharedMaterial = Material == Mat.Water ? waterStream : honeyStream;
                stream.transform.localPosition = new Vector3(x, Sim.Surface(x, z) + height / 2f, z);
                stream.transform.localScale = new Vector3(width, height, width);
            }
            if (effect) Fx.Burst(liquid ? at : at + Vector3.up * 0.8f, color, 2, liquid ? 2.4f : 1.2f);
        }

        static int Target(Mat mat)
        {
            switch (mat)
            {
                case Mat.Stone: return TankSim.Stone;
                case Mat.Soil: return TankSim.Soil;
                case Mat.Sand: return TankSim.Sand;
                case Mat.Water: return 3;
                default: return 4;
            }
        }

        public bool Place(PropData prop, float x, float z, float yaw, float scale, float lift = 0f)
        {
            if (Vivarium.CountOf(prop) < 1)
            {
                GameUI.Instance.Toast($"{prop.displayName}이(가) 없습니다. 밖에서 잠자리채로 담아 오세요");
                return false;
            }
            x = Mathf.Clamp(x, -tank.Inner, tank.Inner);
            z = Mathf.Clamp(z, -tank.Inner, tank.Inner);
            if (Decor.Overlaps(Vivarium.Props, prop, x, z, scale, lift, null))
            {
                GameUI.Instance.Toast("다른 것과 겹칩니다");
                Sfx.Play(Sound.Deny, 0.5f);
                return false;
            }
            Remember();
            Spend(prop, 1);
            var p = new PlacedProp
            {
                data = prop,
                x = x,
                z = z,
                yaw = yaw,
                lift = lift,
                scale = scale,
                growth = 0.25f
            };
            tank.Spawn(p);
            if (Sim.WaterDepth(p.x, p.z) > 0.1f) Sim.Ripple(p.x, p.z, 0.25f);
            Fx.Burst(tank.ViewOf(p).position + Vector3.up * 0.2f, Palette.Path, 10, 2.4f);
            Sfx.Play(Sound.Summon, 0.5f);
            GameManager.Instance.OnPropPlaced(prop);
            return true;
        }

        public void Collect(PlacedProp p)
        {
            if (Selected == p) Selected = null;
            tank.Remove(p);
            Spend(p.data, -1);
            Sfx.Play(Sound.Recall, 0.5f);
        }
    }
}
