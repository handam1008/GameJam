namespace TinyWorld
{
    /// <summary>숨 공방: 물방울구슬을 받고 물속에서 버티는 시간을 늘려 준다.</summary>
    public class BreathShop : TownPlace
    {
        const string Key = "숨 공방";
        const float StepSeconds = 15f;

        static readonly Cost[][] Prices =
        {
            new[] { new Cost { mat = Mat.Pearl, count = 5 } },
            new[] { new Cost { mat = Mat.Pearl, count = 10 } }
        };

        /// <summary>늘어난 숨(초)</summary>
        public static float Extra => Game.Places[Key] * StepSeconds;

        static int Step => Game.Places[Key];
        static bool Full => Step >= Prices.Length;
        static float Seconds => Game.Hazards.airSeconds + Extra;

        protected override void Open() => PlacePage.Open(title,
            () => Full ? $"지금 숨은 {Seconds:0}초예요.\n더 늘릴 수 없을 만큼 튼튼한 물방울이에요." : $"지금 숨은 {Seconds:0}초예요.\n물방울구슬을 주면 머리에 쓰는 물방울을 더 크게 불어 줄게요.\n<size=24>{Purse}</size>",
            new PlaceChoice
            {
                name = "숨 15초 늘리기",
                side = () => Full ? "다 늘렸어요" : Tag(Prices[Step]),
                can = () => !Full && Affords(Prices[Step]),
                pick = () =>
                {
                    Buy(Prices[Step]);
                    Game.Places[Key]++;
                    GameUI.Instance.Toast($"숨이 {Seconds:0}초로 늘었습니다");
                }
            },
            PlacePage.Close("나가기"));
    }
}
