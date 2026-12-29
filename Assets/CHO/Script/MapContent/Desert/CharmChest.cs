using System.Collections;
using UnityEngine;

namespace TinyWorld
{
    /// <summary>모래 신전 안의 상자. 모래 부적이 함께 들어 있다.</summary>
    public class CharmChest : Treasure
    {
        public override bool Use()
        {
            SandStorm.Charmed = true;
            // 얻은 재료 글이 지나간 다음에 띄운다
            StartCoroutine(Tell());
            return base.Use();
        }

        IEnumerator Tell()
        {
            yield return new WaitForSeconds(2.8f);
            GameUI.Instance.Banner("모래 부적", "이제 모래폭풍 속에서도 다치지 않고 두 배 멀리 보입니다");
        }
    }
}
