using UnityEngine;

namespace TinyWorld
{
    /// <summary>때리면 소리가 나는 버섯 북. 놀이를 하지 않을 때도 칠 수 있다.</summary>
    public class MushroomDrum : Hittable
    {
        public DrumGame game;
        public int number;
        [Tooltip("눌리는 모양")] public Transform model;
        [Tooltip("칠 때 켜지는 빛")] public GameObject shine;
        public Color color = Color.white;
        [Tooltip("소리 높이")] public float note = 1f;

        float press;

        protected override bool Alone => true;

        void Awake() => shine.SetActive(false);

        void Update()
        {
            if (press <= 0f) return;
            press = Mathf.MoveTowards(press, 0f, 2.6f * Time.deltaTime);
            float dip = Mathf.Sin(press * Mathf.PI * 3f) * press;
            model.localScale = new Vector3(1f + 0.14f * dip, 1f - 0.24f * dip, 1f + 0.14f * dip);
            if (press < 0.35f) shine.SetActive(false);
        }

        public void Ring()
        {
            press = 1f;
            shine.SetActive(true);
            var top = transform.position + Vector3.up * 1.5f;
            Fx.Ring(top, color, 3f, 0.5f);
            Fx.Burst(top, color, 10, 4f);
            Sfx.Play(Sound.Orb, 0.9f, 0f, note);
        }

        public override void Hit()
        {
            Ring();
            game.Struck(number);
        }
    }
}
