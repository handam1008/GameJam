using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace TinyWorld
{
    public class RacePanel : MonoBehaviour
    {
        public Text order;
        public Text cheer;
        public Text bet;
        public Text leave;
        [Tooltip("달팽이 머리 위 이름")] public Text[] tags;

        public void Show(RaceStage stage, int cheers, int gold)
        {
            var text = new StringBuilder();
            int place = 1;
            foreach (var racer in stage.Order)
            {
                string row = racer.Out ? $"탈락  {racer.Name}" : $"{place++}  {racer.Name}";
                text.AppendLine(racer.Mine ? row.Paint(Palette.Gold) : racer.Out ? row.Paint(Palette.Muted) : row);
            }
            order.text = text.ToString();
            cheer.text = cheers > 0 ? $"Space 응원하기   {cheers}번 남음" : "응원을 다 썼습니다";
            bet.text = gold > 0 ? $"건 골드 {gold}" : "";
            leave.text = gold > 0 ? "Esc 포기하기 (건 골드를 잃어요)" : "Esc 그만 보기";

            for (int i = 0; i < tags.Length; i++)
            {
                bool used = i < stage.Racers.Count && stage.Racers[i].isActiveAndEnabled;
                var view = used ? Camera.main.WorldToViewportPoint(stage.Racers[i].Top) : Vector3.back;
                tags[i].gameObject.SetActive(view.z > 0f);
                if (view.z <= 0f) continue;
                tags[i].text = stage.Racers[i].Name;
                tags[i].color = stage.Racers[i].Mine ? Palette.Gold : Palette.Cream;
                tags[i].rectTransform.anchorMin = tags[i].rectTransform.anchorMax = view;
            }
        }
    }
}
