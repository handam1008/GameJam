using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace TinyWorld
{
    public enum LandmarkKind { Tower, Statue, Chest, Nest, Door }

    public class Landmark : MonoBehaviour
    {
        public static readonly List<Landmark> All = new List<Landmark>();

        public LandmarkKind kind;
        public string title;
        [Tooltip("다가갈 자리")] public Transform point;
        [Tooltip("쓰기 전에만 보이는 것")] public GameObject before;
        [Tooltip("쓴 뒤에만 보이는 것")] public GameObject after;
        public float reach = 3.2f;
        [Tooltip("지도에 표시한다")] public bool onMap = true;

        public bool Done { get; private set; }
        public string SaveKey => Notes.PlaceKey(transform);

        public virtual Transform Shape => transform;
        public virtual string Prompt => kind == LandmarkKind.Statue ? "E 석상 깨우기" : kind == LandmarkKind.Chest ? "E 상자 열기" : "E 알 꺼내기";

        void OnEnable() => All.Add(this);
        protected virtual void OnDisable() => All.Remove(this);
        void Start() => Show();

        void Show()
        {
            if (before != null) before.SetActive(!Done);
            if (after != null) after.SetActive(Done);
        }

        public bool Near(Vector3 position) => Vector3.Distance(position, point.position) < reach;

        /// <summary>닿는 곳이 겹치면 가장 가까운 것을 고른다</summary>
        public static Landmark Usable(Vector3 position)
        {
            Landmark best = null;
            float nearest = float.MaxValue;
            foreach (var l in All)
            {
                if (l.Done || l.kind == LandmarkKind.Tower || !l.Near(position)) continue;
                float distance = Vector3.Distance(position, l.point.position);
                if (distance >= nearest) continue;
                nearest = distance;
                best = l;
            }
            return best;
        }

        /// <summary>상자처럼 한 번 쓰고 끝나지 않는 장소가 직접 할 일을 하면 true</summary>
        public virtual bool Use() => false;

        public bool SavedIn(string[] saved) => saved.Contains(SaveKey) || saved.Contains(name);
        public void Restore() => Done = true;

        public void Finish()
        {
            Done = true;
            Show();
            Fx.LevelUp(point.position, 1.6f);
        }
    }
}
