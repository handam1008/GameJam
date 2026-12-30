using System.Collections.Generic;
using System.Linq;
using TinyWorld;
using UnityEngine;
using UnityEngine.UI;

namespace BasePlus
{
    /// 업적 그림에 찍혀 있는 옛 달팽이를 지금 모델로 다시 그려 넣는다. 그림 파일의 이름이 업적 이름과 같다.
    public class AchievementFaces
    {
        static readonly Dictionary<string, string[]> snails = new Dictionary<string, string[]>
        {
            ["catch1"] = new[] { "Mushroom" }, ["catch10"] = new[] { "Jam", "Leaf", "Ice" }, ["snail5"] = new[] { "Leaf" }, ["race"] = new[] { "Fossil", "Flower", "Wind" },
            ["guardian1"] = new[] { "WindBoss" }, ["dive"] = new[] { "DeepSea" }, ["catch30"] = new[] { "Turban", "Sun", "Moon", "Jam", "Grass" },
            ["snail12"] = new[] { "Iceberg" }, ["surf"] = new[] { "Surf" }, ["lava"] = new[] { "Volcano" }, ["glide"] = new[] { "Wind" }, ["alpha"] = new[] { "Killer" },
            ["racewin3"] = new[] { "Cheating" }, ["generation3"] = new[] { "Beach", "Beach", "Beach" }, ["dexfull"] = new[] { "Iceberg", "GreatTree", "Volcano", "Mushroom", "Obsidian" },
            ["catch100"] = new[] { "GreatTree" }, ["shiny"] = new[] { "PingPing" }
        };

        // 비바리움 화면에서 업적 알림을 띄울 높이. 알 칸과 보관함 버튼 사이의 빈 곳
        const float FieldAt = 130f, TankAt = -235f;

        readonly Host host;
        readonly AchievementPanel panel;
        readonly AchievementCard card;
        readonly GameObject statue;

        public AchievementFaces(Host host)
        {
            this.host = host;
            panel = Object.FindAnyObjectByType<AchievementPanel>(FindObjectsInactive.Include);
            card = Object.FindAnyObjectByType<AchievementCard>(FindObjectsInactive.Include);
            statue = Resources.Load<GameObject>("Statues/Picture");
        }

        public void Late()
        {
            if (card != null)
            {
                Renew(card.picture);
                var box = (RectTransform)card.transform;
                box.anchoredPosition = new Vector2(box.anchoredPosition.x, host.Game.VivariumOpen ? TankAt : FieldAt);
            }
            if (panel == null || !panel.isActiveAndEnabled) return;
            Renew(panel.picture);
            foreach (var cell in panel.cells) Renew(cell.picture);
        }

        void Renew(RawImage image)
        {
            var old = image.texture;
            if (old == null || old is RenderTexture) return;
            var now = Of(old.name);
            if (now != null) image.texture = now;
        }

        Texture Of(string id)
        {
            if (statue != null && id == "statue") return Portraits.Of(statue);
            if (statue != null && id == "statue10") return Portraits.Group(new[] { statue, statue, statue });
            if (!snails.TryGetValue(id, out var names)) return null;
            var models = names.Select(n => host.Game.database.SpeciesNamed("Snail_" + n)).Where(s => s != null).Select(s => s.model).ToArray();
            return models.Length == 0 ? null : models.Length == 1 ? Portraits.Of(models[0]) : Portraits.Group(models);
        }
    }
}
