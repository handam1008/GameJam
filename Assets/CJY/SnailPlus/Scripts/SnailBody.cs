using TinyWorld;
using UnityEngine;

namespace SnailPlus
{
    /// 들판에 나온 달팽이의 개체별 크기. 재사용될 때마다 새로 뽑는다.
    public class SnailBody : MonoBehaviour
    {
        const float GrowSpeed = 0.5f;

        static readonly System.Random random = new System.Random();

        public float Size { get; private set; }
        public bool Claimed { get; set; }

        Creature creature;
        float grown;
        bool fresh;

        void OnEnable()
        {
            Size = Plus.Config.RollSize(random);
            Claimed = false;
            fresh = true;
        }

        public static SnailBody Of(Creature creature)
        {
            if (creature.TryGetComponent<SnailBody>(out var body)) return body;
            body = creature.gameObject.AddComponent<SnailBody>();
            body.creature = creature;
            return body;
        }

        public void Tick()
        {
            if (creature.Covered) return;
            var own = creature.Instance;
            float rank = creature.Rank == Rank.Guardian ? creature.Species.guardianScale : creature.Rank == Rank.Alpha ? 1.7f : 1f;
            float goal = own != null ? own.Size : CreatureInstance.SizeAt(creature.Level) * rank;
            grown = fresh ? goal : Mathf.MoveTowards(grown, goal, GrowSpeed * Time.deltaTime);
            fresh = false;
            transform.localScale = Vector3.one * (grown * (own != null ? Plus.Book.Of(own).size : Size));
        }
    }
}
