using System;
using UnityEngine;

namespace TinyWorld
{
    [Serializable]
    public class PlayerGathering : IInputListener, ITickable, IControllable
    {
        public float scoopInterval = 0.4f;

        IGatherInput input;
        IMotor motor;
        IGatherSite site;
        PlayerNet net;
        bool held;
        int pressedFrame = -1;
        float wait;

        public void Init(IGatherInput input, IMotor motor, IGatherSite site, PlayerNet net)
        {
            this.input = input;
            this.motor = motor;
            this.site = site;
            this.net = net;
        }

        public void Connect() => input.GatherHeld += Hold;
        public void Disconnect() => input.GatherHeld -= Hold;

        public void Delay(float seconds) => wait = seconds;
        public void Tick() => wait -= Time.deltaTime;

        public void Control()
        {
            if (pressedFrame == Time.frameCount && site.UseLandmark()) wait = scoopInterval;
            else if (held && wait <= 0f) Scoop();
        }

        void Hold(bool value)
        {
            held = value;
            if (value) pressedFrame = Time.frameCount;
        }

        void Scoop()
        {
            wait = scoopInterval;
            net.Dip();
            site.Scoop(motor.transform.position + motor.transform.forward * 0.8f + Vector3.up * 0.4f);
        }
    }
}
