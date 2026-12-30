using TinyWorld;
using UnityEngine;
using UnityEngine.UI;

namespace BasePlus
{
    /// 쓰러지면 가진 골드의 30%를 잃는다. 골드는 어두운 사이에 바로 빠지고, 화면의 숫자만 일어나는 동안 붉게 깜빡이며 천천히 줄어든다.
    public class GoldLoss
    {
        const float Share = 0.3f, BlinksPerSecond = 3f, CalmSeconds = 0.4f;

        readonly Host host;
        readonly Text label;
        readonly Color calm;
        int lost;
        float calmLeft;
        bool unsaved;

        public GoldLoss(Host host)
        {
            this.host = host;
            label = host.Ui.gold;
            calm = label.color;
        }

        public void Take()
        {
            lost = Mathf.RoundToInt(host.Game.Gold * Share);
            host.Game.Gold -= lost;
            unsaved = lost > 0;
        }

        /// 일어나는 동작이 지나온 정도(0~1). 원래 게임이 숫자를 적은 뒤에 불러야 한다.
        public void Show(float t)
        {
            if (lost == 0) return;
            int left = Mathf.RoundToInt(lost * (1f - Mathf.SmoothStep(0f, 1f, t)));
            label.text = $"골드 {host.Game.Gold + left}";
            float blink = 0.5f - 0.5f * Mathf.Cos(Time.time * BlinksPerSecond * Mathf.PI * 2f);
            label.color = t > 0f ? Color.Lerp(calm, Palette.Danger, 0.25f + 0.75f * blink) : calm;
            if (t < 1f) return;
            lost = 0;
            calmLeft = CalmSeconds;
        }

        /// 다 줄어든 뒤 원래 색으로 돌아온다.
        public void Fade(float dt)
        {
            if (calmLeft <= 0f) return;
            calmLeft -= dt;
            label.color = Color.Lerp(calm, Palette.Danger, Mathf.Clamp01(calmLeft / CalmSeconds));
        }

        /// 되살아난 다음에 적어 두어야 껐다 켜도 골드가 돌아오지 않는다.
        public void Keep()
        {
            if (!unsaved) return;
            unsaved = false;
            host.SaveAll();
        }
    }
}
