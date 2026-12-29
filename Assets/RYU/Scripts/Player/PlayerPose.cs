using UnityEngine;

namespace TinyWorld
{
    public class PlayerPose : IPose, ITickable
    {
        public float Pressed { get; private set; }
        public float Spin { get; private set; }

        public void Squash(float amount) => Pressed = amount;
        public void Roll() => Spin = 1f;

        public void Tick()
        {
            Spin = Mathf.MoveTowards(Spin, 0f, 2.8f * Time.deltaTime);
            Pressed = Mathf.MoveTowards(Pressed, 0f, 5f * Time.deltaTime);
        }
    }
}
