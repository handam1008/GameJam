using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using static TinyWorld.TinyWorldAssets;
using static TinyWorld.TinyWorldBuilder;

namespace TinyWorld
{
    public static class MoodBuilder
    {
        struct Recipe
        {
            public string region, top, mid, horizon, cloud, cloudShade, sunDisk, sun, shadow, fog;
            public float cover, power, pitch, yaw, cloudShadow, near, far, max;
            public float exposure, contrast, saturation, warmth, tint, vignette, bloom;
        }

        static readonly Recipe[] Recipes =
        {
            new Recipe { region = "plain", top = "4A78C8", mid = "9CC4E4", horizon = "FFD2A6", cloud = "FFF4E0", cloudShade = "DFC5EE", sunDisk = "FFE6BC", sun = "FFE6BC", shadow = "675E95", fog = "DDCDBC",
                cover = 0.5f, power = 1.2f, pitch = 43f, yaw = -38f, cloudShadow = 0.45f, near = 70f, far = 420f, max = 0.82f, exposure = 0.28f, contrast = 6f, saturation = 12f, vignette = 0.24f, bloom = 0.38f },
            new Recipe { region = "lake", top = "1F6FC4", mid = "72C3EC", horizon = "D8F4F2", cloud = "FFFFFF", cloudShade = "A9D3EE", sunDisk = "FFFBE8", sun = "FFF7E2", shadow = "3E6BA6", fog = "BFE6EE",
                cover = 0.38f, power = 1.3f, pitch = 56f, yaw = -30f, cloudShadow = 0.25f, near = 90f, far = 460f, max = 0.8f, exposure = 0.3f, contrast = 8f, saturation = 16f, warmth = -14f, vignette = 0.18f, bloom = 0.45f },
            new Recipe { region = "fire", top = "2B1420", mid = "7A2B26", horizon = "FF8038", cloud = "A8452F", cloudShade = "3A1A22", sunDisk = "FF7A3A", sun = "FF9A5C", shadow = "5A1F35", fog = "9C3F2A",
                cover = 0.78f, power = 1.15f, pitch = 25f, yaw = -52f, cloudShadow = 0.5f, near = 35f, far = 230f, max = 0.9f, exposure = 0.12f, contrast = 16f, saturation = 10f, warmth = 12f, tint = 4f, vignette = 0.36f, bloom = 0.7f },
            new Recipe { region = "desert", top = "6FA8C8", mid = "E9DDB4", horizon = "FFE7AE", cloud = "FFF6DC", cloudShade = "EBCF9C", sunDisk = "FFF2C4", sun = "FFF0C6", shadow = "A8663F", fog = "F2D9A0",
                cover = 0.12f, power = 1.4f, pitch = 68f, yaw = -38f, cloudShadow = 0f, near = 45f, far = 300f, max = 0.9f, exposure = 0.26f, contrast = 15f, saturation = 2f, warmth = 18f, vignette = 0.2f, bloom = 0.6f },
            new Recipe { region = "wind", top = "3C9CC8", mid = "9BE4DC", horizon = "F3FBD8", cloud = "FFFFFF", cloudShade = "B4E2E0", sunDisk = "FFFBE0", sun = "FFF9DC", shadow = "3F8A8C", fog = "C9F0E0",
                cover = 0.68f, power = 1.12f, pitch = 48f, yaw = -58f, cloudShadow = 0.75f, near = 90f, far = 440f, max = 0.78f, exposure = 0.2f, contrast = 4f, saturation = 14f, warmth = -4f, tint = -8f, vignette = 0.18f, bloom = 0.4f },
            new Recipe { region = "swamp", top = "39504E", mid = "6E8A78", horizon = "A9B98A", cloud = "8FA391", cloudShade = "4F645F", sunDisk = "C9D6A0", sun = "C4D2A8", shadow = "26453F", fog = "81997F",
                cover = 0.9f, power = 0.8f, pitch = 36f, yaw = -30f, cloudShadow = 0.3f, near = 10f, far = 95f, max = 0.94f, exposure = 0.12f, contrast = 2f, saturation = -20f, warmth = -4f, tint = -10f, vignette = 0.38f, bloom = 0.5f },
            new Recipe { region = "earth", top = "3F7F86", mid = "A9CF97", horizon = "FFE39A", cloud = "FFF3C8", cloudShade = "C0CF9E", sunDisk = "FFD77A", sun = "FFDC94", shadow = "2F5A3E", fog = "BCC97E",
                cover = 0.55f, power = 1.25f, pitch = 33f, yaw = -44f, cloudShadow = 0.7f, near = 35f, far = 260f, max = 0.84f, exposure = 0.24f, contrast = 12f, saturation = 14f, warmth = 14f, tint = -6f, vignette = 0.3f, bloom = 0.5f },
            new Recipe { region = "coral", top = "2C8FD0", mid = "7FE0DC", horizon = "FFC2B8", cloud = "FFF0EC", cloudShade = "F2B4C8", sunDisk = "FFF1D6", sun = "FFF0DA", shadow = "7A5AA8", fog = "FAD0CC",
                cover = 0.42f, power = 1.32f, pitch = 60f, yaw = -26f, cloudShadow = 0.2f, near = 90f, far = 440f, max = 0.8f, exposure = 0.32f, contrast = 6f, saturation = 22f, warmth = 4f, tint = 8f, vignette = 0.18f, bloom = 0.5f },
            new Recipe { region = "mount", top = "1E1A4A", mid = "5D4A9C", horizon = "E39AC8", cloud = "B79AE0", cloudShade = "4A3A86", sunDisk = "FFD2EC", sun = "E8D0F4", shadow = "332A74", fog = "8A6FB4",
                cover = 0.6f, power = 1.1f, pitch = 30f, yaw = -38f, cloudShadow = 0.35f, near = 45f, far = 300f, max = 0.86f, exposure = 0.2f, contrast = 14f, saturation = 6f, warmth = -10f, tint = 14f, vignette = 0.36f, bloom = 0.75f },
            new Recipe { region = "pen", top = "56688E", mid = "B99AA8", horizon = "FFAE88", cloud = "F2C6B4", cloudShade = "8C7C9C", sunDisk = "FFB48A", sun = "FFC7A2", shadow = "524A6E", fog = "C49C98",
                cover = 0.62f, power = 1.0f, pitch = 20f, yaw = -60f, cloudShadow = 0.3f, near = 30f, far = 210f, max = 0.9f, exposure = 0.18f, contrast = 4f, saturation = -16f, warmth = 8f, tint = 4f, vignette = 0.32f, bloom = 0.45f }
        };

        public static RegionMood[] Build(Transform parent) => Recipes.Select((recipe, i) => BuildMood(recipe, parent, i)).ToArray();

        static RegionMood BuildMood(Recipe r, Transform parent, int index)
        {
            var mood = Group($"Mood_{r.region}", parent).gameObject.AddComponent<RegionMood>();
            mood.region = r.region;
            mood.sky = Material($"Moods/Sky_{r.region}", "Sky", m =>
            {
                m.SetColor("_TopColor", Hex(r.top));
                m.SetColor("_MidColor", Hex(r.mid));
                m.SetColor("_HorizonColor", Hex(r.horizon));
                m.SetColor("_CloudColor", Hex(r.cloud));
                m.SetColor("_CloudShade", Hex(r.cloudShade));
                m.SetFloat("_CloudCover", r.cover);
                m.SetColor("_SunColor", Hex(r.sunDisk).Bright(2.2f));
            });
            mood.volume = mood.gameObject.AddComponent<Volume>();
            mood.volume.isGlobal = true;
            mood.volume.priority = 0.1f + index * 0.01f;
            mood.volume.weight = index == 0 ? 1f : 0f;
            mood.volume.sharedProfile = Profile($"Moods/Volume_{r.region}", p =>
            {
                var color = p.Add<ColorAdjustments>();
                color.postExposure.Override(r.exposure);
                color.contrast.Override(r.contrast);
                color.saturation.Override(r.saturation);
                var balance = p.Add<WhiteBalance>();
                balance.temperature.Override(r.warmth);
                balance.tint.Override(r.tint);
                p.Add<Vignette>().intensity.Override(r.vignette);
                p.Add<Bloom>().intensity.Override(r.bloom);
            });
            Color middle = Hex(r.mid), shadow = Hex(r.shadow);
            mood.look = new RegionMood.Look
            {
                sun = Hex(r.sun),
                sunIntensity = r.power,
                sunAngle = new Vector2(r.pitch, r.yaw),
                shadow = shadow,
                cloudShadow = r.cloudShadow,
                fog = Hex(r.fog),
                fogRange = new Vector3(r.near, r.far, r.max),
                ambientSky = (middle * 0.36f).Alpha(1f),
                ambientSide = (Color.Lerp(shadow, middle, 0.35f) * 0.38f).Alpha(1f),
                ambientGround = (Hex(r.horizon) * 0.17f).Alpha(1f)
            };
            return mood;
        }

        static Color Hex(string value)
        {
            ColorUtility.TryParseHtmlString("#" + value, out var color);
            return color;
        }
    }
}
