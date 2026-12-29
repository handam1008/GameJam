using System.Collections.Generic;
using UnityEngine;

namespace TinyWorld
{
    public abstract class Interactable : MonoBehaviour
    {
        static readonly List<Interactable> all = new List<Interactable>();

        public float reach = 3.2f;

        public virtual bool Ready => true;
        public abstract string Prompt { get; }
        public abstract void Use();

        void OnEnable() => all.Add(this);
        void OnDisable() => all.Remove(this);

        public static Interactable Nearest(Vector3 position)
        {
            Interactable best = null;
            float nearest = float.MaxValue;
            foreach (var one in all)
            {
                float distance = Vector3.Distance(position, one.transform.position);
                if (!one.Ready || distance > one.reach || distance >= nearest) continue;
                best = one;
                nearest = distance;
            }
            return best;
        }
    }
}
