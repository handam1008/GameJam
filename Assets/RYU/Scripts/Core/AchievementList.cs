using System;
using System.Collections.Generic;
using System.Linq;

namespace TinyWorld
{
    public static class AchievementList
    {
        public static readonly Achievement[] All =
        {
            Easy("catch1", "첫 친구", "달팽이 1마리 잡기", 1, g => g.CreaturesCaught),
            Easy("catch5", "북적북적", "달팽이 5마리 잡기", 5, g => g.CreaturesCaught),
            Easy("catch10", "달팽이 부자", "달팽이 10마리 잡기", 10, g => g.CreaturesCaught),
            Easy("dex3", "도감 첫 장", "도감에 3종 적기", 3, g => g.Dex.Found),
            Easy("summon", "나와라!", "달팽이 꺼내기", 1, Feat(Feats.Summon)),
            Easy("snail5", "쑥쑥 크는 중", "레벨 5 달팽이 갖기", 5, BestSnail),
            Easy("level3", "초보 채집가", "레벨 3 되기", 3, g => g.player.Growth.Level),
            Easy("level5", "제법 채집가", "레벨 5 되기", 5, g => g.player.Growth.Level),
            Easy("gather1", "첫 채집", "꽃이나 나무를 1번 담기", 1, g => g.PropsCaught),
            Easy("gather30", "손이 바쁘다", "꽃이나 나무를 30번 담기", 30, g => g.PropsCaught),
            Easy("strongnet", "질긴 게 좋아", "튼튼한 그물 갖기", 1, g => g.Workshop.Count(Craft.StrongNet)),
            Easy("cake", "꿀떡꿀떡", "꿀떡 갖기", 1, g => g.Workshop.Count(Craft.Cake)),
            Easy("saddle", "탈 준비 완료", "달팽이 안장 만들기", 1, g => g.Workshop.Count(Craft.Saddle)),
            Easy("ride", "느려도 괜찮아", "달팽이 타기", 1, Feat(Feats.Ride)),
            Easy("vivarium", "작은 세상", "비바리움 펼치기", 1, Feat(Feats.Vivarium)),
            Easy("decor", "첫 인테리어", "비바리움에 장식 놓기", 1, Feat(Feats.Decor)),
            Easy("birth1", "안녕, 아가", "알 1개 깨우기", 1, g => g.Births),
            Easy("tower1", "높은 곳이 좋아", "전망탑 1곳 오르기", 1, Done(LandmarkKind.Tower)),
            Easy("tower3", "멀리 보는 눈", "전망탑 3곳 오르기", 3, Done(LandmarkKind.Tower)),
            Easy("statue", "잠을 깨워서 미안", "석상 1곳 깨우기", 1, Done(LandmarkKind.Statue)),
            Easy("chest1", "이게 웬 떡", "보물 상자 1개 열기", 1, Done(LandmarkKind.Chest)),
            Easy("chest5", "보물 냄새", "보물 상자 5개 열기", 5, Done(LandmarkKind.Chest)),
            Easy("nest", "둥지 발견", "둥지에서 알 꺼내기", 1, Done(LandmarkKind.Nest)),
            Easy("region3", "동네 한 바퀴", "지역 3곳 가 보기", 3, Feat(Feats.Region)),
            Easy("region5", "길 위의 채집가", "지역 5곳 가 보기", 5, Feat(Feats.Region)),
            Easy("climb", "달팽이처럼", "벽에 붙어 오르기", 1, Feat(Feats.Climb)),
            Easy("house", "실례합니다", "마을 집에 들어가기", 1, Feat(Feats.House)),
            Easy("talk", "말이 통하네", "주민과 이야기하기", 1, Feat(Feats.Talk)),
            Easy("race", "출발선에 서다", "달팽이 경주에 나가기", 1, Feat(Feats.Race)),
            Easy("guardian1", "수호신을 넘어", "수호신 1마리 이기기", 1, g => g.GuardiansDefeated),
            Easy("dew", "톡!", "커다란 이슬방울 터뜨리기", 1, Feat(Feats.Dew)),
            Easy("berry", "길가의 간식", "다쳤을 때 길가 열매 먹기", 1, Feat(Feats.Berry)),
            Easy("dive", "숨 참기", "물속에서 숨을 절반까지 참기", 1, Feat(Feats.Dive)),

            Normal("catch30", "달팽이 박사", "달팽이 30마리 잡기", 30, g => g.CreaturesCaught),
            Normal("dex15", "두꺼운 도감", "도감에 15종 적기", 15, g => g.Dex.Found),
            Normal("level12", "베테랑 채집가", "레벨 12 되기", 12, g => g.player.Growth.Level),
            Normal("snail12", "든든한 친구", "레벨 12 달팽이 갖기", 12, BestSnail),
            Normal("birth5", "대가족", "알 5개 깨우기", 5, g => g.Births),
            Normal("tower8", "전망탑 단골", "전망탑 8곳 오르기", 8, Done(LandmarkKind.Tower)),
            Normal("chest15", "보물 사냥꾼", "보물 상자 15개 열기", 15, Done(LandmarkKind.Chest)),
            Normal("region10", "세계 일주", "지역 10곳 모두 가 보기", 10, Feat(Feats.Region)),
            Normal("guardian4", "관문을 열다", "수호신 4마리 모두 이기기", 4, g => g.GuardiansDefeated),
            Normal("racewin1", "일등이다!", "달팽이 경주에서 1등 하기", 1, Feat(Feats.RaceWin)),
            Normal("racebet", "믿고 걸었어", "골드를 걸고 경주에서 1등 하기", 1, Feat(Feats.RaceBetWin)),
            Normal("surf", "파도를 타고", "서핑팽이를 타고 물 위 달리기", 1, Feat(Feats.Surf)),
            Normal("lava", "앗 뜨거", "화산달팽이를 타고 용암 위 지나기", 1, Feat(Feats.Lava)),
            Normal("glide", "바람을 타고", "바람 달팽이를 타고 3초 동안 떠 있기", 1, Feat(Feats.Glide)),
            Normal("alpha", "우두머리 등장", "우두머리 달팽이 이기기", 1, Feat(Feats.Alpha)),
            Normal("house5", "마당발", "마을 집 5곳 모두 들어가기", 5, Feat(Feats.House)),
            Normal("racewin3", "경주장의 단골", "달팽이 경주에서 3번 1등 하기", 3, Feat(Feats.RaceWin)),
            Normal("generation3", "손주까지 봤어", "3세대 달팽이 얻기", 3, g => Owned(g).Select(c => c.generation).DefaultIfEmpty().Max()),
            Normal("ride3km", "달팽이 마라톤", "달팽이를 타고 3,000m 달리기", 3000, Feat(Feats.RideMeters)),
            Normal("statue10", "모두 일어나세요", "석상 10곳 모두 깨우기", 10, Done(LandmarkKind.Statue)),
            Normal("netgun", "최고의 채집 도구", "그물 총 만들기", 1, g => g.Workshop.Count(Craft.NetGun)),

            Hard("tower13", "모든 하늘 아래", "전망탑 13곳 모두 오르기", 13, Done(LandmarkKind.Tower)),
            Hard("boss", "거대 군소도 한 병에", "거대 군소 잡기", 1, Feat(Feats.Boss)),
            Hard("dexfull", "살아 있는 백과사전", "도감 33종 모두 채우기", 33, g => g.Dex.Found),
            Hard("catch100", "달팽이 대부", "달팽이 100마리 잡기", 100, g => g.CreaturesCaught),
            Hard("shiny", "반짝이는 아이", "교배로 몸이 빛나는 달팽이 얻기", 1, g => Owned(g).Count(c => c.Has(Trait.Shiny))),
        };

        static Achievement Easy(string id, string title, string help, int goal, Func<GameManager, int> progress) => new Achievement(Tier.Easy, id, title, help, goal, progress);
        static Achievement Normal(string id, string title, string help, int goal, Func<GameManager, int> progress) => new Achievement(Tier.Normal, id, title, help, goal, progress);
        static Achievement Hard(string id, string title, string help, int goal, Func<GameManager, int> progress) => new Achievement(Tier.Hard, id, title, help, goal, progress);

        static Func<GameManager, int> Feat(string feat) => g => g.Achievements.Count(feat);
        static Func<GameManager, int> Done(LandmarkKind kind) => g => Landmark.All.Count(l => l.kind == kind && l.Done);
        static int BestSnail(GameManager game) => game.database.species.Max(game.Dex.BestLevel);
        static IEnumerable<CreatureInstance> Owned(GameManager game) => game.Vivarium.Residents.Concat(game.Vivarium.Box);
    }
}
