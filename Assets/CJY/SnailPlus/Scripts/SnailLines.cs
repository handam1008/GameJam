using System.Linq;
using TinyWorld;
using UnityEngine;

namespace SnailPlus
{
    /// 돌보기에서 달팽이가 하는 말. 에셋을 눌러 인스펙터에서 고친다.
    [CreateAssetMenu(menuName = "TinyWorld/달팽이 대사")]
    public class SnailLines : ScriptableObject
    {
        [Tooltip("이 레벨부터 성체. 그 전까지는 아기")] public int adultLevel = 10;
        [Tooltip("다음 말을 하기까지 걸리는 시간(초)")] public float restSeconds = 6f;

        [Header("줄을 마음껏 더하거나 빼도 된다. 이 중 하나를 랜덤으로 말한다")]
        public string[] babyLines;
        public string[] adultLines;

        /// 방금 한 말은 되도록 피해서 고른다.
        public string Pick(CreatureInstance snail, string last)
        {
            var lines = (snail.Level >= adultLevel ? adultLines : babyLines).Where(line => !string.IsNullOrWhiteSpace(line)).ToArray();
            var fresh = lines.Where(line => line != last).ToArray();
            if (fresh.Length > 0) lines = fresh;
            return lines.Length > 0 ? lines[Random.Range(0, lines.Length)] : "";
        }
    }
}
