using System.Collections;
using System.Reflection;
using SnailPlus;
using TinyWorld;
using UnityEngine;
using UnityEngine.UI;

namespace BasePlus
{
    /// 시작 화면의 제목을 바꾸고, 저장한 자리에서 띄운다. 저장이 없으면 씬에 놓인 처음 자리 그대로다.
    public class TitleSpot
    {
        const string Title = "P@NGWORLD", OldTitle = "TINY WORLD";
        const float BackSpace = 2.4f, ChestHeight = 1.3f;

        static readonly FieldInfo Saved = typeof(GameManager).GetField("saved", BindingFlags.Instance | BindingFlags.NonPublic);

        readonly GameManager game;
        readonly bool placed;
        object kept;
        bool done, held;
        PlusLate care;
        IDictionary residents;
        FieldInfo gather, glow;

        /// 씬이 열린 직후, 다른 컴포넌트의 Start보다 먼저 부른다.
        public TitleSpot(GameManager game)
        {
            this.game = game;
            foreach (var label in Object.FindAnyObjectByType<GameUI>().titleLogo.GetComponentsInChildren<Text>(true))
                if (label.text == OldTitle) label.text = Title;
            // 시작 화면에 있는 동안 근처 달팽이가 덤비지 않게, 싸움 상대 목록에서 잠시 빠져 있는다.
            Combatant.All.Remove(game.player);
            if (!game.HasSave) return;
            var data = Saved?.GetValue(game) as SaveData ?? SaveData.Load();
            if (data == null || data.mapWidth != WorldLayout.Size.x || BaseSave.Load().Bare) return;
            game.player.Teleport(data.position);
            game.player.transform.rotation = Quaternion.Euler(0f, OpenYaw(data.position, data.yaw), 0f);
            game.view.Yaw = data.yaw;
            placed = true;
        }

        /// 시작 화면의 카메라는 등 뒤에 붙는다. 등 뒤가 벽이면 트인 쪽으로 돌려 세운다.
        float OpenYaw(Vector3 position, float yaw)
        {
            Physics.SyncTransforms();
            var chest = position + Vector3.up * ChestHeight;
            foreach (float turn in new[] { 0f, 45f, -45f, 90f, -90f, 135f, -135f, 180f })
            {
                var back = Quaternion.Euler(0f, yaw + turn, 0f) * Vector3.back;
                bool blocked = false;
                foreach (var hit in Physics.SphereCastAll(chest, 0.3f, back, BackSpace, WorldLayout.Solid, QueryTriggerInteraction.Ignore))
                    blocked |= !hit.collider.transform.IsChildOf(game.player.transform);
                if (!blocked) return yaw + turn;
            }
            return yaw;
        }

        /// 시작 화면은 비바리움을 보여 주기만 한다. 이어하기를 누르기 전에는 모으기, 알 부화, 회복, 돌봄 수치, 단축키가 모두 멈춘다.
        void Hold()
        {
            // 두 쪽 모두 첫 프레임의 준비는 마친 뒤에 멈춘다.
            if (game.tank.Sim == null || Plus.Book == null) return;
            if (residents == null) residents = typeof(VivariumTank).GetField("residents", BindingFlags.Instance | BindingFlags.NonPublic)?.GetValue(game.tank) as IDictionary;
            if (residents != null)
                foreach (var resident in residents.Values)
                {
                    gather ??= resident.GetType().GetField("gather");
                    glow ??= resident.GetType().GetField("glow");
                    gather?.SetValue(resident, 0f);
                    glow?.SetValue(resident, 0f);
                }
            if (care == null) care = Object.FindAnyObjectByType<PlusLate>();
            if (care == null) return;
            care.enabled = false;
            game.enabled = false;
            held = true;
        }

        void LetGo()
        {
            held = false;
            care.enabled = true;
            game.enabled = true;
        }

        public void Update()
        {
            if (done) return;
            if (game.InTitle) { Hold(); return; }
            if (held) LetGo();
            if (!game.CanControl)
            {
                // 이미 저장한 자리에 서 있으니, 화면을 껐다 켜며 다시 옮기는 순서를 건너뛴다.
                if (placed && kept == null && Saved != null)
                {
                    kept = Saved.GetValue(game);
                    Saved.SetValue(game, null);
                }
                return;
            }
            done = true;
            if (kept != null) Saved.SetValue(game, kept);
            if (!Combatant.All.Contains(game.player)) Combatant.All.Add(game.player);
        }
    }
}
