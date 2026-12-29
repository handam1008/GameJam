using UnityEngine;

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
        Vector2 look;
        const float RevealSeconds = 2.2f;
        const float CloseFov = 37f;
        const float SnailSize = 1.43f;
        float reveal;
        Transform titleSnail;
        public bool RevealComplete => reveal >= 1f;

        public void Connect(ILookInput input) => input.Looked += Look;
        public void Disconnect(ILookInput input) => input.Looked -= Look;
        void Look(Vector2 delta) => look = delta;

        public void FrameSnail(VivariumTank tank, SpeciesData species)
        {
            // A display model only. The starter tank and the collection remain untouched.
            titleSnail = MeshMerge.Copy(species.model, tank.transform).transform;
            titleSnail.localScale = Vector3.one * SnailSize;
            titleSnail.localRotation = Quaternion.Euler(0f, -136f, 0f);
            const float x = -0.4f, z = -2.35f;
            titleSnail.localPosition = new Vector3(x, tank.Sim.Ground(x, z), z);
        }

        void Awake()
        {
            cam = GetComponent<Camera>();
            currentDistance = distance;
        }

        void LateUpdate()
        {
            var game = GameManager.Instance;
            if (!game.InTitle && !RevealComplete)
                reveal = Mathf.MoveTowards(reveal, 1f, Time.unscaledDeltaTime / RevealSeconds);

            if (!game.WatchingTank) Follow(game);
            float fov = Mathf.Lerp(CloseFov, fieldOfView, Mathf.SmoothStep(0f, 1f, reveal));
            Feel.Apply(cam, game.WatchingTank ? 42f : fov);
        }

        void Follow(GameManager game)
        {
            if (game.CanControl)
            {
                Vector2 delta = look * (sensitivity * Settings.Look);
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
            if (!AirDome.Holds(target.position)) position.y = game.player.Submerged
                ? Mathf.Min(position.y, WorldLayout.WaterLevel - 0.4f)
                : Mathf.Max(position.y, WorldLayout.WaterLevel + 0.4f);

            if (titleSnail != null)
            {
                // Keep the glass in front of the lens, then ease out past the backpack.
                var tank = game.tank.transform;
                float breath = Mathf.Sin(Time.unscaledTime * 2.1f);
                titleSnail.localScale = new Vector3(SnailSize, SnailSize + 0.035f * breath, SnailSize);
                var focus = titleSnail.position + tank.up * (0.95f * tank.lossyScale.x);
                var close = focus + tank.rotation * new Vector3(-0.085f, 0.115f, -0.56f);
                var look = Quaternion.LookRotation(focus - close);
                float k = Mathf.SmoothStep(0f, 1f, reveal);
                position = Vector3.Lerp(close, position, k * (0.23f + 0.77f * k));
                rotation = Quaternion.Slerp(look, rotation, k);
                if (reveal > 0.7f)
                    titleSnail.localScale *= 1f - Mathf.SmoothStep(0f, 1f, (reveal - 0.7f) / 0.3f);
                if (RevealComplete) Destroy(titleSnail.gameObject);
            }
            transform.SetPositionAndRotation(position, rotation);
        }
    }
}
