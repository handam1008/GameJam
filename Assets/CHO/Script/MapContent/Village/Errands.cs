using System.Collections.Generic;

namespace TinyWorld
{
    /// <summary>
    /// 촌장이 차례로 주는 부탁. 마을마다 네 가지가 있고, 하나를 끝내면 다음 부탁을 한다.
    /// 어디까지 했는지는 Places에 "마을 부탁"(끝낸 수), "마을 부탁 받음", "마을 부탁 기준"으로 적는다.
    /// </summary>
    public static class Errands
    {
        static readonly Dictionary<string, Job[]> All = new Dictionary<string, Job[]>
        {
            ["버섯마을"] = new[]
            {
                new Job { kind = JobKind.Cabbage, count = 5, gold = 120, ask = "마을 옆 밭에 양배추가 다 자랐어요. 뽑을 손이 모자라니 5개만 가져다줄래요?", thanks = "아주 싱싱하네요! 남는 양배추는 달팽이에게 먹여 보세요. 무척 좋아한답니다." },
                new Job { kind = JobKind.Catch, count = 3, gold = 150, gift = Craft.Net, gifts = 5, ask = "초원의 달팽이들이 심심해해요. 3마리와 친구가 되어 주세요.", thanks = "새 친구가 셋이나 생겼군요! 그물을 더 엮어 두었으니 가져가세요." },
                new Job { kind = JobKind.Bring, mat = Mat.Wood, count = 8, gold = 160, ask = "목장 울타리가 낡았어요. 나무 8개만 구해다 주겠어요?", thanks = "이제 울타리가 튼튼해지겠어요. 고마워요." },
                new Job { kind = JobKind.Hatch, count = 1, gold = 260, gift = Craft.Cake, gifts = 2, ask = "비바리움에서 새 식구가 태어나는 걸 보고 싶어요. 알을 하나 깨워 줄래요?", thanks = "작고 귀여워라! 꿀떡을 구웠으니 함께 나눠 드세요." }
            },
            ["조개 도시"] = new[]
            {
                new Job { kind = JobKind.Bring, mat = Mat.Sand, count = 15, gold = 170, ask = "소라집 바닥에 깔 고운 모래가 떨어졌어요. 15개만 가져다줄래요?", thanks = "발밑이 폭신해지겠어요." },
                new Job { kind = JobKind.Bring, mat = Mat.Pearl, count = 6, gold = 260, ask = "도시를 감싼 방울을 고치려면 물방울구슬 6개가 필요해요.", thanks = "방울이 다시 반짝이네요. 덕분에 모두 숨을 쉴 수 있어요." },
                new Job { kind = JobKind.Catch, count = 4, gold = 240, gift = Craft.StrongNet, gifts = 2, ask = "길 잃은 달팽이가 많아졌어요. 4마리만 데려가 보살펴 주세요.", thanks = "이제 마음이 놓여요. 튼튼한 그물을 드릴게요." },
                new Job { kind = JobKind.Cabbage, count = 8, gold = 240, ask = "뭍에서 나는 양배추 맛을 모두 궁금해해요. 8개만 가져다줄래요?", thanks = "아삭아삭하네요! 해초랑은 전혀 달라요." }
            },
            ["등불마을"] = new[]
            {
                new Job { kind = JobKind.Bring, mat = Mat.Glow, count = 5, gold = 220, ask = "등불에 넣을 빛가루가 떨어져 가요. 5개만 구해 줄래요?", thanks = "마을이 다시 환해지겠어요." },
                new Job { kind = JobKind.Bring, mat = Mat.Wood, count = 12, gold = 210, ask = "판잣길이 삐걱거려요. 고칠 나무 12개가 필요해요.", thanks = "이제 마음 놓고 걸어 다닐 수 있겠어요." },
                new Job { kind = JobKind.Catch, count = 5, gold = 300, gift = Craft.StrongNet, gifts = 2, ask = "안개 속에서 달팽이들이 길을 잃어요. 5마리만 데려가 주세요.", thanks = "고마워요. 이 그물은 늪에서도 잘 끊어지지 않아요." },
                new Job { kind = JobKind.Bring, mat = Mat.Honey, count = 5, gold = 260, ask = "머드 쉼터에서 쓸 꿀이 필요해요. 5개만 부탁할게요.", thanks = "진흙에 꿀을 섞으면 껍데기가 반들반들해진답니다." }
            },
            ["화덕마을"] = new[]
            {
                new Job { kind = JobKind.Bring, mat = Mat.Stone, count = 12, gold = 240, ask = "큰 화덕에 금이 갔어요. 메울 돌 12개를 가져다줄래요?", thanks = "불길이 다시 고르게 타오르는군요!" },
                new Job { kind = JobKind.Bring, mat = Mat.Wood, count = 15, gold = 280, ask = "화덕의 불을 지키려면 땔감이 넉넉해야 해요. 나무 15개를 부탁해요.", thanks = "오늘 밤도 마을이 따뜻하겠어요." },
                new Job { kind = JobKind.Catch, count = 6, gold = 380, gift = Craft.StrongNet, gifts = 3, ask = "분지에 달팽이가 너무 많아졌어요. 6마리만 데려가 돌봐 주세요.", thanks = "든든한 친구들이 될 거예요. 튼튼한 그물도 챙겨 가요." },
                new Job { kind = JobKind.Cabbage, count = 10, gold = 320, ask = "대장장이들은 늘 배가 고파요. 양배추 10개로 국을 끓여 주고 싶어요.", thanks = "큰 솥에 가득 끓여야겠어요. 모두 기뻐할 거예요!" }
            }
        };

        static GameManager Game => GameManager.Instance;

        static string Key(string village) => village + " 부탁";

        /// <summary>아직 남은 부탁이 있다</summary>
        public static bool Left(string village) => Game.Places[Key(village)] < All[village].Length;

        /// <summary>촌장의 다른 말 끝에 붙이는 줄</summary>
        public static PlaceChoice Choice(string title, string village) => new PlaceChoice { name = "마을의 부탁 듣기", side = () => Left(village) ? "" : "모두 끝냈어요", pick = () => Open(title, village) };

        public static void Open(string title, string village)
        {
            string key = Key(village), taken = key + " 받음", start = key + " 기준";
            int step = Game.Places[key];
            if (step >= All[village].Length)
            {
                PlacePage.Talk(title, new[] { "덕분에 마을에 걱정이 하나도 없어요. 언제든 놀러 와요." }, PlacePage.Close("또 올게요"));
                return;
            }
            var job = All[village][step];
            if (Game.Places[taken] == 0)
            {
                PlacePage.Open(title, () => job.ask,
                    new PlaceChoice
                    {
                        name = "맡을게요",
                        help = job.Goal,
                        side = () => job.Pay,
                        pick = () =>
                        {
                            Game.Places[taken] = 1;
                            Game.Places[start] = job.Now;
                            if (job.Ready(job.Now)) { Open(title, village); return; }
                            Game.ClosePage();
                            GameUI.Instance.Toast(job.Goal);
                        }
                    },
                    PlacePage.Close("다음에 할게요"));
                return;
            }
            int from = Game.Places[start];
            PlacePage.Open(title, () => job.Ready(from) ? "벌써 해냈군요!" : job.ask,
                new PlaceChoice
                {
                    name = job.Goal,
                    help = job.Ready(from) ? "눌러서 마치고 선물을 받습니다" : "아직 모자랍니다",
                    side = () => job.Line(from),
                    can = () => job.Ready(from),
                    pick = () =>
                    {
                        job.Finish();
                        Game.Places[key] = step + 1;
                        Game.Places[taken] = 0;
                        PlacePage.Open(title, () => job.thanks, step + 1 < All[village].Length
                            ? new[] { new PlaceChoice { name = "다음 부탁 듣기", pick = () => Open(title, village) }, PlacePage.Close("나가기") }
                            : new[] { PlacePage.Close("또 올게요") });
                    }
                },
                PlacePage.Close("나가기"));
        }
    }
}
