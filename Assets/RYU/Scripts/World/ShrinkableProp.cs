using System.Collections.Generic;
using UnityEngine;

namespace TinyWorld
{
    public class ShrinkableProp : MonoBehaviour, IShrinkable
    {
        public static readonly List<ShrinkableProp> All = new List<ShrinkableProp>();
        static readonly Pool<PropData, ShrinkableProp> pool = new Pool<PropData, ShrinkableProp>(Build);

        PropData data;
        Collider[] colliders;
        System.Action onTaken;

        public PropData Data => data;
        public string Label => data.displayName;
        public float CatchChance => 1f;
        public Vector3 Center => transform.position + Vector3.up;

        static ShrinkableProp Build(PropData data)
        {
            var go = MeshMerge.Copy(data.model, null);
            go.name = data.name;
            var prop = go.AddComponent<ShrinkableProp>();
            prop.data = data;
            prop.colliders = go.GetComponentsInChildren<Collider>();
            return prop;
        }

        public static ShrinkableProp Spawn(PropData data, Vector3 position, System.Action onTaken)
        {
            var prop = pool.Take(data);
            position.y = WorldLayout.Lowest(new Vector2(position.x, position.z), 0.35f * data.fieldScale) + 0.02f;
            prop.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
            prop.transform.localScale = Vector3.one * data.fieldScale;
            prop.onTaken = onTaken;
            foreach (var c in prop.colliders) c.enabled = true;
            prop.gameObject.SetActive(true);
            prop.enabled = true;
            return prop;
        }

        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        public void Release() => pool.Give(data, this);

        public bool CanShrink(out string reason)
        {
            reason = null;
            return true;
        }

        public void Shrink()
        {
            GameManager.Instance.Capture(data, Center);
            onTaken();
            enabled = false;
            foreach (var c in colliders) c.enabled = false;
            Fx.ShrinkInto(transform, Center, 1.1f, Release);
        }
    }
}
