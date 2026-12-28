using UnityEngine;
using UnityEngine.InputSystem;

namespace TinyWorld
{
    [RequireComponent(typeof(Camera))]
    public class ThirdPersonCamera : MonoBehaviour
    {
        public Transform target;
        public float distance = 7f;
        public float bossDistance = 10.5f;
        public float height = 2.1f;
        public float shoulder = 0.9f;
        public float sensitivity = 0.12f;
        public float fieldOfView = 62f;

        public float Yaw { get; set; }
        public float Pitch { get; set; } = 14f;

        Camera cam;
        float currentDistance;
        float introBlend;

        void Awake()
        {
            cam = GetComponent<Camera>();
            currentDistance = distance;
        }

        void LateUpdate()
        {
            var game = GameManager.Instance;
            if (!game.WatchingTank) Follow(game);
            Feel.Apply(cam, game.WatchingTank ? 42f : fieldOfView);
        }

        void Follow(GameManager game)
        {
            if (game.CanControl && Mouse.current != null)
            {
                Vector2 delta = Mouse.current.delta.ReadValue() * (sensitivity * Settings.Look);
                Yaw += delta.x;
                Pitch = Mathf.Clamp(Pitch - delta.y, -15f, 65f);
            }

            float wanted = game.boss != null && game.boss.Engaged ? bossDistance : distance;
            currentDistance = Mathf.Lerp(currentDistance, wanted, 2f * Time.deltaTime);

            Quaternion rotation = Quaternion.Euler(Pitch, Yaw, 0f);
            Vector3 pivot = target.position + Vector3.up * height + rotation * Vector3.right * shoulder;
            Vector3 back = rotation * Vector3.back;
            float length = currentDistance;
            foreach (var hit in Physics.SphereCastAll(pivot, 0.25f, back, currentDistance, WorldLayout.Solid, QueryTriggerInteraction.Ignore))
                if (hit.distance > 0f && hit.collider.GetComponent<Combatant>() == null) length = Mathf.Min(length, hit.distance);
            Vector3 position = pivot + back * length;
            position.y = Mathf.Max(position.y, WorldLayout.WaterLevel + 0.4f);

            introBlend = Mathf.MoveTowards(introBlend, game.InTitle ? 0f : 1f, Time.deltaTime / 1.8f);
            if (introBlend < 1f)
            {
                float angle = Time.time * 5f + 205f;
                Vector3 orbit = Quaternion.Euler(0f, angle, 0f) * new Vector3(0f, 5.6f, -15.5f);
                Quaternion look = Quaternion.LookRotation(new Vector3(0f, 3.2f, 0f) - orbit);
                float k = Mathf.SmoothStep(0f, 1f, introBlend);
                position = Vector3.Lerp(orbit, position, k);
                rotation = Quaternion.Slerp(look, rotation, k);
            }
            transform.SetPositionAndRotation(position, rotation);
        }
    }
}
