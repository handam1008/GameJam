using UnityEngine;

namespace TinyWorld
{
    public class PlayerVisual : ITickable
    {
        readonly Transform model;
        readonly IMotor motor;
        readonly IRunner runner;
        readonly IRider rider;
        readonly ISupplies supplies;
        readonly PlayerPose pose;
        readonly PlayerNet net;
        readonly float skin;
        readonly Transform netModel;
        readonly GameObject netRing, netCloth;
        readonly Quaternion netRest;
        float swim;

        public float RunBlend { get; private set; }

        public PlayerVisual(Transform model, IMotor motor, IRunner runner, IRider rider, ISupplies supplies, PlayerPose pose, PlayerNet net, float skin)
        {
            this.model = model;
            this.motor = motor;
            this.runner = runner;
            this.rider = rider;
            this.supplies = supplies;
            this.pose = pose;
            this.net = net;
            this.skin = skin;
            foreach (var t in model.GetComponentsInChildren<Transform>())
                if (t.name == "Net") netModel = t;
            netRest = netModel.localRotation;
            netRing = netModel.Find("Torus").gameObject;
            netCloth = netModel.Find("Cone").gameObject;
        }

        public void Tick()
        {
            bool riding = rider.Mount != null;
            RunBlend = Mathf.MoveTowards(RunBlend, runner.RunRatio, 6f * Time.deltaTime);
            swim = Mathf.MoveTowards(swim, motor.Swimming && !riding ? Mathf.Clamp01(RunBlend * 2f) : 0f, 4f * Time.deltaTime);
            float reach = Mathf.Sin(net.Swinging * Mathf.PI);
            ShowNet(reach);
            ShowBody(reach, riding);
        }

        void ShowNet(float reach)
        {
            netModel.gameObject.SetActive(!net.Covering);
            netRing.SetActive(supplies.AnyNet);
            netCloth.SetActive(supplies.AnyNet);
            netModel.localRotation = Quaternion.Euler(0f, Mathf.Lerp(-95f, 75f, net.Swinging) * reach, 0f) * netRest * Quaternion.Euler(reach * 82f, 0f, 0f);
        }

        void ShowBody(float reach, bool riding)
        {
            float cycle = Time.time * 11f;
            float breathe = Mathf.Sin(Time.time * 2.4f) * 0.02f * (1f - RunBlend);
            float press = pose.Pressed * 0.18f - breathe;
            float lift = (riding ? rider.Mount.SaddleHeight - 0.35f : 0f) + swim * 0.85f;
            float hop = Mathf.Abs(Mathf.Sin(cycle)) * (riding ? 0.07f : 0.13f) * RunBlend;
            float lean = RunBlend * (riding ? 5f : 11f) + swim * 62f + reach * 9f + Ease.OutCubic(1f - pose.Spin) * 360f;
            model.localPosition = Vector3.up * (lift - skin + hop) + Vector3.back * (swim * 0.8f);
            model.localRotation = Quaternion.Euler(lean, reach * (net.Swinging - 0.5f) * 50f, Mathf.Sin(cycle) * 4f * RunBlend);
            model.localScale = new Vector3(1f + press, 1f - press, 1f + press);
        }
    }
}
