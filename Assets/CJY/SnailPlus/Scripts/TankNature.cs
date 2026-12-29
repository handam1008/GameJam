using System;
using System.Collections.Generic;
using System.Linq;
using TinyWorld;
using UnityEngine;
using Object = UnityEngine.Object;

namespace SnailPlus
{
    /// 비바리움에 놓는 환경물만 카툰풍 모델로 바꾼다. 바깥에 자라는 것은 원래 모습 그대로다.
    /// 모델은 CJY/VivariumNature/Resources/TankNature에 환경물 데이터와 같은 이름으로 둔다.
    public static class TankNature
    {
        static readonly Dictionary<PropData, GameObject> outside = new Dictionary<PropData, GameObject>();
        // 바깥 모델을 새로 만든 뒤로는 비바리움에도 같은 모델을 놓는다. 예전 비바리움 모델을 쓰려면 true로 바꾼다
        static readonly bool toys = false;

        /// 원본 데이터는 그대로 두고 사본만 고친다. 저장은 이름으로 찾으므로 이름은 같아야 한다.
        public static PropData[] Dress(PropData[] props)
        {
            outside.Clear();
            if (!toys) return props;
            return props.Select(source =>
            {
                var model = Resources.Load<GameObject>("TankNature/" + source.name);
                if (model == null) return source;
                var copy = Object.Instantiate(source);
                copy.name = source.name;
                copy.model = model;
                outside[copy] = source.model;
                return copy;
            }).ToArray();
        }

        /// 바깥에 자라는 모습
        public static GameObject Wild(PropData prop) => outside.TryGetValue(prop, out var wild) ? wild : prop.model;

        /// 바깥에 심는 순간에만 원래 모습을 쓴다. 데이터가 하나라서 담은 것을 그대로 비바리움에 놓을 수 있다.
        public static ShrinkableProp Plant(PropData prop, Vector3 at, Action onTaken)
        {
            if (!outside.TryGetValue(prop, out var wild)) return ShrinkableProp.Spawn(prop, at, onTaken);
            var tank = prop.model;
            prop.model = wild;
            try { return ShrinkableProp.Spawn(prop, at, onTaken); }
            finally { prop.model = tank; }
        }
    }
}
