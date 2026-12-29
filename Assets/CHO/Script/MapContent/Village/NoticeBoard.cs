using System.Linq;
using UnityEngine;

namespace TinyWorld
{
    /// <summary>게시판: 언제나 세 가지 일거리가 붙어 있다. 하나를 끝내면 그 자리에 새 일거리가 붙는다.</summary>
    public class NoticeBoard : TownPlace
    {
        const int Papers = 3;
        const string Key = "게시판";

        // 재료마다 몇 개를 얼마에 바라는지: 적게, 많게, 하나당 골드
        static readonly (Mat mat, int least, int most, int each)[] Wants =
        {
            (Mat.Soil, 10, 20, 3), (Mat.Sand, 10, 20, 3), (Mat.Stone, 6, 12, 6), (Mat.Water, 10, 20, 3), (Mat.Honey, 2, 5, 18),
            (Mat.Fiber, 6, 14, 6), (Mat.Wood, 6, 12, 8), (Mat.Pearl, 2, 5, 22), (Mat.Glow, 2, 5, 22)
        };

        static string Name(int i, string what) => $"{Key} {i} {what}";

        /// <summary>번호로 정해지는 일거리. 같은 번호면 언제나 같은 일이라 번호만 저장하면 된다.</summary>
        public static Job Paper(int number)
        {
            var random = new System.Random(number * 7919 + 13);
            int kind = random.Next(10);
            if (kind < 2)
            {
                int catches = random.Next(2, 5);
                return new Job { kind = JobKind.Catch, count = catches, gold = 45 * catches, ask = "친구를 기다리는 달팽이가 있어요" };
            }
            if (kind < 5)
            {
                int heads = random.Next(4, 10);
                return new Job { kind = JobKind.Cabbage, count = heads, gold = 14 * heads, ask = "싱싱한 양배추를 구합니다" };
            }
            var want = Wants[random.Next(Wants.Length)];
            int count = random.Next(want.least, want.most + 1);
            return new Job { kind = JobKind.Bring, mat = want.mat, count = count, gold = Mathf.RoundToInt(count * want.each / 5f) * 5, ask = $"{Materials.Name(want.mat)} 가져다주실 분을 급히 찾아요" };
        }

        // 처음 보는 자리에 일거리를 붙인다
        static int Number(int i)
        {
            int number = Game.Places[Name(i, "번호")];
            return number > 0 ? number : Post(i);
        }

        static int Post(int i)
        {
            int number = ++Game.Places[Key + " 마지막 번호"];
            Game.Places[Name(i, "번호")] = number;
            Game.Places[Name(i, "기준")] = Paper(number).Now;
            return number;
        }

        protected override void Open() => PlacePage.Open(title,
            () => $"마을 사람들이 붙여 둔 일거리예요. 다 했으면 눌러서 골드를 받으세요.\n<size=24>끝낸 일 {Game.Places[Key + " 끝낸 일"]}개   가진 골드 {Game.Gold}</size>",
            Enumerable.Range(0, Papers).Select(Row).Append(PlacePage.Close("닫기")).ToArray());

        PlaceChoice Row(int i)
        {
            var job = Paper(Number(i));
            int from = Game.Places[Name(i, "기준")];
            return new PlaceChoice
            {
                name = job.Goal,
                help = job.ask,
                side = () => job.Line(from),
                can = () => job.Ready(from),
                pick = () =>
                {
                    job.Finish();
                    Game.Places[Key + " 끝낸 일"]++;
                    Post(i);
                    Open();
                }
            };
        }
    }
}
