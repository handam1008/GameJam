namespace TinyWorld
{
    /// 짧게 반복되는 배경음악 세 곡
    public static class Composer
    {
        const Synth.Wave Tri = Synth.Wave.Triangle, Bell = Synth.Wave.Bell, Square = Synth.Wave.Square;

        static void Pad(Synth s, float at, float length, float volume, params int[] notes)
        {
            foreach (int n in notes)
            {
                s.Tone(at, length, Synth.Note(n), Synth.Note(n), volume, 0.25f, Tri, length * 0.25f);
                s.Tone(at, length, Synth.Note(n) * 1.004f, Synth.Note(n) * 1.004f, volume * 0.7f, 0.25f, Synth.Wave.Sine, length * 0.3f);
            }
        }

        static void Pluck(Synth s, float at, int note, float volume, float decay = 4f, Synth.Wave wave = Bell) =>
            s.Tone(at, 1.1f, Synth.Note(note), Synth.Note(note), volume, decay, wave);

        /// 들판: 밝고 느긋한 모험
        public static float[] Field()
        {
            const float beat = 60f / 104f;
            var s = new Synth(beat * 32);
            int[][] chords = { new[] { 48, 55, 64 }, new[] { 45, 52, 60 }, new[] { 41, 48, 57 }, new[] { 43, 50, 59 }, new[] { 48, 55, 64 }, new[] { 40, 52, 59 }, new[] { 41, 53, 57 }, new[] { 43, 50, 62 } };
            int[] melody = { 76, 0, 79, 81, 79, 0, 76, 74, 72, 0, 76, 0, 74, 72, 69, 0, 72, 0, 74, 77, 76, 0, 72, 0, 74, 0, 79, 0, 74, 0, 71, 0,
                             76, 0, 79, 84, 83, 0, 79, 0, 79, 0, 76, 0, 74, 0, 71, 0, 72, 74, 77, 0, 81, 0, 79, 77, 79, 0, 74, 0, 67, 0, 71, 0 };
            for (int bar = 0; bar < 8; bar++)
            {
                float t = bar * 4 * beat;
                Pad(s, t, beat * 4.2f, 0.05f, chords[bar][1], chords[bar][2], chords[bar][0] + 24);
                for (int b = 0; b < 4; b++) s.Tone(t + b * beat, beat * 0.9f, Synth.Note(chords[bar][b % 2 == 0 ? 0 : 1] - (b % 2 == 0 ? 0 : 12)), Synth.Note(chords[bar][b % 2 == 0 ? 0 : 1] - (b % 2 == 0 ? 0 : 12)), 0.2f, 3f, Tri);
                for (int e = 0; e < 8; e++)
                {
                    Pluck(s, t + e * beat * 0.5f, chords[bar][e % 3] + 12 + (e % 4 == 3 ? 12 : 0), 0.055f, 6f, Tri);
                    if (e % 2 == 1) s.Hiss(t + e * beat * 0.5f, 0.06f, 7000, 5000, 0.09f, 50);
                    int note = melody[bar * 8 + e];
                    if (note > 0) Pluck(s, t + e * beat * 0.5f, note, 0.17f, 3.2f);
                }
                s.Tone(t, 0.18f, 120, 48, 0.35f, 16);
                s.Tone(t + beat * 2.5f, 0.16f, 110, 48, 0.25f, 18);
            }
            return s.Finish(0.7f);
        }

        /// 비바리움: 오르골 왈츠
        public static float[] Vivarium()
        {
            const float beat = 60f / 92f;
            var s = new Synth(beat * 24);
            int[][] chords = { new[] { 53, 57, 60 }, new[] { 50, 57, 65 }, new[] { 46, 58, 62 }, new[] { 48, 58, 64 }, new[] { 53, 57, 60 }, new[] { 45, 57, 64 }, new[] { 46, 58, 65 }, new[] { 48, 55, 64 } };
            int[] melody = { 84, 0, 81, 0, 77, 79, 81, 0, 77, 0, 74, 0, 74, 0, 77, 0, 82, 81, 79, 0, 0, 0, 76, 0, 84, 0, 89, 0, 88, 86, 84, 0, 81, 0, 76, 0, 77, 0, 82, 0, 81, 79, 77, 0, 79, 0, 76, 0 };
            for (int bar = 0; bar < 8; bar++)
            {
                float t = bar * 3 * beat;
                Pad(s, t, beat * 3.2f, 0.035f, chords[bar]);
                Pluck(s, t, chords[bar][0], 0.16f, 2.5f, Tri);
                Pluck(s, t + beat, chords[bar][1] + 12, 0.07f);
                Pluck(s, t + beat * 2, chords[bar][2] + 12, 0.07f);
                for (int e = 0; e < 6; e++)
                {
                    int note = melody[bar * 6 + e];
                    if (note > 0) Pluck(s, t + e * beat * 0.5f, note, 0.16f, 2.6f);
                }
            }
            return s.Finish(0.6f);
        }

        /// 거인: 몰아치는 전투
        public static float[] Boss()
        {
            const float beat = 60f / 144f;
            var s = new Synth(beat * 32);
            int[] roots = { 38, 38, 34, 36, 38, 38, 41, 33 };
            int[] melody = { 74, 0, 0, 77, 0, 0, 81, 0, 80, 0, 77, 0, 74, 0, 0, 0, 70, 0, 0, 74, 0, 0, 77, 0, 76, 0, 72, 0, 67, 0, 69, 0,
                             74, 0, 0, 77, 0, 0, 81, 0, 86, 0, 84, 0, 81, 0, 0, 0, 77, 0, 81, 0, 84, 0, 81, 0, 80, 0, 76, 0, 73, 0, 76, 0 };
            for (int bar = 0; bar < 8; bar++)
            {
                float t = bar * 4 * beat;
                Pad(s, t, beat * 4.1f, 0.05f, roots[bar] + 12, roots[bar] + 19, roots[bar] + 24);
                for (int e = 0; e < 8; e++)
                {
                    float at = t + e * beat * 0.5f;
                    int bass = roots[bar] + (e % 4 == 3 ? 12 : 0);
                    s.Tone(at, beat * 0.45f, Synth.Note(bass), Synth.Note(bass), 0.17f, 5f, Square);
                    s.Hiss(at, 0.05f, 8000, 6000, 0.1f, 55);
                    if (e % 4 == 0 || e == 3) s.Tone(at, 0.2f, 150, 42, 0.55f, 14);
                    if (e % 4 == 2) s.Hiss(at, 0.16f, 5000, 1500, 0.32f, 18).Tone(at, 0.1f, 210, 150, 0.2f, 20);
                    int note = melody[bar * 8 + e];
                    if (note <= 0) continue;
                    s.Tone(at, beat * 0.95f, Synth.Note(note), Synth.Note(note), 0.09f, 2.2f, Square, 0.01f, 0.008f);
                    Pluck(s, at, note - 12, 0.09f);
                }
            }
            return s.Finish(0.75f);
        }
    }
}
