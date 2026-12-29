using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace TinyWorld
{
    /// <summary>놀이를 여는 달팽이. 말을 걸어 하겠다고 하면 숨어 있던 놀이가 나타난다.</summary>
    public class PlayKeeper : MonoBehaviour
    {
        const float LookRange = 12f, TurnSpeed = 5f, HopSeconds = 0.42f;

        [Tooltip("이름표와 대화창에 뜨는 이름")] public string speaker;
        [Tooltip("처음 만났을 때"), TextArea] public string[] first = new string[0];
        [Tooltip("놀이 방법. 처음 만났을 때만 말한다"), TextArea] public string[] rule = new string[0];
        [Tooltip("다시 만났을 때"), TextArea] public string[] again = new string[0];
        [Tooltip("할지 물어보는 말"), TextArea] public string ask;
        [Tooltip("다음에 하겠다고 했을 때"), TextArea] public string bye;
        [Tooltip("이 아래에 달팽이 모델을 넣는다")] public Transform model;
        [Tooltip("머리 위에 떠 있는 새싹. 놀이하는 동안 숨는다")] public Transform sprout;
        public WorldLabel nameTag;

        Quaternion home;
        float hop, high;
        int hops;
        bool near;

        static GameManager Game => GameManager.Instance;
        string MetKey => "play.met." + speaker;

        void Awake()
        {
            home = model.localRotation;
            high = sprout.localPosition.y;
            nameTag.gameObject.SetActive(false);
        }

        public void Hop(int times)
        {
            hops = times;
            hop = 0f;
        }

        void Update()
        {
            var toPlayer = Vector3.ProjectOnPlane(Game.player.transform.position - transform.position, Vector3.up);
            bool close = toPlayer.magnitude < LookRange;
            if (close != near)
            {
                near = close;
                nameTag.gameObject.SetActive(near);
                if (near && MiniGame.Now == null) Hop(2);
            }
            var goal = near && toPlayer.sqrMagnitude > 0.01f ? Quaternion.LookRotation(toPlayer) : transform.rotation * home;
            model.rotation = Quaternion.Slerp(model.rotation, goal, TurnSpeed * Time.deltaTime);

            float breath = Mathf.Sin(Time.time * 2.6f), up = 0f;
            if (hops > 0)
            {
                hop += Time.deltaTime / HopSeconds;
                up = Mathf.Sin(Mathf.Min(hop, 1f) * Mathf.PI) * 0.7f;
                if (hop >= 1f)
                {
                    hop = 0f;
                    hops--;
                }
            }
            model.localPosition = new Vector3(model.localPosition.x, up, model.localPosition.z);
            model.localScale = new Vector3(1f - breath * 0.02f, 1f + breath * 0.035f, 1f - breath * 0.02f);

            sprout.gameObject.SetActive(MiniGame.Now == null);
            sprout.localPosition = new Vector3(0f, high + up + Mathf.Sin(Time.time * 2f) * 0.12f, 0f);
            sprout.Rotate(0f, 60f * Time.deltaTime, 0f);
        }

        /// <summary>인사하고, 덧붙일 말을 한 뒤 놀이를 할지 묻는다</summary>
        public void Invite(string extra, Action start)
        {
            var lines = Game.Notes.Has(MetKey) ? again : first.Concat(rule);
            Game.Notes.Write(MetKey, 1f);
            Ask(lines.Append(extra == "" ? ask : extra + "\n" + ask).ToArray(), "할래!", start);
        }

        public void Ask(string[] lines, string yes, Action start) => GameUI.Instance.talk.Open(speaker, lines,
            new TalkOption { number = 1, label = yes, pick = () => { Hop(3); start(); } },
            new TalkOption { number = 2, label = "다음에 할게", question = bye, next = new List<TalkOption>() });
    }
}
