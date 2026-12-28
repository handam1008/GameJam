using System.Collections.Generic;
using UnityEngine;

namespace TinyWorld
{
    public enum Sound
    {
        Shoot, Hit, StrongHit, Hurt, Dodge, Summon, Recall, Beam, Capture, Deny, Click, Faint,
        Fire, Water, Wind, Earth, ShieldBlock, ShieldBreak, Warning, Slam, Roar, Gate, Birth, EnterJar, Fanfare,
        Step, Jump, LevelUp, Orb, Eat, Craft, Page, Hover
    }

    public class Sfx : MonoBehaviour
    {
        public enum Track { Field, Vivarium, Boss }

        public static float MusicVolume = 0.5f;
        public static float SfxVolume = 0.8f;
        static Sfx instance;

        readonly Dictionary<Sound, AudioClip> clips = new Dictionary<Sound, AudioClip>();
        readonly Dictionary<Sound, float> lastPlayed = new Dictionary<Sound, float>();
        readonly AudioClip[] tracks = new AudioClip[3];
        readonly System.Threading.Tasks.Task<float[]>[] composing = new System.Threading.Tasks.Task<float[]>[3];
        readonly AudioSource[] voices = new AudioSource[14];
        AudioSource musicA, musicB;
        Track wanted = Track.Field;
        Track playing = (Track)(-1);
        int nextVoice;

        void Awake()
        {
            instance = this;
            for (int i = 0; i < voices.Length; i++) voices[i] = Source(false);
            musicA = Source(true);
            musicB = Source(true);
            BuildEffects();
            System.Func<float[]>[] composers = { Composer.Field, Composer.Vivarium, Composer.Boss };
            for (int i = 0; i < composers.Length; i++)
            {
#if UNITY_WEBGL && !UNITY_EDITOR
                composing[i] = System.Threading.Tasks.Task.FromResult(composers[i]());
#else
                composing[i] = System.Threading.Tasks.Task.Run(composers[i]);
#endif
            }
        }

        AudioSource Source(bool loop)
        {
            var s = gameObject.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.loop = loop;
            s.spatialBlend = 0f;
            return s;
        }

        static AudioClip Clip(string name, float[] data)
        {
            var clip = AudioClip.Create(name, data.Length, 1, Synth.Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        void Add(Sound sound, Synth synth, float peak = 0.8f) => clips[sound] = Clip(sound.ToString(), synth.Finish(peak));

        void BuildEffects()
        {
            const Synth.Wave tri = Synth.Wave.Triangle, bell = Synth.Wave.Bell, square = Synth.Wave.Square;
            Add(Sound.Shoot, new Synth(0.2f).Tone(0, 0.18f, 980, 420, 0.5f, 16, tri).Tone(0, 0.12f, 1960, 1200, 0.2f, 24), 0.45f);
            Add(Sound.Hit, new Synth(0.16f).Hiss(0, 0.12f, 3500, 500, 0.8f, 26).Tone(0, 0.12f, 300, 130, 0.7f, 22), 0.6f);
            Add(Sound.StrongHit, new Synth(0.4f).Hiss(0, 0.25f, 5000, 400, 0.9f, 13).Tone(0, 0.3f, 240, 60, 1f, 11).Tone(0.02f, 0.3f, 1320, 1760, 0.3f, 9, bell), 0.9f);
            Add(Sound.Hurt, new Synth(0.3f).Tone(0, 0.26f, 380, 140, 0.8f, 10, square).Hiss(0, 0.12f, 1500, 300, 0.6f, 18), 0.7f);
            Add(Sound.Dodge, new Synth(0.32f).Hiss(0, 0.3f, 600, 3800, 0.8f, 6, 0.06f), 0.5f);
            Add(Sound.Summon, new Synth(0.9f).Hiss(0, 0.3f, 800, 5000, 0.3f, 6, 0.08f).Chime(0.05f, 0.06f, 0.4f, 72, 76, 79, 84), 0.6f);
            Add(Sound.Recall, new Synth(0.7f).Chime(0, 0.06f, 0.4f, 84, 79, 72), 0.45f);
            Add(Sound.Beam, new Synth(1f).Tone(0, 0.95f, 1500, 180, 0.4f, 1.2f, tri, 0.03f, 0.06f).Tone(0, 0.95f, 2250, 270, 0.25f, 1.5f, Synth.Wave.Sine, 0.03f, 0.09f).Hiss(0, 0.9f, 4000, 700, 0.18f, 1.5f), 0.65f);
            Add(Sound.Capture, new Synth(1.5f).Chime(0, 0.09f, 0.45f, 72, 76, 79, 84, 88).Tone(0, 0.2f, 160, 90, 0.4f, 14), 0.8f);
            Add(Sound.Deny, new Synth(0.3f).Tone(0, 0.12f, 220, 210, 0.6f, 8, square).Tone(0.13f, 0.14f, 175, 165, 0.6f, 8, square), 0.45f);
            Add(Sound.Click, new Synth(0.08f).Tone(0, 0.07f, 1250, 900, 0.7f, 45, tri), 0.45f);
            Add(Sound.Faint, new Synth(0.8f).Tone(0, 0.7f, 620, 130, 0.7f, 3.5f, tri, 0.01f, 0.05f), 0.6f);
            Add(Sound.Fire, new Synth(1f).Hiss(0, 0.95f, 2200, 260, 1f, 4).Tone(0, 0.5f, 130, 45, 0.9f, 6), 0.95f);
            Add(Sound.Water, new Synth(1f).Hiss(0, 0.9f, 900, 3200, 0.7f, 4, 0.05f).Tone(0.02f, 0.15f, 380, 950, 0.4f, 9).Tone(0.14f, 0.15f, 460, 1180, 0.35f, 9).Tone(0.27f, 0.2f, 340, 860, 0.35f, 9), 0.85f);
            Add(Sound.Wind, new Synth(1.1f).Hiss(0, 1.05f, 500, 5200, 0.9f, 2.2f, 0.18f).Tone(0, 0.9f, 520, 980, 0.12f, 2.5f, Synth.Wave.Sine, 0.2f, 0.03f), 0.8f);
            Add(Sound.Earth, new Synth(1f).Hiss(0, 0.8f, 700, 120, 1f, 5).Tone(0, 0.7f, 95, 38, 1.1f, 5).Hiss(0.16f, 0.3f, 1500, 300, 0.5f, 10), 1f);
            Add(Sound.ShieldBlock, new Synth(0.5f).Tone(0, 0.45f, 1850, 1800, 0.4f, 9, bell).Tone(0, 0.45f, 2790, 2760, 0.2f, 11, bell), 0.4f);
            Add(Sound.ShieldBreak, new Synth(1.8f).Hiss(0, 1.1f, 8000, 1200, 0.8f, 4).Tone(0, 0.8f, 110, 35, 1f, 5).Chime(0.02f, 0.035f, 0.3f, 96, 91, 88, 84, 93, 79), 1f);
            Add(Sound.Warning, new Synth(0.7f).Tone(0, 0.65f, 190, 420, 0.5f, 0.8f, tri, 0.1f), 0.45f);
            Add(Sound.Slam, new Synth(1.2f).Tone(0, 1f, 105, 28, 1.3f, 4.5f).Hiss(0, 0.8f, 1800, 90, 1f, 6), 1f);
            Add(Sound.Roar, new Synth(2f).Tone(0, 1.8f, 92, 52, 0.8f, 1.2f, square, 0.15f, 0.13f).Tone(0, 1.8f, 139, 74, 0.5f, 1.2f, square, 0.15f, 0.17f).Hiss(0, 1.7f, 900, 200, 0.9f, 1.4f, 0.12f), 1f);
            Add(Sound.Gate, new Synth(3f).Hiss(0, 2.9f, 220, 160, 1.6f, 0.4f, 0.2f).Tone(0, 2.9f, 48, 40, 0.8f, 0.3f, Synth.Wave.Sine, 0.2f, 0.1f), 0.8f);
            Add(Sound.Birth, new Synth(1.8f).Chime(0, 0.12f, 0.4f, 79, 84, 88, 91, 96), 0.7f);
            Add(Sound.Step, new Synth(0.1f).Hiss(0, 0.08f, 900, 250, 0.8f, 40).Tone(0, 0.06f, 130, 80, 0.5f, 40), 0.4f);
            Add(Sound.Jump, new Synth(0.22f).Tone(0, 0.2f, 260, 640, 0.6f, 9, tri).Hiss(0, 0.1f, 700, 1800, 0.25f, 20), 0.5f);
            Add(Sound.LevelUp, new Synth(2.2f).Chime(0, 0.075f, 0.42f, 67, 71, 74, 79, 83, 86, 91).Tone(0.5f, 1.4f, Synth.Note(79), Synth.Note(79), 0.35f, 1.6f, bell).Tone(0.5f, 1.4f, Synth.Note(55), Synth.Note(55), 0.4f, 1.8f, tri).Hiss(0, 0.6f, 900, 7000, 0.2f, 3, 0.2f), 0.9f);
            Add(Sound.Orb, new Synth(0.35f).Chime(0, 0.035f, 0.4f, 84, 91), 0.45f);
            Add(Sound.Eat, new Synth(0.4f).Hiss(0, 0.07f, 2400, 700, 0.8f, 30).Hiss(0.12f, 0.07f, 2000, 600, 0.7f, 30).Tone(0.2f, 0.16f, 520, 880, 0.4f, 10, tri), 0.6f);
            Add(Sound.Craft, new Synth(0.7f).Hiss(0, 0.06f, 2600, 900, 0.8f, 34).Hiss(0.13f, 0.06f, 2600, 900, 0.8f, 34).Chime(0.26f, 0.07f, 0.4f, 79, 84, 88), 0.65f);
            Add(Sound.Page, new Synth(0.22f).Hiss(0, 0.2f, 1400, 4200, 0.6f, 12, 0.05f), 0.4f);
            Add(Sound.Hover, new Synth(0.05f).Tone(0, 0.045f, 1700, 1500, 0.5f, 60, tri), 0.25f);
            Add(Sound.EnterJar, new Synth(1.3f).Tone(0, 1.1f, 260, 1900, 0.35f, 1.4f, tri, 0.03f, 0.05f).Chime(0.35f, 0.08f, 0.25f, 84, 88, 91, 96), 0.6f);
            Add(Sound.Fanfare, new Synth(2.8f).Chime(0, 0.13f, 0.4f, 67, 72, 76).Tone(0.4f, 1.6f, Synth.Note(79), Synth.Note(79), 0.45f, 1.4f, bell).Tone(0.4f, 1.6f, Synth.Note(76), Synth.Note(76), 0.35f, 1.4f, bell).Tone(0.4f, 1.6f, Synth.Note(72), Synth.Note(72), 0.35f, 1.4f, bell).Tone(0.4f, 1.6f, Synth.Note(48), Synth.Note(48), 0.4f, 1.5f, tri), 0.9f);
        }

        public static Sound Of(Element e) => e == Element.Fire ? Sound.Fire : e == Element.Water ? Sound.Water : e == Element.Wind ? Sound.Wind : Sound.Earth;

        public static void Play(Sound sound, float volume = 1f, float pitchRange = 0.08f, float pitch = 1f)
        {
            if (instance.lastPlayed.TryGetValue(sound, out float last) && Time.unscaledTime - last < 0.04f) return;
            instance.lastPlayed[sound] = Time.unscaledTime;
            var voice = instance.voices[instance.nextVoice++ % instance.voices.Length];
            voice.clip = instance.clips[sound];
            voice.pitch = pitch + Random.Range(-pitchRange, pitchRange);
            voice.volume = volume * SfxVolume;
            voice.Play();
        }

        public static void PlayMusic(Track track) => instance.wanted = track;

        void Update()
        {
            for (int i = 0; i < composing.Length; i++)
            {
                if (composing[i] == null || !composing[i].IsCompleted) continue;
                tracks[i] = Clip(((Track)i).ToString(), composing[i].Result);
                composing[i] = null;
            }
            if (wanted != playing && tracks[(int)wanted] != null)
            {
                playing = wanted;
                (musicA, musicB) = (musicB, musicA);
                musicA.clip = tracks[(int)wanted];
                musicA.volume = 0f;
                musicA.Play();
            }
            musicA.volume = Mathf.MoveTowards(musicA.volume, MusicVolume, Time.unscaledDeltaTime * 0.6f);
            musicB.volume = Mathf.MoveTowards(musicB.volume, 0f, Time.unscaledDeltaTime * 0.6f);
        }
    }
}
