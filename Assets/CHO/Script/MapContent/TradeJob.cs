using System;
using System.Collections.Generic;
using UnityEngine;

namespace TinyWorld
{
    public class TradeJob : NpcJob
    {
        [Serializable]
        public class Trade
        {
            public Mat pay;
            public int payCount;
            public Mat get;
            public int getCount;

            public string Label => $"{Materials.Name(pay)} {payCount}개 → {Materials.Name(get)} {getCount}개";
        }

        public Trade[] trades;

        static Vivarium Bag => GameManager.Instance.Vivarium;

        public override List<TalkOption> Options
        {
            get
            {
                var options = new List<TalkOption>();
                for (int i = 0; i < trades.Length; i++)
                {
                    var trade = trades[i];
                    if (Bag.Whole(trade.pay) >= trade.payCount) options.Add(new TalkOption { number = i + 1, label = trade.Label, pick = () => Swap(trade) });
                }
                return options;
            }
        }

        static void Swap(Trade trade)
        {
            Bag.Give(trade.pay, -trade.payCount);
            Bag.Give(trade.get, trade.getCount);
            Sfx.Play(Sound.Click, 0.7f);
            GameUI.Instance.Toast($"{Materials.Name(trade.get)} {trade.getCount}개를 받았습니다");
        }
    }
}
