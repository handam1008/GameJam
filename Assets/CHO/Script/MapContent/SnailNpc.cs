using UnityEngine;

namespace TinyWorld
{
    public class SnailNpc : Interactable
    {
        const float LookRange = 9f, TurnSpeed = 4f;

        public Dialogue dialogue;
        [Tooltip("고르면 시작하는 일. 없으면 비운다")] public NpcJob job;
        [Tooltip("이 아래에 달팽이 모델을 넣는다")] public Transform model;
        public WorldLabel nameTag;

        Quaternion home;

        protected static GameManager Game => GameManager.Instance;
        string MetKey => "met." + dialogue.name;

        public override string Prompt => "E 이야기하기";
        bool Met => Game.Notes.Has(MetKey);
        public string Speaker => Met || string.IsNullOrEmpty(dialogue.alias) ? dialogue.speaker : dialogue.alias;
        public string[] Greeting => Met ? dialogue.again : dialogue.first;

        protected virtual void Start()
        {
            home = transform.rotation;
            nameTag.SetText(Speaker);
        }

        protected virtual void Update()
        {
            var toPlayer = Vector3.ProjectOnPlane(Game.player.transform.position - transform.position, Vector3.up);
            var goal = toPlayer.magnitude < LookRange ? Quaternion.LookRotation(toPlayer) : home;
            transform.rotation = Quaternion.Slerp(transform.rotation, goal, TurnSpeed * Time.deltaTime);
            float breath = Mathf.Sin(Time.time * 2.6f);
            model.localScale = new Vector3(1f - breath * 0.02f, 1f + breath * 0.035f, 1f - breath * 0.02f);
        }

        public override void Use() => GameUI.Instance.talk.Open(this);
        public virtual void Chosen(Dialogue.Choice choice) => Remember();

        public void Remember()
        {
            Game.Notes.Write(MetKey, 1f);
            nameTag.SetText(Speaker);
        }
    }
}
