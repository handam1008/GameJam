using UnityEngine;
using UnityEngine.InputSystem;

namespace TinyPalworld
{
    /// <summary>3인칭 이동, 카메라, 공격, 그물 투척.</summary>
    public class Player : MonoBehaviour
    {
        public float hp = 100;
        public const float MaxHp = 100;
        public Creature aimed;      // 조준 중인 생물
        public float yaw, pitch = 16;
        public Camera cam;
        public Transform back;      // 비바리움을 메는 자리
        public string interact = "";

        CharacterController cc;
        Transform model, hand, legL, legR;
        float vy, atkT, swingT = -1, netT, safeT, animT, shake, camDist = 6.5f;
        Vector3 aimPoint;
        bool hitDone;
        float digT;

        WeaponDef Weapon => Db.Weapons[Game.I.weapon];

        public static Player Create(Camera cam)
        {
            var go = new GameObject("Player") { layer = 2 }; // Ignore Raycast: 카메라 충돌에서 제외
            go.transform.position = new Vector3(0, 0.2f, -11);
            var p = go.AddComponent<Player>();
            p.cam = cam;
            p.cc = go.AddComponent<CharacterController>();
            p.cc.height = 1.7f; p.cc.radius = 0.35f; p.cc.center = Vector3.up * 0.87f; p.cc.stepOffset = 0.4f; p.cc.slopeLimit = 55;
            p.model = Shapes.PlayerBody(go.transform);
            foreach (var t in p.model.GetComponentsInChildren<Transform>())
            {
                if (t.name == "LegL") p.legL = t;
                if (t.name == "LegR") p.legR = t;
            }
            p.back = new GameObject("Back").transform;
            p.back.SetParent(p.model, false);
            p.back.localPosition = new Vector3(0, 0.6f, -0.22f);
            p.hand = new GameObject("Hand").transform;
            p.hand.SetParent(go.transform, false);
            p.hand.localPosition = new Vector3(0.45f, 0.85f, 0.25f);
            return p;
        }

        public void ShowWeapon()
        {
            foreach (Transform c in hand) Destroy(c.gameObject);
            Shapes.Weapon(Weapon.id, hand);
        }

        public void Teleport(Vector3 p)
        {
            cc.enabled = false; transform.position = p; cc.enabled = true; vy = 0;
        }

        public void TakeDamage(float dmg, Creature from)
        {
            if (!Game.I.PlayerVulnerable) return;
            hp -= Mathf.Round(dmg);
            safeT = 6; shake = 0.35f;
            Sfx.Play("hurt");
            Game.I.ui.Hurt();
            Game.I.ui.Popup(transform.position + Vector3.up * 2, "-" + Mathf.Round(dmg), "#FF5544");
            if (!Game.I.focus || !Game.I.focus.Alive) Game.I.focus = from;
            if (hp <= 0) Game.I.PlayerDown();
        }

        void Update()
        {
            float dt = Time.deltaTime;
            atkT -= dt; netT -= dt; safeT -= dt;
            if (safeT <= 0) hp = Mathf.Min(MaxHp, hp + 8 * dt);

            var move = Vector3.zero; bool jump = false, sprint = false;
            var kb = Keyboard.current; var mouse = Mouse.current;
            if (Game.I.mode == Mode.Play && kb != null && mouse != null)
            {
                if (Cursor.lockState == CursorLockMode.Locked)
                {
                    var d = mouse.delta.ReadValue();
                    yaw += d.x * 0.12f;
                    pitch = Mathf.Clamp(pitch - d.y * 0.1f, -25, 65);
                }
                if (kb.wKey.isPressed) move.z++;
                if (kb.sKey.isPressed) move.z--;
                if (kb.dKey.isPressed) move.x++;
                if (kb.aKey.isPressed) move.x--;
                sprint = kb.leftShiftKey.isPressed;
                jump = kb.spaceKey.wasPressedThisFrame;
                if (Cursor.lockState != CursorLockMode.Locked)
                {
                    if (mouse.leftButton.wasPressedThisFrame) { Game.I.LockCursor(true); atkT = 0.2f; }
                }
                else
                {
                    if (mouse.leftButton.isPressed) Attack();
                    if (mouse.rightButton.wasPressedThisFrame) ThrowNet();
                    float w = mouse.scroll.ReadValue().y;
                    if (Mathf.Abs(w) > 0.01f) Game.I.CycleWeapon(w > 0 ? 1 : -1);
                }
            }
            Interact(kb, dt);
            Move(move, sprint, jump, dt);
            Swing(dt);
        }

        /// <summary>E: 가까운 자연물을 채집하거나, 누르고 있으면 발밑의 흙·모래·물을 퍼 담습니다.</summary>
        void Interact(Keyboard kb, float dt)
        {
            interact = "";
            if (Game.I.mode != Mode.Play || kb == null) return;
            var n = Game.I.world.NearestNature(transform.position, Quaternion.Euler(0, yaw, 0) * Vector3.forward);
            var (mat, amount) = World.GroundMaterial(transform.position);
            interact = n != null ? $"[E] {n.def.name} 채집" : $"[E 누르기] {Db.MatNames[(int)mat]} 퍼 담기";
            if (n != null && kb.eKey.wasPressedThisFrame) { Harvest(n); digT = -0.4f; return; }
            if (!kb.eKey.isPressed) { digT = 0; return; }
            digT += dt;
            if (digT < 0.4f || n != null) return;
            digT = 0;
            Scoop(mat, amount);
        }

        public void Harvest(World.Nature n)
        {
            Game.I.world.Harvest(n);
            Game.I.bag[System.Array.IndexOf(Db.Props, n.def)]++;
            Game.I.harvested++;
            var at = n.t.position + Vector3.up;
            Game.I.ui.Popup(at, "+1 " + n.def.name, "#C8F0A0");
            if (n.def.bonus is (Mat, int) b) Game.I.AddMat(b.Item1, b.Item2, at + Vector3.up * 0.6f);
            Sfx.Play("pick");
            Gesture();
        }

        public void Scoop(Mat mat, int amount)
        {
            var at = transform.position + transform.forward * 0.8f + Vector3.up * 0.4f;
            Game.I.AddMat(mat, amount, at + Vector3.up);
            Burst.Spawn(at, Db.MatHex[(int)mat], 8, 3, 0.13f);
            Sfx.Play("pick");
            Gesture();
        }

        void Gesture() { if (swingT < 0) { swingT = 0; hitDone = true; } }

        public void Move(Vector3 input, bool sprint, bool jump, float dt)
        {
            var dir = Quaternion.Euler(0, yaw, 0) * Vector3.ClampMagnitude(input, 1);
            bool water = World.InWater(transform.position);
            float speed = water ? 3.8f : sprint ? 9.5f : 6f;
            float swimY = World.WaterY - 1.0f;
            if (water && transform.position.y <= swimY + 0.05f)
            {
                vy = Mathf.Clamp((swimY - transform.position.y) * 6, -1, 4); // 물 위에 떠 있기
                if (jump) vy = 5;
            }
            else if (cc.isGrounded) vy = jump ? 7.5f : -2;
            else vy -= 20 * dt;

            cc.Move((dir * speed + Vector3.up * vy) * dt);
            var flat = new Vector2(transform.position.x, transform.position.z);
            if (flat.magnitude > World.Radius) { flat = flat.normalized * World.Radius; Teleport(new Vector3(flat.x, transform.position.y, flat.y)); }
            if (transform.position.y < World.Height(transform.position) - 2) Teleport(World.Ground(transform.position) + Vector3.up * 0.2f);

            if (dir.sqrMagnitude > 0.01f && swingT < 0)
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), 12 * dt);
            animT += dt * (dir.sqrMagnitude > 0.01f ? speed * 1.7f : 0);
            float a = dir.sqrMagnitude > 0.01f ? Mathf.Sin(animT) * 38 : 0;
            if (legL) legL.localEulerAngles = new Vector3(a, 0, 0);
            if (legR) legR.localEulerAngles = new Vector3(-a, 0, 0);
            model.localPosition = Vector3.up * Mathf.Abs(Mathf.Sin(animT)) * (a == 0 ? 0 : 0.06f);
        }

        void FaceAim()
        {
            var d = (aimed ? aimed.transform.position : aimPoint) - transform.position; d.y = 0;
            if (d.sqrMagnitude > 0.1f) transform.rotation = Quaternion.LookRotation(d);
        }

        public void Attack()
        {
            if (atkT > 0) return;
            atkT = Weapon.cooldown;
            swingT = 0; hitDone = false;
            FaceAim();
            Sfx.Play("swing");
            if (Weapon.ranged) { hitDone = true; BubbleShot.Fire(hand.position + transform.forward * 0.5f, aimPoint, Weapon); }
        }

        void Swing(float dt)
        {
            if (swingT < 0) { hand.localRotation = Quaternion.Slerp(hand.localRotation, Quaternion.Euler(25, 0, -12), 12 * dt); return; }
            float len = Mathf.Min(Weapon.cooldown * 0.75f, 0.45f);
            swingT += dt / len;
            float k = Mathf.Clamp01(swingT);
            if (Weapon.ranged) hand.localRotation = Quaternion.Euler(85 - 25 * Mathf.Sin(k * Mathf.PI), 0, 0);
            else if (Weapon.id == "spear")
            {
                hand.localRotation = Quaternion.Euler(88, 0, 0);
                hand.localPosition = new Vector3(0.45f, 0.95f, 0.1f + Mathf.Sin(k * Mathf.PI) * 1.2f);
            }
            else hand.localRotation = Quaternion.Euler(Mathf.Lerp(-55, 125, k * k * (3 - 2 * k)), 0, Mathf.Lerp(-35, 35, k));

            if (!hitDone && k > 0.4f)
            {
                hitDone = true;
                bool any = false;
                foreach (var c in Game.I.world.wild.ToArray())
                {
                    if (!c || !c.Alive) continue;
                    var to = c.Center - (transform.position + Vector3.up * 0.8f);
                    float radius = c.pal.species.size * 0.5f;
                    if (Mathf.Abs(to.y) > 2.2f + radius) continue;
                    to.y = 0;
                    if (to.magnitude > Weapon.range + radius || Vector3.Angle(transform.forward, to) > 65) continue;
                    Game.I.PlayerHits(c, Weapon.damage);
                    any = true;
                }
                if (any) shake = Mathf.Max(shake, Weapon.damage > 20 ? 0.25f : 0.1f);
            }
            if (swingT >= 1) { swingT = -1; hand.localPosition = new Vector3(0.45f, 0.85f, 0.25f); }
        }

        public void ThrowNet()
        {
            if (netT > 0) return;
            if (Game.I.nets <= 0) { Game.I.ui.Toast("그물이 없습니다. Tab → 제작에서 풀씨 2개로 만드세요."); netT = 0.4f; return; }
            netT = 0.6f;
            Game.I.nets--;
            FaceAim();
            Sfx.Play("throw");
            NetProjectile.Throw(transform.position + Vector3.up * 1.4f + transform.forward * 0.6f, aimPoint, aimed);
        }

        void LateUpdate()
        {
            if (Game.I.mode == Mode.Panel) { aimed = null; return; }
            var rot = Quaternion.Euler(pitch, yaw, 0);
            var pivot = transform.position + Vector3.up * 1.7f + rot * Vector3.right * 0.7f;
            float want = 6.5f;
            if (Physics.SphereCast(pivot, 0.25f, rot * Vector3.back, out var h, want)) want = Mathf.Max(1.2f, h.distance);
            camDist = want < camDist ? want : Mathf.Lerp(camDist, want, 6 * Time.deltaTime);
            var pos = pivot + rot * Vector3.back * camDist;
            pos.y = Mathf.Max(pos.y, World.Height(pos) + 0.4f);
            shake = Mathf.Max(0, shake - Time.deltaTime);
            cam.transform.SetPositionAndRotation(pos + Random.insideUnitSphere * shake * 0.25f, rot);
            UpdateAim();
        }

        void UpdateAim()
        {
            var ray = new Ray(cam.transform.position, cam.transform.forward);
            float limit = Physics.Raycast(ray, out var hit, 60) ? hit.distance : 60;
            aimPoint = ray.GetPoint(limit);
            aimed = null;
            float best = float.MaxValue;
            foreach (var c in Game.I.world.wild)
            {
                if (!c || c.caught) continue;
                var to = c.Center - ray.origin;
                float along = Vector3.Dot(to, ray.direction);
                if (along < 2 || along > 34 || along > limit + 3) continue;
                float off = (to - ray.direction * along).magnitude;
                float allow = c.pal.species.size * 0.6f + 0.35f + along * 0.02f; // 살짝 너그러운 조준
                if (off < allow && off + along * 0.05f < best) { best = off + along * 0.05f; aimed = c; }
            }
            if (aimed) aimPoint = aimed.Center;
        }
    }
}
