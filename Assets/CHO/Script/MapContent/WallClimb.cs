using UnityEngine;

namespace TinyWorld
{
    public class WallClimb
    {
        const float Steep = 0.6f, Flat = 0.7f, Ceiling = -0.3f;
        const float Reach = 1.1f, Lift = 0.8f, Edge = 0.7f, Clear = 0.9f, Inland = 1.2f, VaultSpeed = 5f, OverReach = 2.2f;

        readonly IMotor motor;
        readonly IRider rider;
        Vector3 point, normal, heading, brink, landing;
        bool vaulting, overBrink;
        float wait;

        public bool Holding => motor.Stuck;
        public bool Moving { get; private set; }

        public WallClimb(IMotor motor, IRider rider)
        {
            this.motor = motor;
            this.rider = rider;
        }

        public void Tick()
        {
            wait -= Time.deltaTime;
            if (!Holding) StandUp();
            else if (rider.Mount == null) Release(point + normal * Clear);
        }

        public bool Grab(Vector3 direction)
        {
            if (wait > 0f || direction == Vector3.zero || motor.Swimming || rider.Mount == null || rider.Mount.OnBoard) return false;
            var chest = motor.transform.position + Vector3.up * 0.9f;
            var side = Vector3.Cross(Vector3.up, direction) * 0.5f;
            if (!FeelWall(chest, direction, Reach, out var hit)) return false;
            if (Vector3.Dot(direction, Vector3.ProjectOnPlane(-hit.normal, Vector3.up).normalized) < 0.5f) return false;
            if (!FeelWall(chest + Vector3.up, direction, Reach + 1f, out _)) return false;
            if (!FeelWall(chest + side, direction, Reach + 0.6f, out _) || !FeelWall(chest - side, direction, Reach + 0.6f, out _)) return false;
            heading = Vector3.up;
            vaulting = false;
            Hold(hit);
            Pose();
            return true;
        }

        public void Crawl(Vector2 stick, float speed)
        {
            if (vaulting)
            {
                Vault();
                return;
            }
            var up = Vector3.ProjectOnPlane(Vector3.up, normal).normalized;
            var way = Vector3.ClampMagnitude(up * stick.y + Vector3.Cross(normal, up) * stick.x, 1f);
            Moving = way != Vector3.zero && Advance(way.normalized, speed * way.magnitude * Time.deltaTime);
            if (Holding) Pose();
        }

        public void Leap(float jumpSpeed)
        {
            var away = normal;
            Release(point + normal * Clear);
            motor.FallSpeed = jumpSpeed;
            motor.Push(away, 12f);
        }

        bool Advance(Vector3 way, float step)
        {
            heading = way;
            var next = point + normal * Lift + way * step;
            if (!Feel(next, way, Lift, out var hit)
                && !Feel(next, -normal, Lift + Edge, out hit)
                && !Feel(next + way * Lift - normal * (Lift + Edge), -way, Lift + OverReach, out hit)) return false;
            if (hit.normal.y < Ceiling) return false;
            if (hit.normal.y > Flat && way.y < -0.1f) Release(hit.point + Vector3.up * 0.3f);
            else if (hit.normal.y > Flat || OverRidge(way, hit)) StartVault(hit.point);
            else if (hit.point.y < WorldLayout.WaterLevel) Release(point + normal * Clear);
            else Hold(hit);
            return true;
        }

        bool OverRidge(Vector3 way, RaycastHit hit) =>
            way.y > 0.1f && Vector3.Dot(hit.point - point, normal) < 0.1f && hit.normal.x * normal.x + hit.normal.z * normal.z < 0f;

        void StartVault(Vector3 top)
        {
            var inward = Vector3.ProjectOnPlane(-normal, Vector3.up).normalized;
            brink = landing = top;
            if (Feel(top + inward * Inland + Vector3.up * 2f, Vector3.down, 3.5f, out var ground) && ground.normal.y > Flat) landing = ground.point;
            vaulting = true;
            overBrink = false;
        }

        void Vault()
        {
            var body = motor.transform;
            var upright = Quaternion.LookRotation(Vector3.ProjectOnPlane(-normal, Vector3.up));
            var spot = Vector3.MoveTowards(body.position, overBrink ? landing : brink, VaultSpeed * Time.deltaTime);
            motor.Stick(spot, Quaternion.Slerp(body.rotation, upright, 1f - Mathf.Exp(-9f * Time.deltaTime)));
            Moving = true;
            if (spot == brink) overBrink = true;
            if (overBrink && spot == landing) Release(landing + Vector3.up * 0.1f);
        }

        void Hold(RaycastHit hit)
        {
            point = hit.point;
            normal = hit.normal;
        }

        void Pose()
        {
            var body = motor.transform;
            float blend = 1f - Mathf.Exp(-14f * Time.deltaTime);
            var ahead = Vector3.ProjectOnPlane(heading, normal);
            if (ahead.sqrMagnitude < 0.01f) ahead = Vector3.ProjectOnPlane(Vector3.up, normal);
            motor.Stick(Vector3.Lerp(body.position, point, blend), Quaternion.Slerp(body.rotation, Quaternion.LookRotation(ahead, normal), blend));
        }

        void Release(Vector3 at)
        {
            Moving = false;
            wait = 0.3f;
            motor.Unstick(at);
        }

        void StandUp()
        {
            var body = motor.transform;
            if (body.up.y > 0.9999f) return;
            var ahead = Vector3.ProjectOnPlane(heading, Vector3.up);
            if (ahead.sqrMagnitude < 0.25f) ahead = Vector3.ProjectOnPlane(heading.y < 0f ? normal : -normal, Vector3.up);
            body.rotation = Quaternion.Slerp(body.rotation, Quaternion.LookRotation(ahead), 1f - Mathf.Exp(-14f * Time.deltaTime));
        }

        static bool FeelWall(Vector3 from, Vector3 way, float reach, out RaycastHit hit) =>
            Feel(from, way, reach, out hit) && hit.normal.y < Steep && hit.normal.y > Ceiling && hit.transform != GameManager.Instance.gate;

        static bool Feel(Vector3 from, Vector3 way, float reach, out RaycastHit hit) =>
            Physics.Raycast(from, way, out hit, reach, WorldLayout.Solid, QueryTriggerInteraction.Ignore) && hit.collider.GetComponent<Combatant>() == null;
    }
}
