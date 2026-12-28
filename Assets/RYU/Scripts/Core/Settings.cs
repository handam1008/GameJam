using UnityEngine;

namespace TinyWorld
{
    public static class Settings
    {
        public static float Music { get => PlayerPrefs.GetFloat("music", 0.5f); set => PlayerPrefs.SetFloat("music", value); }
        public static float Effects { get => PlayerPrefs.GetFloat("effects", 0.8f); set => PlayerPrefs.SetFloat("effects", value); }
        public static float Look { get => PlayerPrefs.GetFloat("look", 1f); set => PlayerPrefs.SetFloat("look", value); }
    }
}
