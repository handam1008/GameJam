using System.Collections.Generic;
using UnityEngine;

namespace TinyWorld
{
    public class ShrinkableProp : MonoBehaviour, IShrinkable
    {
        public static readonly List<ShrinkableProp> All = new List<ShrinkableProp>();

        PropData data;
        System.Action onTaken;

        public string Label => data.displayName;
        public float CatchChance => 1f;
        public Vector3 Center => transform.position + Vector3.up;

        public static void Spawn(PropData data, Vector3 position, System.Action onTaken)
        {
            var go = Instantiate(data.model, position, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
            go.transform.localScale = Vector3.one * data.fieldScale;
            go.name = "Prop " + data.name;
            var prop = go.AddComponent<ShrinkableProp>();
            prop.data = data;
            prop.onTaken = onTaken;
        }

        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        public bool CanShrink(out string reason)
        {
            reason = null;
            return true;
        }

        public void Shrink()
        {
            GameManager.Instance.Capture(data, Center);
            onTaken?.Invoke();
            enabled = false;
            foreach (var c in GetComponentsInChildren<Collider>()) c.enabled = false;
            Fx.ShrinkInto(transform, Center, 1.1f);
        }
    }
}
