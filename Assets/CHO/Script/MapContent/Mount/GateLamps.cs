using UnityEngine;

namespace TinyWorld
{
    /// <summary>소라산 관문의 등. 수호신을 이길 때마다 하나씩 켜진다.</summary>
    public class GateLamps : MonoBehaviour
    {
        [Tooltip("켜진 등. 왼쪽부터")] public GameObject[] lit = new GameObject[0];

        int shown = -1;

        void Update()
        {
            int won = Mathf.Min(GameManager.Instance.GuardiansDefeated, lit.Length);
            if (won == shown) return;
            for (int i = 0; i < lit.Length; i++)
            {
                lit[i].SetActive(i < won);
                if (shown < 0 || i < shown || i >= won) continue;
                Fx.Burst(lit[i].transform.position, Palette.Gold, 30, 6f);
                Fx.Ring(lit[i].transform.position, Palette.Gold, 3f);
            }
            shown = won;
        }
    }
}
