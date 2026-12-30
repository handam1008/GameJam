using System.Reflection;
using TinyWorld;
using UnityEngine;

namespace BasePlus
{
    /// 플레이어가 맵 밖으로 나가지 못하게 하고, 땅 밑으로 빠지면 마지막으로 서 있던 자리로 돌려보낸다.
    /// 맵 둘레의 산은 기어오르거나 날아서 넘을 수 있어서 자리도 함께 막는다.
    public class Edges
    {
        const float Margin = 2f, Under = 2.5f, SinkSeconds = 0.4f, KeepSeconds = 0.5f;

        readonly Host host;
        readonly CharacterController body;
        Vector3 safe;
        float sunk, keep;

        PlayerController Player => host.Game.player;

        public Edges(Host host)
        {
            this.host = host;
            body = Player.GetComponent<CharacterController>();
            safe = Player.transform.position;
        }

        public void After()
        {
            var at = Player.transform.position;
            Vector2 low = WorldLayout.Origin + Vector2.one * Margin, high = WorldLayout.Origin + WorldLayout.Size - Vector2.one * Margin;
            // 집 안은 맵 멀리 바깥에 따로 있다.
            if (HouseDoor.Inside != null || at.x > high.x + 200f || at.x < low.x - 200f || at.z > high.y + 200f || at.z < low.y - 200f) { sunk = 0f; return; }
            var kept = new Vector3(Mathf.Clamp(at.x, low.x, high.x), at.y, Mathf.Clamp(at.z, low.y, high.y));
            if (kept != at) Put(at = kept);

            float above = at.y - WorldLayout.Height(at.x, at.z);
            if (above > -0.4f)
            {
                sunk = 0f;
                if ((Player.Grounded || Player.Swimming) && (keep += Time.deltaTime) > KeepSeconds) { keep = 0f; safe = at; }
                return;
            }
            if (above > -Under || (sunk += Time.deltaTime) < SinkSeconds) return;
            sunk = 0f;
            Player.Teleport(safe + Vector3.up * 0.3f);
        }

        /// 떨어지거나 날던 속도는 그대로 두고 자리만 옮긴다.
        void Put(Vector3 at)
        {
            bool on = body.enabled;
            body.enabled = false;
            Player.transform.position = at;
            body.enabled = on;
        }
    }
}
