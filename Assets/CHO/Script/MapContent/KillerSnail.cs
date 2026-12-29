using DG.Tweening;
using UnityEngine;
using Curve = DG.Tweening.Ease;

namespace TinyWorld
{
    public class KillerSnail : SnailNpc
    {
        const string ChaseKey = "killer.chase", EscapedKey = "killer.escaped", FriendKey = "killer.friend";
        const float Speed = 1.2f, ClimbSpeed = 1.5f, Touch = 1.6f, TouchHeight = 2.5f, Near = 4f;
        const float StartDistance = 60f, DoorDistance = 6f, ShoutRange = 25f, SideView = 40f;

        [Tooltip("친구가 되면 꺼내 드는 칼")] public Transform[] knives;
        [Tooltip("가까이 쫓아오면서 하는 말")] public string[] shouts;
        [Tooltip("집 밖에서 이만큼(초) 잡히지 않으면 친구가 되어 살인달팽이를 얻는다. 시험할 때는 짧게")] public float friendSeconds = 1800f;
        [Tooltip("버틴 시간을 알려 주는 간격(초)")] public float noticeSeconds = 600f;

        bool shown = true, killed;
        float shoutLeft;

        bool Chasing => Game.Notes.Has(ChaseKey);
        static Vector3 Goal => HouseDoor.Inside != null ? HouseDoor.Inside.Step : Game.player.transform.position;

        public override bool Ready => !Chasing;

        protected override void Start()
        {
            base.Start();
            if (Game.Notes.Has(FriendKey)) { gameObject.SetActive(false); return; }
            foreach (var knife in knives) knife.gameObject.SetActive(Chasing);
            if (Chasing) Show(false);
        }

        public override void Use()
        {
            base.Use();
            if (Game.Page != Page.Talk) return;
            var view = Game.view;
            var way = Vector3.ProjectOnPlane(transform.position - Game.player.transform.position, Vector3.up);
            float turn = Mathf.DeltaAngle(view.Yaw, Quaternion.LookRotation(way).eulerAngles.y + SideView);
            DOTween.To(() => view.Yaw, yaw => view.Yaw = yaw, view.Yaw + turn, 0.6f).SetUpdate(true).SetLink(gameObject);
        }

        public override void Chosen(Dialogue.Choice choice)
        {
            base.Chosen(choice);
            if (!choice.startsChase) return;
            Game.Notes.Write(ChaseKey, 1f);
            DrawKnives();
        }

        protected override void Update()
        {
            killed |= Chasing && Game.player.IsDown;
            if (!Chasing || !Game.CanControl) { base.Update(); return; }
            if (Game.player.IsDown) return;
            if (!shown || killed && Vector3.Distance(transform.position, Goal) < StartDistance) Appear();
            killed = false;
            Chase();
            if (HouseDoor.Inside == null && !Game.player.IsDown) Escape();
        }

        void Escape()
        {
            float before = Game.Notes.Has(EscapedKey) ? Game.Notes.Read(EscapedKey) : 0f, now = before + Time.deltaTime;
            Game.Notes.Write(EscapedKey, now);
            if (now >= friendSeconds) { Befriend(); return; }
            if (before == 0f) GameUI.Instance.Toast($"{dialogue.speaker}에게 {Span(friendSeconds)} 동안 잡히지 마세요");
            else if (noticeSeconds > 0f && (int)(before / noticeSeconds) < (int)(now / noticeSeconds))
                GameUI.Instance.Toast($"{dialogue.speaker}에게서 {Span(now)} 버텼습니다. {Span(friendSeconds - now)} 남았습니다");
        }

        static string Span(float seconds) => seconds >= 60f ? $"{Mathf.RoundToInt(seconds / 60f)}분" : $"{Mathf.CeilToInt(seconds)}초";

        void Befriend()
        {
            Game.Notes.Write(FriendKey, 1f);
            Fx.LevelUp(transform.position, 1.8f);
            Game.Befriend(Game.database.SpeciesNamed("Snail_Killer"));
            GameUI.Instance.Banner(dialogue.speaker, "끝까지 잡히지 않아 진짜 친구가 되었습니다");
            gameObject.SetActive(false);
        }

        void DrawKnives()
        {
            var draw = DOTween.Sequence().SetUpdate(true).SetLink(gameObject);
            for (int i = 0; i < knives.Length; i++)
            {
                var knife = knives[i];
                knife.gameObject.SetActive(true);
                draw.Insert(i * 0.2f, knife.DOScale(0f, 0.35f).From().SetEase(Curve.OutBack));
                draw.Insert(i * 0.2f, knife.DOLocalRotate(new Vector3(130f, 0f, 0f), 0.35f).From().SetEase(Curve.OutBack));
                draw.InsertCallback(i * 0.2f + 0.05f, () => Sfx.Play(Sound.Dodge, 0.7f, 0.1f, 1.5f));
            }
            draw.Insert(0f, model.DOPunchPosition(Vector3.up * 0.4f, 0.8f, 5, 0.5f));
            Fx.Flash(transform.position + Vector3.up, Palette.Danger, 5f, 0.4f);
            Feel.Shake(0.15f);
        }

        void Show(bool value)
        {
            shown = value;
            model.gameObject.SetActive(value);
            nameTag.gameObject.SetActive(value);
        }

        void Appear()
        {
            var from = Goal - Game.player.transform.forward * StartDistance;
            from.y = WorldLayout.Height(from.x, from.z);
            transform.position = from;
            Show(true);
            GameUI.Instance.Toast($"{dialogue.speaker}가 다시 쫓아옵니다");
        }

        void Chase()
        {
            bool outside = HouseDoor.Inside == null;
            var goal = Goal;
            var at = transform.position;
            var way = Vector3.ProjectOnPlane(goal - at, Vector3.up);
            float gap = way.magnitude;
            if (outside && gap < Touch && Mathf.Abs(goal.y - at.y) < TouchHeight) Stab();

            at += way.normalized * Mathf.Min(Speed * Time.deltaTime, Mathf.Max(0f, gap - (outside ? 0f : DoorDistance)));
            float ground = WorldLayout.Height(at.x, at.z);
            at.y = Mathf.Max(ground, Mathf.MoveTowards(at.y, gap < Near ? goal.y : ground, ClimbSpeed * Time.deltaTime));
            transform.position = at;
            if (gap > 0.1f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(way), 4f * Time.deltaTime);

            float wave = Mathf.Sin(Time.time * 3f);
            model.localScale = new Vector3(1f - wave * 0.04f, 1f - wave * 0.04f, 1f + wave * 0.1f);

            shoutLeft -= Time.deltaTime;
            if (gap > ShoutRange || shoutLeft > 0f) return;
            shoutLeft = Random.Range(4f, 7f);
            Fx.WorldText(at + Vector3.up * 3f, shouts[Random.Range(0, shouts.Length)], Palette.Danger, 0.12f);
        }

        void Stab()
        {
            var player = Game.player;
            player.TakeDamage(player.MaxHp, Element.None, null);
            if (!player.IsDown) return;
            Game.Notes.Write(EscapedKey, 0f);
            Fx.Slash(player.Center, transform.forward, 2f);
            Sfx.Play(Sound.StrongHit);
        }
    }
}
