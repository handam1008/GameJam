using System;
using System.Linq;
using TinyWorld;
using UnityEngine;

namespace SnailPlus
{
    /// 저장 파일에 번호로 남으므로 순서를 바꾸지 않는다. 0은 아직 정해지지 않은 것.
    public enum Nature { None, Timid, Cheerful, Stubborn, Easygoing, Mature }

    /// 돌보기에서 말을 하는 때
    public enum Moment { WantPet, Hungry, WantWash, WantPlay, Full, Clean, Weak, TooHungry, Ate, Cake, Washed, Played }

    /// 돌보기에서 달팽이가 하는 말. 에셋을 눌러 인스펙터에서 고친다.
    [CreateAssetMenu(menuName = "TinyWorld/달팽이 대사")]
    public class SnailLines : ScriptableObject
    {
        [Serializable]
        public class Voice
        {
            [Tooltip("화면에 보이는 성격 이름")] public string name;
            public Nature nature;
            [Header("가만히 있을 때")]
            [Tooltip("아기일 때 하는 말")] public string[] babyLines;
            [Tooltip("다 자랐을 때 하는 말")] public string[] adultLines;
            [Header("바라는 것")]
            [Tooltip("쓰다듬어 주길 바랄 때")] public string[] wantPet;
            [Tooltip("배고플 때")] public string[] hungry;
            [Tooltip("씻고 싶을 때")] public string[] wantWash;
            [Tooltip("놀고 싶을 때")] public string[] wantPlay;
            [Header("싫다고 할 때")]
            [Tooltip("배가 부른데 먹이려 할 때")] public string[] full;
            [Tooltip("깨끗한데 씻기려 할 때")] public string[] clean;
            [Tooltip("기절했는데 놀려고 할 때")] public string[] weak;
            [Tooltip("배고픈데 놀려고 할 때")] public string[] tooHungry;
            [Header("돌봐 준 다음")]
            [Tooltip("풀을 먹고")] public string[] ate;
            [Tooltip("꿀떡을 먹고")] public string[] cake;
            [Tooltip("씻고")] public string[] washed;
            [Tooltip("놀고")] public string[] played;

            public string[] For(Moment moment)
            {
                switch (moment)
                {
                    case Moment.WantPet: return wantPet;
                    case Moment.Hungry: return hungry;
                    case Moment.WantWash: return wantWash;
                    case Moment.WantPlay: return wantPlay;
                    case Moment.Full: return full;
                    case Moment.Clean: return clean;
                    case Moment.Weak: return weak;
                    case Moment.TooHungry: return tooHungry;
                    case Moment.Ate: return ate;
                    case Moment.Cake: return cake;
                    case Moment.Washed: return washed;
                    default: return played;
                }
            }
        }

        [Tooltip("이 레벨부터 성체. 그 전까지는 아기")] public int adultLevel = 10;
        [Tooltip("다음 말을 하기까지 걸리는 시간(초)")] public float restSeconds = 6f;

        [Header("성격마다 하는 말. 줄을 마음껏 더하거나 빼도 된다")]
        public Voice[] voices = new Voice[0];

        [Header("성격과 상관없이 누구나 가끔 하는 말")]
        [Tooltip("0이면 성격 대사만, 1이면 공통 대사만")] [Range(0f, 1f)] public float commonChance = 0.25f;
        public string[] babyLines;
        public string[] adultLines;

        Voice Of(Nature nature) => Array.Find(voices, v => v.nature == nature);

        public string NameOf(Nature nature) => Of(nature)?.name ?? "";

        /// 방금 한 말은 되도록 피해서 고른다.
        public string Pick(CreatureInstance snail, Nature nature, string last)
        {
            var voice = Of(nature);
            bool adult = snail.Level >= adultLevel;
            var lines = Written(adult ? voice?.adultLines : voice?.babyLines);
            var common = Written(adult ? adultLines : babyLines);
            if (common.Length > 0 && (lines.Length == 0 || UnityEngine.Random.value < commonChance)) lines = common;
            var fresh = lines.Where(line => line != last).ToArray();
            return Any(fresh.Length > 0 ? fresh : lines);
        }

        public string Say(Nature nature, Moment moment) => Any(Written(Of(nature)?.For(moment)));

        static string[] Written(string[] lines) => lines == null ? new string[0] : lines.Where(line => !string.IsNullOrWhiteSpace(line)).ToArray();
        static string Any(string[] lines) => lines.Length > 0 ? lines[UnityEngine.Random.Range(0, lines.Length)] : "";
    }
}
