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
        readonly GameObject[] weapons;
        readonly Quaternion netRest;
        readonly Vector3 netHome;
        GameObject weapon;
        Transform[] netParts;
        int tier = -1;
        float swim;

        public float RunBlend { get; private set; }

        public PlayerVisual(Transform model, IMotor motor, IRunner runner, IRider rider, ISupplies supplies, PlayerPose pose, PlayerNet net, float skin, GameObject[] weapons)
        {
            this.model = model;
            this.motor = motor;
            this.runner = runner;
            this.rider = rider;
            this.supplies = supplies;
            this.pose = pose;
            this.net = net;
            this.skin = skin;
            this.weapons = weapons;
            foreach (var t in model.GetComponentsInChildren<Transform>())
                if (t.name == "Net") netModel = t;
            netRest = netModel.localRotation;
            netHome = netModel.localPosition;
            foreach (Transform part in netModel) part.gameObject.SetActive(false);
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

        void Hold(int index)
        {
            if (tier == index) return;
            tier = index;
            if (weapon != null) Object.Destroy(weapon);
            weapon = Object.Instantiate(ModelOf(index), netModel);
            netParts = System.Array.FindAll(weapon.GetComponentsInChildren<Transform>(), t => t.name == "Torus" || t.name == "Cone");
        }

        // 채 네 가지 다음 차례는 설계도 무기다. 모양이 아직 없으면 들고 있던 채를 보여 준다.
        GameObject ModelOf(int index)
        {
            if (index < Weapon.All.Length) return weapons[index];
            var made = VillageGoods.Weapon(Workshop.Drawn[index - Weapon.All.Length]);
            return made != null ? made : weapons[supplies.WeaponTier];
        }

        void ShowNet(float reach)
        {
            Hold(supplies.WeaponLook);
            netModel.gameObject.SetActive(!net.Covering);
            foreach (var part in netParts) part.gameObject.SetActive(supplies.AnyNet);
            netModel.localPosition = supplies.Weapon.shoots ? netHome + Vector3.back * (reach * 0.35f) : netHome;
            if (supplies.Weapon.shoots)
            {
                netModel.localRotation = Quaternion.Euler(-reach * 18f, 0f, 0f);
                return;
            }
            netModel.localRotation = Quaternion.Euler(0f, Mathf.Lerp(-95f, 75f, net.Swinging) * reach * net.Side, 0f) * netRest * Quaternion.Euler(reach * 82f, 0f, 0f);
        }

        void ShowBody(float reach, bool riding)
        {
            if (riding && rider.Mount.OnBoard)
            {
                float leanSide = Mathf.Sin(Time.time * 3f) * RunBlend;
                model.localPosition = Vector3.up * rider.Mount.DeckHeight;
                model.localRotation = Quaternion.Euler(5f + RunBlend * 4f, 55f, leanSide * 5f);
                model.localScale = Vector3.one;
                return;
            }
            if (supplies.Weapon.shoots) reach *= -0.6f;
            float cycle = Time.time * 11f;
            float breathe = Mathf.Sin(Time.time * 2.4f) * 0.02f * (1f - RunBlend);
            float press = pose.Pressed * 0.18f - breathe;
            float lift = (riding ? rider.Mount.SaddleHeight - 0.35f : 0f) + swim * 0.85f;
            float hop = Mathf.Abs(Mathf.Sin(cycle)) * (riding ? 0.07f : 0.13f) * RunBlend;
            float lean = RunBlend * (riding ? 5f : 11f) + swim * 62f + reach * 9f + Ease.OutCubic(1f - pose.Spin) * 360f;
            model.localPosition = Vector3.up * (lift - skin + hop) + Vector3.back * (swim * 0.8f);
            model.localRotation = Quaternion.Euler(lean, reach * (net.Swinging - 0.5f) * 50f * net.Side + (net.Whirling ? Ease.OutCubic(1f - net.Swinging) * -360f : 0f), Mathf.Sin(cycle) * 4f * RunBlend);
            model.localScale = new Vector3(1f + press, 1f - press, 1f + press);
        }
    }
}
