using TinyWorld;
using UnityEngine;

namespace BasePlus
{
    /// 잠자리채 모델을 우리 것으로 바꾼다. SnailPlus가 만든 데이터 사본만 고치므로 원본은 그대로다.
    public static class NetModels
    {
        static readonly string[] Names = { "BugNet", "LongNet", "BigNet" };
        static readonly GameObject[] covers = new GameObject[2];

        /// 플레이어가 첫 무기를 꺼내기 전에 부른다.
        public static void Put(GameDatabase database)
        {
            for (int i = 0; i < Names.Length && i < database.weapons.Length; i++)
            {
                var model = Resources.Load<GameObject>("Nets/" + Names[i]);
                if (model != null) database.weapons[i] = model;
            }
            covers[0] = Resources.Load<GameObject>("Nets/RedCover");
            covers[1] = Resources.Load<GameObject>("Nets/GreenCover");
            if (covers[0] != null) database.netCover = covers[0];
            // 달팽이 안장도 처음에 쓰던 모양으로 되돌린다.
            var saddle = Resources.Load<GameObject>("Saddle");
            if (saddle != null) database.saddle = saddle;
        }

        /// 달팽이를 덮는 그물도 손에 든 잠자리채와 같은 색으로 맞춘다.
        public static void Match(GameManager game)
        {
            int tier = game.Workshop.WeaponTier;
            var cover = covers[tier == 1 || tier == 2 ? 1 : 0];
            if (cover != null) game.database.netCover = cover;
        }
    }
}
