using System.Collections.Generic;
using UnityEngine;

namespace TinyWorld
{
    /// 필드에 놓인 나무, 바위 등. 축소 마법으로 바로 담을 수 있다.
    public class ShrinkableProp : MonoBehaviour, IShrinkable
    {
        public static readonly List<ShrinkableProp> All = new List<ShrinkableProp>();

        PropData data;
        System.Action onTaken;

        public string Label => data.displayName;
        public Vector3 Center => transform.position + Vector3.up;

        public static void Spawn(PropData data, Vector3 position, System.Action onTaken)
        {
            var go = Instantiate(data.model, position, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
            go.name = "Prop " + data.name;
            var prop = go.AddComponent<ShrinkableProp>();
            prop.data = data;
            prop.onTaken = onTaken;
        }

        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        public bool CanShrink(out string reason)
        {
            reason = GameManager.Instance.Carried.IsFull ? "비바리움이 가득 찼습니다. 거점에서 정리하세요" : null;
            return reason == null;
        }

        public void Shrink()
        {
            GameManager.Instance.Capture(data);
            onTaken?.Invoke();
            enabled = false;
            foreach (var c in GetComponentsInChildren<Collider>()) c.enabled = false;
            Fx.ShrinkInto(transform, Center, 1.1f);
        }
    }
}
