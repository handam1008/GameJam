using UnityEngine;

namespace TinyWorld
{
    /// 음원 파일 없이 소리를 합성한다. 실제 음원이 생기면 Sfx의 클립만 바꾸면 된다.
    public class Synth
    {
        public const int Rate = 22050;
        public enum Wave { Sine, Triangle, Square, Bell }

        public readonly float[] Data;
        uint noise = 22222;

        public Synth(float seconds) => Data = new float[(int)(seconds * Rate)];

        // 스레드에서도 쓸 수 있게 UnityEngine.Random을 쓰지 않는다.
        float Noise()
        {
            noise ^= noise << 13; noise ^= noise >> 17; noise ^= noise << 5;
            return noise / (float)uint.MaxValue * 2f - 1f;
        }

        static float Sample(Wave wave, double phase)
        {
            float x = (float)(phase - System.Math.Floor(phase));
            float sine = Mathf.Sin(x * Mathf.PI * 2f);
            switch (wave)
            {
                case Wave.Triangle: return 1f - 4f * Mathf.Abs(x - 0.5f);
                case Wave.Square: return Mathf.Clamp(sine * 4f, -1f, 1f) * 0.6f;
                case Wave.Bell: return sine * 0.7f + Mathf.Sin(x * Mathf.PI * 8f) * 0.2f + Mathf.Sin(x * Mathf.PI * 12f) * 0.1f;
                default: return sine;
            }
        }

        static float Envelope(float t, float duration, float attack, float decay)
        {
            float fadeIn = Mathf.Clamp01(t / Mathf.Max(0.005f, attack));
            float fadeOut = Mathf.Clamp01((duration - t) / 0.012f);
            return fadeIn * fadeOut * Mathf.Exp(-t * decay);
        }

        public Synth Tone(float at, float duration, float from, float to, float volume, float decay = 6f, Wave wave = Wave.Sine, float attack = 0.005f, float vibrato = 0f)
        {
            int start = (int)(at * Rate), count = (int)(duration * Rate);
            double phase = 0;
            for (int i = 0; i < count; i++)
            {
                int index = start + i;
                float t = i / (float)Rate;
                float frequency = Mathf.Lerp(from, to, t / duration) * (1f + vibrato * Mathf.Sin(t * 38f));
                phase += frequency / Rate;
                // 끝을 넘는 소리는 앞으로 이어 붙여 반복 재생이 자연스럽다.
                Data[index % Data.Length] += Sample(wave, phase) * volume * Envelope(t, duration, attack, decay);
            }
            return this;
        }

        public Synth Hiss(float at, float duration, float cutoffFrom, float cutoffTo, float volume, float decay = 6f, float attack = 0.005f)
        {
            int start = (int)(at * Rate), count = (int)(duration * Rate);
            float low = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)Rate;
                float k = 1f - Mathf.Exp(-2f * Mathf.PI * Mathf.Lerp(cutoffFrom, cutoffTo, t / duration) / Rate);
                low += (Noise() - low) * k;
                Data[(start + i) % Data.Length] += low * volume * Envelope(t, duration, attack, decay);
            }
            return this;
        }

        public static float Note(int midi) => 440f * Mathf.Pow(2f, (midi - 69) / 12f);

        public Synth Chime(float at, float spacing, float volume, params int[] notes)
        {
            for (int i = 0; i < notes.Length; i++)
                Tone(at + i * spacing, 0.7f, Note(notes[i]), Note(notes[i]), volume, 5.5f, Wave.Bell);
            return this;
        }

        public float[] Finish(float peak = 0.85f)
        {
            float max = 0.001f;
            foreach (float s in Data) max = Mathf.Max(max, Mathf.Abs(s));
            float gain = Mathf.Min(1.6f, peak / max);
            for (int i = 0; i < Data.Length; i++) Data[i] *= gain;
            return Data;
        }
    }
}
