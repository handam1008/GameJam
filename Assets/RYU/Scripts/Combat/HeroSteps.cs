using UnityEngine;

namespace TinyWorld
{
    public class HeroSteps : MonoBehaviour
    {
        const float BlinkSeconds = 0.13f;

        public Renderer face;
        public Material open, shut;

        PlayerController player;
        Transform legL, legR, armL, head;
        float sit, air, swim, blinkLeft = 2f;

        void Awake()
        {
            player = GetComponentInParent<PlayerController>();
            legL = transform.Find("LegL");
            legR = transform.Find("LegR");
            armL = transform.Find("ArmL");
            head = transform.Find("Head");
        }

        void Update()
        {
            Blink();
            if (player == null) return;
            bool riding = player.Mount != null;
            sit = Mathf.MoveTowards(sit, riding ? 1f : 0f, 6f * Time.deltaTime);
            air = Mathf.MoveTowards(air, riding || player.Grounded || player.Swimming ? 0f : 1f, 6f * Time.deltaTime);
            swim = Mathf.MoveTowards(swim, player.Swimming && !riding ? Mathf.Clamp01(player.RunBlend * 2f) : 0f, 4f * Time.deltaTime);
            float stride = Mathf.Sin(Time.time * 11f) * player.RunBlend * (1f - sit) * (1f - air) * 42f;
            legL.localRotation = Quaternion.Euler(stride - air * 32f - sit * 72f, sit * -28f, 0f);
            legR.localRotation = Quaternion.Euler(-stride + air * 26f - sit * 72f, sit * 28f, 0f);
            armL.localRotation = Quaternion.Euler(stride * -0.8f - sit * 35f, 0f, air * -38f);
        }

        void LateUpdate() => head.localRotation = Quaternion.Euler(swim * -52f, 0f, 0f) * head.localRotation;

        void Blink()
        {
            blinkLeft -= Time.deltaTime;
            if (blinkLeft <= -BlinkSeconds) blinkLeft = Random.Range(2f, 5f);
            face.sharedMaterial = blinkLeft < 0f ? shut : open;
        }
    }
}
