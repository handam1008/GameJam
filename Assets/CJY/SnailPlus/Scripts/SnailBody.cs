using TinyWorld;
using UnityEngine;

namespace SnailPlus
{
    /// 들판에 나온 달팽이의 개체별 크기. 재사용될 때마다 새로 뽑는다.
    public class SnailBody : MonoBehaviour
    {
        static readonly System.Random random = new System.Random();

        public float Size { get; private set; }
        public bool Claimed { get; set; }

        Creature creature;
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
            creature.Girth = own != null ? Plus.Book.Of(own).size : Size;
            if (fresh) transform.localScale *= creature.Girth;
            fresh = false;
        }
    }
}
