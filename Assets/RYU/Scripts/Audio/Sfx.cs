using System.Collections.Generic;
using DevLib.SoundSystem.Runtime;
using UnityEngine;

namespace TinyWorld
{
    public enum Sound
    {
        Hit, StrongHit, Hurt, Dodge, Summon, Recall, Beam, Capture, Deny, Click, Faint,
        Fire, Water, Wind, Earth, ShieldBlock, ShieldBreak, Warning, Slam, Roar, Gate, Birth, EnterJar, Fanfare,
        Step, Jump, LevelUp, Orb, Eat, Craft, Page, Hover
    }

    public class Sfx : MonoBehaviour
    {
        public enum Track { Field, Vivarium, Boss }

        static Sfx instance;

        readonly Dictionary<Sound, SoundClipSO> clips = new Dictionary<Sound, SoundClipSO>();
        readonly Dictionary<Sound, float> lastPlayed = new Dictionary<Sound, float>();
        readonly SoundClipSO[] tracks = new SoundClipSO[3];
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
            for (int i = 0; i < tracks.Length; i++) tracks[i] = Resources.Load<SoundClipSO>("Sounds/Music" + (Track)i);
        }

        AudioSource Source(bool loop)
        {
            var s = gameObject.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.loop = loop;
            s.spatialBlend = 0f;
            return s;
        }

        void Add(Sound sound, Synth synth, float peak)
        {
            float[] samples = synth.Finish(peak);
            var data = ScriptableObject.CreateInstance<SoundClipSO>();
            data.clip = AudioClip.Create(sound.ToString(), samples.Length, 1, Synth.Rate, false);
            data.clip.SetData(samples, 0);
            data.endTime = data.clip.length;
            clips[sound] = data;
        }

        void BuildEffects()
        {
            const Synth.Wave tri = Synth.Wave.Triangle, square = Synth.Wave.Square;
            Add(Sound.Hurt, new Synth(0.3f).Tone(0, 0.26f, 380, 140, 0.8f, 10, square).Hiss(0, 0.12f, 1500, 300, 0.6f, 18), 0.7f);
            Add(Sound.EnterJar, new Synth(1.3f).Tone(0, 1.1f, 260, 1900, 0.35f, 1.4f, tri, 0.03f, 0.05f).Chime(0.35f, 0.08f, 0.25f, 84, 88, 91, 96), 0.6f);
            foreach (Sound sound in System.Enum.GetValues(typeof(Sound)))
            {
                var data = Resources.Load<SoundClipSO>("Sounds/" + sound);
                if (data != null) clips[sound] = data;
            }
        }

        public static Sound Of(Element e) => e == Element.Fire ? Sound.Fire : e == Element.Water || e == Element.Ice ? Sound.Water : e == Element.Wind ? Sound.Wind : Sound.Earth;

        public static void Play(Sound sound, float volume = 1f, float pitchRange = 0.08f, float pitch = 1f)
        {
            if (instance.lastPlayed.TryGetValue(sound, out float last) && Time.unscaledTime - last < 0.04f) return;
            instance.lastPlayed[sound] = Time.unscaledTime;
            var voice = instance.voices[instance.nextVoice++ % instance.voices.Length];
            var data = instance.clips[sound];
            voice.clip = data.clip;
            voice.pitch = data.pitch * pitch + Random.Range(-pitchRange, pitchRange);
            voice.volume = data.volume * volume * Settings.Effects;
            voice.time = data.startTime;
            voice.Play();
            voice.SetScheduledEndTime(AudioSettings.dspTime + (data.endTime - data.startTime) / voice.pitch + 0.05f);
        }

        public static void PlayMusic(Track track) => instance.wanted = track;

        void Update()
        {
            if (wanted != playing)
            {
                playing = wanted;
                (musicA, musicB) = (musicB, musicA);
                musicA.clip = tracks[(int)wanted].clip;
                musicA.volume = 0f;
                musicA.Play();
            }
            musicA.volume = Mathf.MoveTowards(musicA.volume, Settings.Music * tracks[(int)playing].volume, Time.unscaledDeltaTime * 0.6f);
            musicB.volume = Mathf.MoveTowards(musicB.volume, 0f, Time.unscaledDeltaTime * 0.6f);
        }
    }
}
