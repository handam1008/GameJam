using System.Collections.Generic;
using UnityEngine;

namespace TinyWorld
{
    public class Pool<TKey, T> where T : Component
    {
        readonly Dictionary<TKey, Stack<T>> free = new Dictionary<TKey, Stack<T>>();
        readonly System.Func<TKey, T> create;

        public Pool(System.Func<TKey, T> create) => this.create = create;

        public T Take(TKey key)
        {
            if (free.TryGetValue(key, out var stack))
                while (stack.Count > 0)
                {
                    var item = stack.Pop();
                    if (item != null) return item;
                }
            return create(key);
        }

        public void Give(TKey key, T item)
        {
            item.gameObject.SetActive(false);
            if (!free.TryGetValue(key, out var stack)) free[key] = stack = new Stack<T>();
            stack.Push(item);
        }
    }
}
