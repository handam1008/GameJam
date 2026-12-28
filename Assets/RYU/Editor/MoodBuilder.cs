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
            new Recipe { region = "plain", top = "3C78CC", mid = "93C6EA", horizon = "FFE2BC", cloud = "FFFAEE", cloudShade = "A9BCDC", sunDisk = "FFE9C0", sun = "FFE8C2", shadow = "56709A", fog = "C4D4DC",
                cover = 0.5f, power = 1.35f, pitch = 40f, yaw = -38f, cloudShadow = 0.4f, near = 60f, far = 1500f, max = 0.86f, exposure = 0.16f, contrast = 10f, saturation = 10f, vignette = 0.22f, bloom = 0.4f },
            new Recipe { region = "lake", top = "1F6FC4", mid = "72C3EC", horizon = "DCF2F2", cloud = "FFFFFF", cloudShade = "98C0E0", sunDisk = "FFFBE8", sun = "FFF4DC", shadow = "44709E", fog = "B8DCE8",
                cover = 0.38f, power = 1.4f, pitch = 50f, yaw = -30f, cloudShadow = 0.25f, near = 70f, far = 1600f, max = 0.84f, exposure = 0.16f, contrast = 10f, saturation = 12f, warmth = -8f, vignette = 0.18f, bloom = 0.45f },
            new Recipe { region = "fire", top = "33181E", mid = "86332A", horizon = "FF8A42", cloud = "BC5434", cloudShade = "3C1C20", sunDisk = "FF8A48", sun = "FFA468", shadow = "5C2A34", fog = "A04A32",
                cover = 0.86f, power = 1.35f, pitch = 27f, yaw = -52f, cloudShadow = 0.4f, near = 30f, far = 620f, max = 0.9f, exposure = 0.14f, contrast = 16f, saturation = 8f, warmth = 10f, tint = 2f, vignette = 0.34f, bloom = 0.7f },
            new Recipe { region = "desert", top = "4E94C8", mid = "BFD6D0", horizon = "FFE6B2", cloud = "FFF6DE", cloudShade = "DDBE94", sunDisk = "FFF2C4", sun = "FFECC0", shadow = "94644E", fog = "EED2A2",
                cover = 0.2f, power = 1.5f, pitch = 46f, yaw = -38f, cloudShadow = 0f, near = 50f, far = 950f, max = 0.88f, exposure = 0.1f, contrast = 14f, saturation = 4f, warmth = 12f, vignette = 0.2f, bloom = 0.5f },
            new Recipe { region = "wind", top = "3288CC", mid = "8FD4E6", horizon = "F4F6DC", cloud = "FFFFFF", cloudShade = "A4CCDC", sunDisk = "FFFBE0", sun = "FFF6D6", shadow = "44808E", fog = "C0E4E0",
                cover = 0.56f, power = 1.35f, pitch = 44f, yaw = -58f, cloudShadow = 0.6f, near = 70f, far = 1600f, max = 0.84f, exposure = 0.12f, contrast = 8f, saturation = 12f, warmth = -2f, tint = -4f, vignette = 0.18f, bloom = 0.4f },
            new Recipe { region = "swamp", top = "3E5854", mid = "748E7C", horizon = "B4C296", cloud = "9CB09C", cloudShade = "52685F", sunDisk = "D4DEA8", sun = "D2DCAE", shadow = "2C4C46", fog = "8BA388",
                cover = 0.95f, power = 1.0f, pitch = 38f, yaw = -30f, cloudShadow = 0.2f, near = 8f, far = 210f, max = 0.93f, exposure = 0.18f, contrast = 6f, saturation = -8f, warmth = -4f, tint = -8f, vignette = 0.34f, bloom = 0.5f },
            new Recipe { region = "earth", top = "3F7F9E", mid = "A6CCA8", horizon = "FFE0A0", cloud = "FFF3D0", cloudShade = "AEBE9A", sunDisk = "FFD77A", sun = "FFDA92", shadow = "3C5E50", fog = "C6C48C",
                cover = 0.5f, power = 1.45f, pitch = 34f, yaw = -44f, cloudShadow = 0.45f, near = 35f, far = 760f, max = 0.86f, exposure = 0.16f, contrast = 12f, saturation = 2f, warmth = 3f, tint = -4f, vignette = 0.28f, bloom = 0.5f },
            new Recipe { region = "coral", top = "2584D0", mid = "7CD8E4", horizon = "FFD8C4", cloud = "FFF8F2", cloudShade = "C8BAD4", sunDisk = "FFF1D6", sun = "FFEED6", shadow = "5E74A8", fog = "D8E0E0",
                cover = 0.44f, power = 1.4f, pitch = 48f, yaw = -26f, cloudShadow = 0.2f, near = 80f, far = 1600f, max = 0.84f, exposure = 0.14f, contrast = 10f, saturation = 14f, warmth = 4f, tint = 4f, vignette = 0.18f, bloom = 0.5f },
            new Recipe { region = "mount", top = "28508E", mid = "86AEDC", horizon = "F6DCE0", cloud = "F6F4FC", cloudShade = "93A2CC", sunDisk = "FFEAD8", sun = "FFE8D6", shadow = "4A6098", fog = "B4C6E0",
                cover = 0.6f, power = 1.35f, pitch = 32f, yaw = -38f, cloudShadow = 0.3f, near = 45f, far = 1000f, max = 0.88f, exposure = 0.12f, contrast = 12f, saturation = 6f, warmth = -8f, tint = 4f, vignette = 0.28f, bloom = 0.55f },
            new Recipe { region = "pen", top = "4C6C9C", mid = "BCA8B0", horizon = "FFBC8C", cloud = "FFD6BC", cloudShade = "8A84A0", sunDisk = "FFBC90", sun = "FFC89E", shadow = "4E5676", fog = "CEB0A4",
                cover = 0.55f, power = 1.3f, pitch = 24f, yaw = -60f, cloudShadow = 0.25f, near = 30f, far = 640f, max = 0.88f, exposure = 0.18f, contrast = 8f, saturation = -2f, warmth = 8f, tint = 2f, vignette = 0.3f, bloom = 0.45f }
        };

        public static RegionMood[] Build(Transform parent) => Recipes.Select((recipe, i) => BuildMood(recipe, parent, i)).ToArray();

        static RegionMood BuildMood(Recipe r, Transform parent, int index)
        {
            var mood = Group($"Mood_{r.region}", parent).gameObject.AddComponent<RegionMood>();
            mood.region = r.region;
            mood.sky = Material($"Moods/Sky_{r.region}", "Sky", m =>
            {
                m.SetTexture("_CloudMap", AssetDatabase.LoadAssetAtPath<Texture>($"{Root}/Nature/Textures/SkyClouds.png"));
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
