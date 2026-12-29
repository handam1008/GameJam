using System.Collections;
using System.Linq;
using UnityEngine;

namespace TinyWorld
{
    /// <summary>E로 들어가는 집 문. 안에 있는 동안에는 같은 E가 나가는 문이 된다.</summary>
    public class HouseDoor : Landmark
    {
        // 방은 집 바로 위 높은 곳에 만든다. 지도와 지역 판정은 집이 있는 자리 그대로다
        const float Lift = 400f, Reach = 30f;

        public static HouseDoor Inside { get; private set; }

        [Tooltip("들어가면 만들어지는 방")] public HouseRoom room;

        HouseRoom built;
        Transform step;
        float cameraDistance;
        CreatureInstance friend;

        static GameManager Game => GameManager.Instance;

        /// <summary>문 앞 자리. 안에서 저장하면 여기서 다시 시작한다.</summary>
        public Vector3 Step => (step != null ? step : point).position;
        float Yaw => transform.eulerAngles.y;

        public override Transform Shape => built == null ? transform.parent : transform;
        public override string Prompt => built == null ? $"E {title} 들어가기" : "E 밖으로 나가기";

        public override bool Use()
        {
            StartCoroutine(built == null ? Enter() : Leave());
            // 소리는 마지막에 낸다. 소리가 고장 나도 문은 열려야 한다
            Sfx.Play(Sound.Gate, 0.35f, 0.05f, 1.7f);
            return true;
        }

        IEnumerator Enter()
        {
            friend = Game.Vivarium.Out;
            var place = new Pose(transform.position + Vector3.up * Lift, Quaternion.Euler(0f, Yaw, 0f));
            yield return Game.TravelTo(place.position + place.rotation * room.arrive.localPosition, Yaw + 180f, () => Open(place));
        }

        IEnumerator Leave()
        {
            yield return Game.TravelTo(Step, Yaw, () => { Close(); Turn(Yaw); });
            // 들어갈 때 불러들인 달팽이를 다시 꺼낸다
            if (friend != null && Game.Ally == null && !friend.Fainted && Game.Vivarium.Slots.Contains(friend)) Game.Summon(friend);
            friend = null;
        }

        void Open(Pose place)
        {
            built = Instantiate(room, place.position, place.rotation);
            built.gameObject.SetActive(true);
            Physics.SyncTransforms();
            step = point;
            point = built.exit;
            cameraDistance = Game.view.distance;
            Game.view.distance = built.cameraDistance;
            Game.view.Pitch = 16f;
            Inside = this;
            Turn(Yaw + 180f);
        }

        void Close()
        {
            Destroy(built.gameObject);
            built = null;
            point = step;
            step = null;
            Game.view.distance = cameraDistance;
            Inside = null;
            var at = transform.position;
            Game.atmosphere.Enter(WorldLayout.RegionAt(at.x, at.z).key);
        }

        static void Turn(float yaw) => Game.player.transform.rotation = Quaternion.Euler(0f, yaw, 0f);

        void LateUpdate()
        {
            if (built == null) return;
            // 지도로 이동하거나 쓰러져서 방을 떠나면 방을 치운다
            if (Game.CanControl && Vector3.Distance(Game.player.transform.position, built.transform.position) > Reach) { Close(); return; }
            if (!Game.WatchingTank) Game.atmosphere.Relight(built.light_, built.brightness, built.above, built.around, built.below);
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            if (Inside == this) Inside = null;
        }
    }
}
