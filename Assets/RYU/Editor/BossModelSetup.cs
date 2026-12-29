using UnityEditor;
using UnityEngine;

namespace TinyWorld
{
    /// 친구들이 올린 보스 FBX로 게임용 모델 프리팹을 만들어 종 데이터에 넣는다.
    /// 에디터가 스크립트를 불러올 때마다 확인하고, 모델이 비어 있을 때만 한 번 만든다.
    [InitializeOnLoad]
    static class BossModelSetup
    {
        static BossModelSetup() => EditorApplication.delayCall += Fill;

        [MenuItem("TinyWorld/보스 모델 채우기")]
        static void Fill()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            Give("Snail_CoralKing", PlaceholderModels.CoralKingSnail);
            Give("Snail_ForgotKing", PlaceholderModels.ForgotKingSnail);
        }

        static void Give(string species, System.Func<GameObject> build)
        {
            var data = AssetDatabase.LoadAssetAtPath<SpeciesData>($"{TinyWorldAssets.Root}/Data/{species}.asset");
            if (data == null || data.model != null) return;
            var model = build();
            if (model == null) return;
            data.model = model;
            EditorUtility.SetDirty(data);
            AssetDatabase.SaveAssets();
            Debug.Log($"[TinyWorld] {data.displayName} 모델을 만들어 넣었습니다: {AssetDatabase.GetAssetPath(model)}");
        }
    }
}
