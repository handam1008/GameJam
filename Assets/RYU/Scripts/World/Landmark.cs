using System.Collections.Generic;
using UnityEngine;

namespace TinyWorld
{
    public enum LandmarkKind { Tower, Statue, Chest, Nest }

    public class Landmark : MonoBehaviour
    {
        public static readonly List<Landmark> All = new List<Landmark>();

        public LandmarkKind kind;
        public string title;
        [Tooltip("다가갈 자리")] public Transform point;
        [Tooltip("쓰기 전에만 보이는 것")] public GameObject before;
        [Tooltip("쓴 뒤에만 보이는 것")] public GameObject after;
        public float reach = 3.2f;

        public bool Done { get; private set; }

        public string Prompt => kind == LandmarkKind.Statue ? "E 석상 깨우기" : kind == LandmarkKind.Chest ? "E 상자 열기" : "E 알 꺼내기";

        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);
        void Start() => Show();

        void Show()
        {
            if (before != null) before.SetActive(!Done);
            if (after != null) after.SetActive(Done);
        }

        public bool Near(Vector3 position) => Vector3.Distance(position, point.position) < reach;

        public static Landmark Usable(Vector3 position) => All.Find(l => !l.Done && l.kind != LandmarkKind.Tower && l.Near(position));

        public void Restore() => Done = true;

        public void Finish()
        {
            Done = true;
            Show();
            Fx.LevelUp(point.position, 1.6f);
        }
    }
}
