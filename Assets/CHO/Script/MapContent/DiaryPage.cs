using UnityEngine;

namespace TinyWorld
{
    /// <summary>반도에 떨어진 찢어진 일기 한 장. 바람에 팔랑거리고, 다가가면 줍는다.</summary>
    public class DiaryPage : MonoBehaviour
    {
        const float Reach = 1.7f;

        [Tooltip("일기장의 몇 번째 장인지 (0부터)")] public int number;
        public Transform sheet;

        static GameManager Game => GameManager.Instance;

        void Start()
        {
            if (Diary.Found(number)) gameObject.SetActive(false);
        }

        void Update()
        {
            float t = Time.time * 1.6f + number * 2f;
            sheet.localPosition = Vector3.up * (0.95f + 0.16f * Mathf.Sin(t));
            sheet.localRotation = Quaternion.Euler(14f * Mathf.Sin(t * 0.8f), Time.time * 40f, 10f * Mathf.Cos(t * 1.1f));
            if (!Game.CanControl || (Game.player.transform.position - transform.position).sqrMagnitude > Reach * Reach) return;
            gameObject.SetActive(false);
            Fx.Burst(sheet.position, Palette.Cream, 16, 4f);
            Diary.PickUp(number);
        }
    }
}
