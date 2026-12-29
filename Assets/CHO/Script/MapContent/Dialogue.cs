using System;
using UnityEngine;

namespace TinyWorld
{
    [CreateAssetMenu(menuName = "TinyWorld/대화")]
    public class Dialogue : ScriptableObject
    {
        [Serializable]
        public class Choice
        {
            [Tooltip("고르는 글")] public string label;
            [Tooltip("고르면 이어서 하는 말. 비우면 바로 끝난다. 일을 시작하면 여기서 무엇으로 할지 묻는다"), TextArea] public string[] reply;
            [Tooltip("고르면 이 NPC의 일(경주 등)을 시작한다")] public bool startsJob;
            [Tooltip("일에 고를 것이 없을 때 하는 말"), TextArea] public string[] notReady;
            [Tooltip("고르면 이 NPC가 따라다니기 시작한다")] public bool startsChase;
        }

        [Tooltip("이름표와 대화창에 뜨는 이름")] public string speaker;
        [Tooltip("처음 대답을 고르기 전까지 뜨는 이름. 비우면 처음부터 진짜 이름이 뜬다")] public string alias;
        [Tooltip("처음 만났을 때"), TextArea] public string[] first;
        [Tooltip("다시 만났을 때"), TextArea] public string[] again;
        [Tooltip("마지막 말에서 고르는 것")] public Choice[] choices;
    }
}
