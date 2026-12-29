using System.Collections;
using UnityEngine;

namespace TinyWorld
{
    /// <summary>검은 유리 동굴 안쪽의 보이지 않는 길. 바닥은 다 같아 보이지만 벽에 비친 모습에서는 진짜 발판만 빛난다.</summary>
    public class MirrorPath : MonoBehaviour
    {
        public int columns = 5, rows = 5;
        [Tooltip("발판 한 칸")] public float cell = 1.3f;
        [Tooltip("첫 줄 앞쪽 끝의 z")] public float front = 2.6f;
        [Tooltip("바닥의 발판. 앞줄부터, 줄마다 왼쪽부터")] public Transform[] tiles = new Transform[0];
        [Tooltip("벽에 비친 진짜 발판")] public GameObject[] glints = new GameObject[0];
        [Tooltip("벽에 비친 나")] public Transform self;
        [Tooltip("벽의 가운데 아래와 칸 크기")] public Transform mirror;
        public float mirrorCell = 0.56f;
        public Transform start;

        bool[] real;
        bool falling;

        static GameManager Game => GameManager.Instance;

        float Left => -columns * cell / 2f;
        float Back => front - rows * cell;

        void Awake()
        {
            real = new bool[columns * rows];
            int at = Random.Range(0, columns);
            for (int row = 0; row < rows; row++)
            {
                int to = row % 2 == 0 ? at : Random.Range(0, columns);
                if (row % 2 == 1 && to == at) to = (at + 2) % columns;
                for (int c = Mathf.Min(at, to); c <= Mathf.Max(at, to); c++) real[row * columns + c] = true;
                at = to;
            }
            for (int i = 0; i < glints.Length; i++) glints[i].SetActive(real[i]);
        }

        void Start()
        {
            if (CoolStone.Count < CoolStone.Needed) GameUI.Instance.Toast("바닥이 군데군데 비어 있습니다. 벽에 비친 모습을 보세요");
        }

        void Update()
        {
            var at = transform.InverseTransformPoint(Game.player.transform.position);
            float col = (at.x - Left) / cell, row = (front - at.z) / cell;
            self.gameObject.SetActive(row > -2f && row < rows + 1f);
            self.localPosition = mirror.localPosition + new Vector3(at.x / cell * mirrorCell, Mathf.Clamp(rows - row, -0.4f, rows + 0.4f) * mirrorCell, 0.12f);
            if (falling || !Game.CanControl || at.z > front || at.z < Back || at.y > 0.35f) return;
            int c = Mathf.FloorToInt(col), r = Mathf.FloorToInt(row);
            if (c >= 0 && c < columns && real[r * columns + c]) return;
            StartCoroutine(Fall(c >= 0 && c < columns ? tiles[r * columns + c] : null));
        }

        IEnumerator Fall(Transform tile)
        {
            falling = true;
            var at = Game.player.transform.position;
            Fx.Burst(at, Palette.Magic, 34, 7f);
            Fx.Ring(at, Palette.Magic, 2.6f);
            Sfx.Play(Sound.ShieldBreak, 0.8f);
            Feel.Shake(0.3f);
            if (tile != null) tile.gameObject.SetActive(false);
            yield return Game.TravelTo(start.position, transform.eulerAngles.y + 180f, () => { if (tile != null) tile.gameObject.SetActive(true); });
            falling = false;
        }
    }
}
