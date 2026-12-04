using BarudakBogor.Numerics;

namespace BarudakBogor.Game.Audio;

/// <summary>
/// Synthesises original Pop Sunda music inspired by Doel Sumbang's iconic West Java folk-pop style:
/// acoustic guitar strums, sparkling Sundanese kacapi arpeggios, warm electric piano chords,
/// melodic Pop Sunda hooks with suling cengkok ornaments, walking electric bass, and a fused
/// pop-kit + kendang Sunda groove. Everything loops seamlessly without external audio files.
/// </summary>
public static class Music
{
    public const int Rate = 22_050;

    private static float MidiToHz(float midi) => 440f * MathF.Pow(2f, (midi - 69f) / 12f);

    /// <summary>
    /// Daytime theme: "Sore di Kota Bogor" — relaxed 102 BPM Pop Sunda storytelling groove in D minor / F major
    /// with acoustic guitar strumming, kacapi sparkle, Rhodes pad, kendang Sunda + pop drums, and suling cengkok.
    /// </summary>
    public static float[] Day() => ComposePopSundaDay();

    /// <summary>
    /// Night &amp; rain theme: "Rintik Hujan di Bogor" — tender 76 BPM acoustic Pop Sunda ballad in D minor
    /// with fingerpicked guitar, kacapi, warm electric piano swells, gentle kendang pulse, and lyrical suling.
    /// </summary>
    public static float[] Night() => ComposePopSundaNight();

    /// <summary>
    /// Angkot radio: "Joged Pop Sunda" — upbeat 118 BPM A-minor Doel Sumbang joged-pop groove
    /// with lively kendang jaipong-pop, punchy off-beat strums, bouncy bass, retro keyboard stabs, and suling hook.
    /// </summary>
    public static float[] PopSundaRadio() => ComposePopSundaRadio();

    /// <summary>Backward-compatible entry point used by the angkot radio channel.</summary>
    public static float[] Dangdut() => PopSundaRadio();

    // ------------------------------------------------------------------ 1. Daytime Pop Sunda (102 BPM, D minor / F major)

    private static float[] ComposePopSundaDay()
    {
        const float tempo = 102f;
        const int bars = 16;
        float beat = 60f / tempo;
        float[] mix = new float[(int)(bars * 4 * beat * Rate)];

        // Classic Doel Sumbang 16-bar verse + chorus harmonic journey:
        // Verse (bars 0..7):  Dm | C | Bb | A7 | Dm | C | Gm | A7
        // Chorus (bars 8..15): F | C | Dm | Am | Bb | F | Gm | A7
        (int Bass, int[] Chord)[] prog =
        [
            (38, [50, 53, 57, 62]), // Dm
            (36, [48, 52, 55, 60]), // C
            (34, [46, 50, 53, 58]), // Bb
            (33, [45, 49, 55, 57]), // A7
            (38, [50, 53, 57, 62]), // Dm
            (36, [48, 52, 55, 60]), // C
            (43, [46, 50, 55, 58]), // Gm
            (33, [45, 49, 55, 57]), // A7
            (41, [48, 53, 57, 60]), // F
            (36, [48, 52, 55, 60]), // C
            (38, [50, 53, 57, 62]), // Dm
            (33, [48, 52, 57, 60]), // Am
            (34, [46, 50, 53, 58]), // Bb
            (41, [48, 53, 57, 60]), // F
            (43, [46, 50, 55, 58]), // Gm
            (33, [45, 49, 55, 57]), // A7
        ];

        // Hand-composed Sunda-Pop melody (MIDI note, beat offset in bar, duration in beats, cengkok grace offset)
        // Infused with Pelog/Madenda Sunda phrasing (D-F-G-A-Bb-C-D leaps and playful syncopated cadence).
        (int Note, float Beat, float Len, int Grace)[][] verseLead =
        [
            [(69, 0.5f, 0.5f, -2), (72, 1.0f, 0.5f, 0), (74, 1.5f, 1.0f, -2), (72, 2.5f, 0.5f, 0), (69, 3.0f, 0.9f, 1)],
            [(67, 0.0f, 1.2f, 2), (69, 1.5f, 0.5f, 0), (67, 2.0f, 0.75f, 2), (64, 3.0f, 0.9f, 0)],
            [(65, 0.5f, 0.5f, -2), (67, 1.0f, 0.5f, 0), (69, 1.5f, 1.0f, -2), (67, 2.5f, 0.5f, 0), (65, 3.0f, 0.9f, -1)],
            [(64, 0.0f, 1.5f, 1), (67, 2.0f, 0.5f, -2), (69, 2.5f, 0.5f, 0), (64, 3.0f, 0.9f, 1)],
            [(69, 0.5f, 0.5f, -2), (72, 1.0f, 0.5f, 0), (74, 1.5f, 0.75f, -2), (77, 2.5f, 0.5f, -3), (74, 3.0f, 0.9f, 2)],
            [(72, 0.0f, 1.2f, 2), (69, 1.5f, 0.5f, 0), (67, 2.0f, 0.75f, 2), (69, 3.0f, 0.9f, -2)],
            [(70, 0.0f, 1.0f, -1), (69, 1.0f, 0.5f, 0), (67, 1.5f, 1.0f, 2), (65, 2.5f, 0.5f, 0), (67, 3.0f, 0.9f, -2)],
            [(69, 0.0f, 1.5f, -2), (67, 1.75f, 0.5f, 0), (64, 2.25f, 0.75f, 1), (61, 3.0f, 0.9f, 2)],
        ];

        (int Note, float Beat, float Len, int Grace)[][] chorusLead =
        [
            [(77, 0.0f, 1.0f, -3), (76, 1.0f, 0.5f, 0), (74, 1.5f, 1.0f, 2), (72, 2.5f, 0.5f, 0), (69, 3.0f, 0.9f, 3)],
            [(72, 0.0f, 1.25f, -3), (74, 1.5f, 0.5f, 0), (72, 2.0f, 0.75f, 2), (67, 3.0f, 0.9f, 0)],
            [(69, 0.5f, 0.5f, -2), (70, 1.0f, 0.5f, 0), (74, 1.5f, 1.25f, -2), (72, 2.75f, 0.5f, 0), (69, 3.25f, 0.7f, 1)],
            [(69, 0.0f, 1.2f, 3), (67, 1.5f, 0.5f, 0), (64, 2.0f, 1.0f, 3), (69, 3.25f, 0.7f, -2)],
            [(70, 0.0f, 1.0f, -1), (74, 1.0f, 0.75f, -2), (72, 1.75f, 0.5f, 0), (70, 2.25f, 0.75f, 2), (69, 3.0f, 0.9f, 1)],
            [(69, 0.0f, 1.0f, -2), (67, 1.0f, 0.5f, 0), (65, 1.5f, 1.25f, 2), (69, 3.0f, 0.9f, -4)],
            [(70, 0.0f, 0.75f, -1), (69, 0.75f, 0.5f, 0), (67, 1.25f, 1.0f, 2), (65, 2.5f, 0.5f, 0), (67, 3.0f, 0.9f, -2)],
            [(69, 0.0f, 1.25f, -2), (67, 1.5f, 0.5f, 0), (64, 2.0f, 0.75f, 1), (62, 3.0f, 0.95f, 2)],
        ];

        for (int bar = 0; bar < bars; bar++)
        {
            float start = bar * 4f * beat;
            bool chorus = bar >= 8;
            (int bassMidi, int[] chord) = prog[bar];
            float[] chordHz = Array.ConvertAll(chord, m => MidiToHz(m));

            // 1. Warm Electric Piano pad (classic Doel Sumbang 80s/90s Pop Sunda harmony)
            ElectricPiano(mix, start, beat * 3.85f, chordHz, chorus ? 0.14f : 0.11f);

            // 2. Acoustic Guitar Pop Sunda strumming pattern: D - D U - U D U
            AcousticStrum(mix, start, beat * 1.1f, chordHz, 0.14f, down: true);
            AcousticStrum(mix, start + (beat * 1.0f), beat * 0.6f, chordHz, 0.09f, down: true);
            AcousticStrum(mix, start + (beat * 1.5f), beat * 0.7f, chordHz, 0.11f, down: false);
            AcousticStrum(mix, start + (beat * 2.5f), beat * 0.6f, chordHz, 0.1f, down: false);
            AcousticStrum(mix, start + (beat * 3.0f), beat * 0.6f, chordHz, 0.12f, down: true);
            AcousticStrum(mix, start + (beat * 3.5f), beat * 0.48f, chordHz, 0.08f, down: false);

            // 3. Sparkling Sundanese Kacapi arpeggio weaving through the chords
            int[] arpOrder = [0, 2, 1, 3, 2, 3, 1, 2];
            for (int i = 0; i < 8; i++)
            {
                int note = chord[arpOrder[i]] + (i % 4 == 3 ? 12 : 0);
                Kacapi(mix, start + (i * beat * 0.5f), beat * 1.35f, MidiToHz(note), chorus ? 0.068f : 0.055f);
            }

            // 4. Bouncy electric pop bass with Sundanese offbeat push
            int nextBass = prog[(bar + 1) % bars].Bass;
            PopBass(mix, start, beat * 1.3f, MidiToHz(bassMidi), 0.34f);
            PopBass(mix, start + (beat * 1.5f), beat * 0.9f, MidiToHz(bassMidi + 7), 0.25f);
            PopBass(mix, start + (beat * 2.5f), beat * 0.8f, MidiToHz(bassMidi), 0.27f);
            PopBass(mix, start + (beat * 3.5f), beat * 0.48f, MidiToHz(bar % 2 == 1 ? nextBass + 7 : bassMidi + 5), 0.23f);

            // 5. Fused Pop Drum Kit + Kendang Sunda (dung-pak-tak-pong groove)
            Kick(mix, start, 0.36f);
            Kick(mix, start + (beat * 2.0f), 0.30f);
            if (chorus)
            {
                Kick(mix, start + (beat * 2.5f), 0.24f);
            }

            Snare(mix, start + (beat * 1.0f), chorus ? 0.20f : 0.16f);
            Snare(mix, start + (beat * 3.0f), chorus ? 0.22f : 0.18f);

            // Kendang Sunda syncopation
            KendangLow(mix, start, 0.26f, bend: true);
            KendangSlap(mix, start + (beat * 0.75f), 0.12f);
            KendangMid(mix, start + (beat * 1.5f), 0.16f);
            KendangLow(mix, start + (beat * 2.5f), 0.22f, bend: false);
            KendangSlap(mix, start + (beat * 3.5f), 0.15f);

            for (int i = 0; i < 8; i++)
            {
                HiHat(mix, start + (i * beat * 0.5f), i % 2 == 1 ? 0.065f : 0.032f);
            }

            // Classic Sunda kendang fill every 4th bar
            if (bar % 4 == 3)
            {
                KendangMid(mix, start + (beat * 3.0f), 0.18f);
                KendangSlap(mix, start + (beat * 3.25f), 0.17f);
                KendangLow(mix, start + (beat * 3.5f), 0.26f, bend: true);
                KendangSlap(mix, start + (beat * 3.75f), 0.19f);
            }

            // 6. Lead melody: Verse switches between storytelling PopLead & Suling Sunda; Chorus layers Suling bright on top!
            var line = chorus ? chorusLead[bar - 8] : verseLead[bar];
            foreach ((int note, float bOff, float len, int grace) in line)
            {
                float tNote = start + (bOff * beat);
                float dur = len * beat;
                float hz = MidiToHz(note);
                float graceHz = grace != 0 ? MidiToHz(note + grace) : 0f;
                if (chorus)
                {
                    Suling(mix, tNote, dur, hz, 0.16f, graceHz);
                    PopLead(mix, tNote, dur * 0.92f, MidiToHz(note - 12), 0.085f, grace != 0 ? MidiToHz(note - 12 + grace) : 0f);
                }
                else if (bar % 2 == 0)
                {
                    PopLead(mix, tNote, dur, hz, 0.15f, graceHz);
                }
                else
                {
                    Suling(mix, tNote, dur, hz, 0.155f, graceHz);
                }
            }
        }

        NormalizeWarm(mix, targetPeak: 0.84f);
        return mix;
    }

    // ------------------------------------------------------------------ 2. Night & Rain Pop Sunda Ballad (76 BPM, D minor)

    private static float[] ComposePopSundaNight()
    {
        const float tempo = 76f;
        const int bars = 16;
        float beat = 60f / tempo;
        float[] mix = new float[(int)(bars * 4 * beat * Rate)];

        // Classic Doel Sumbang slow acoustic ballad ("Kalau Bulan Bisa Ngomong" / "Hujan di Bogor")
        (int Bass, int[] Chord)[] prog =
        [
            (38, [50, 53, 57, 62]), // Dm
            (33, [48, 52, 57, 60]), // Am
            (34, [46, 50, 53, 58]), // Bb
            (33, [45, 49, 55, 57]), // A7
            (38, [50, 53, 57, 62]), // Dm
            (36, [48, 52, 55, 60]), // C
            (43, [46, 50, 55, 58]), // Gm
            (33, [45, 49, 55, 57]), // A7
            (34, [46, 50, 53, 58]), // Bb
            (41, [48, 53, 57, 60]), // F
            (43, [46, 50, 55, 58]), // Gm
            (38, [50, 53, 57, 62]), // Dm
            (34, [46, 50, 53, 58]), // Bb
            (43, [46, 50, 55, 58]), // Gm
            (33, [45, 49, 55, 57]), // A7
            (38, [50, 53, 57, 62]), // Dm
        ];

        // Expressive, tender slow suling Sunda ballad phrasing with breathing rests
        (int Note, float Beat, float Len, int Grace)[][] melody =
        [
            [(69, 0.5f, 1.25f, -2), (72, 2.0f, 0.75f, 0), (74, 2.75f, 1.2f, -2)],
            [(72, 0.0f, 1.5f, 2), (69, 1.75f, 0.75f, 0), (64, 2.5f, 1.3f, 3)],
            [(65, 0.5f, 1.0f, -2), (69, 1.5f, 1.0f, -2), (67, 2.5f, 1.3f, 2)],
            [(64, 0.0f, 2.2f, 1), (67, 2.75f, 0.5f, 0), (69, 3.25f, 0.7f, -2)],
            [(74, 0.0f, 1.5f, -2), (72, 1.5f, 0.75f, 0), (69, 2.25f, 1.6f, 1)],
            [(67, 0.5f, 1.0f, 2), (69, 1.5f, 0.75f, 0), (72, 2.25f, 1.6f, -3)],
            [(70, 0.0f, 1.25f, -1), (69, 1.5f, 0.75f, 0), (67, 2.25f, 1.5f, 2)],
            [(69, 0.0f, 1.75f, -2), (64, 2.0f, 1.8f, 1)],
            [(74, 0.5f, 1.25f, -2), (77, 1.75f, 0.75f, -3), (74, 2.5f, 1.4f, 2)],
            [(72, 0.0f, 1.5f, 2), (69, 1.75f, 0.75f, 0), (65, 2.5f, 1.4f, 2)],
            [(67, 0.5f, 1.0f, -2), (70, 1.5f, 1.0f, -1), (69, 2.5f, 1.3f, 1)],
            [(69, 0.0f, 1.25f, -2), (65, 1.5f, 0.75f, 2), (62, 2.25f, 1.6f, 3)],
            [(65, 0.5f, 1.0f, -2), (69, 1.5f, 1.0f, -2), (70, 2.5f, 1.3f, -1)],
            [(69, 0.0f, 1.0f, 1), (67, 1.0f, 1.0f, 2), (65, 2.0f, 1.8f, 2)],
            [(64, 0.0f, 1.5f, 1), (67, 1.75f, 0.75f, -2), (64, 2.5f, 1.3f, 1)],
            [(62, 0.0f, 3.2f, 2)],
        ];

        for (int bar = 0; bar < bars; bar++)
        {
            float start = bar * 4f * beat;
            (int bassMidi, int[] chord) = prog[bar];
            float[] chordHz = Array.ConvertAll(chord, m => MidiToHz(m));

            // Warm Rhodes electric piano swell
            ElectricPiano(mix, start, beat * 3.95f, chordHz, 0.145f);

            // Delicate acoustic fingerpicking & kacapi Sunda arpeggio
            int[] pick = [0, 1, 2, 3, 2, 1, 2, 3];
            for (int i = 0; i < 8; i++)
            {
                float t = start + (i * beat * 0.5f);
                int n = chord[pick[i]];
                Kacapi(mix, t, beat * 1.9f, MidiToHz(n + (i == 3 || i == 7 ? 12 : 0)), 0.072f);
                if (i % 2 == 0)
                {
                    AcousticNote(mix, t, beat * 1.6f, MidiToHz(n), 0.085f);
                }
            }

            // Deep warm ballad bass
            PopBass(mix, start, beat * 2.4f, MidiToHz(bassMidi), 0.30f);
            PopBass(mix, start + (beat * 2.5f), beat * 1.4f, MidiToHz(bassMidi + 7), 0.21f);

            // Soft gentle kendang pulse & subtle shaker like rain on a tin roof
            KendangLow(mix, start, 0.17f, bend: true);
            KendangMid(mix, start + (beat * 2.5f), 0.11f);
            KendangSlap(mix, start + (beat * 3.0f), 0.07f);
            for (int i = 0; i < 4; i++)
            {
                HiHat(mix, start + (i * beat) + (beat * 0.5f), 0.024f);
            }

            // Lyrical suling Sunda melody
            foreach ((int note, float bOff, float len, int grace) in melody[bar])
            {
                Suling(mix, start + (bOff * beat), len * beat, MidiToHz(note), 0.17f,
                    grace != 0 ? MidiToHz(note + grace) : 0f);
            }
        }

        NormalizeWarm(mix, targetPeak: 0.78f);
        return mix;
    }

    // ------------------------------------------------------------------ 3. Angkot Radio Pop Sunda Joged (118 BPM, A minor)

    private static float[] ComposePopSundaRadio()
    {
        const float tempo = 118f;
        const int bars = 16;
        float beat = 60f / tempo;
        float[] mix = new float[(int)(bars * 4 * beat * Rate)];

        // Upbeat Doel Sumbang Pop Sunda Joged ("Runtah" / "Pangandaran" feel!)
        // A section: Am | G | F | E7 | Am | G | Dm | E7
        // B section: C | G | Am | Em | F | C | Dm | E7
        (int Bass, int[] Chord)[] prog =
        [
            (33, [48, 52, 57, 60]), // Am
            (31, [47, 50, 55, 59]), // G
            (29, [45, 48, 53, 57]), // F
            (28, [44, 50, 52, 56]), // E7
            (33, [48, 52, 57, 60]), // Am
            (31, [47, 50, 55, 59]), // G
            (38, [50, 53, 57, 62]), // Dm
            (28, [44, 50, 52, 56]), // E7
            (36, [48, 52, 55, 60]), // C
            (31, [47, 50, 55, 59]), // G
            (33, [48, 52, 57, 60]), // Am
            (28, [47, 52, 55, 59]), // Em
            (29, [45, 48, 53, 57]), // F
            (36, [48, 52, 55, 60]), // C
            (38, [50, 53, 57, 62]), // Dm
            (28, [44, 50, 52, 56]), // E7
        ];

        // Bouncy, humorous Doel Sumbang Pop Sunda joged melody in A minor / C major
        (int Note, float Beat, float Len, int Grace)[][] hooks =
        [
            [(69, 0.0f, 0.5f, -2), (72, 0.5f, 0.5f, 0), (76, 1.0f, 0.75f, -2), (74, 1.75f, 0.5f, 0), (72, 2.5f, 0.5f, 2), (69, 3.0f, 0.85f, 0)],
            [(71, 0.0f, 0.75f, -2), (74, 0.75f, 0.5f, 0), (71, 1.5f, 0.75f, 2), (67, 2.5f, 0.5f, 0), (71, 3.0f, 0.85f, -2)],
            [(69, 0.0f, 0.5f, -2), (72, 0.5f, 0.5f, 0), (74, 1.0f, 0.75f, -2), (72, 1.75f, 0.5f, 0), (69, 2.5f, 0.5f, 0), (65, 3.0f, 0.85f, 2)],
            [(68, 0.0f, 1.0f, 1), (71, 1.0f, 0.75f, -2), (74, 2.0f, 0.5f, 0), (71, 2.5f, 0.5f, 2), (68, 3.0f, 0.85f, 1)],
            [(76, 0.0f, 0.5f, -2), (76, 0.5f, 0.5f, 0), (79, 1.0f, 0.75f, -3), (76, 1.75f, 0.5f, 0), (74, 2.5f, 0.5f, 0), (72, 3.0f, 0.85f, 2)],
            [(74, 0.0f, 0.75f, -2), (71, 0.75f, 0.5f, 0), (74, 1.5f, 0.75f, -2), (71, 2.5f, 0.5f, 0), (67, 3.0f, 0.85f, 2)],
            [(69, 0.0f, 0.5f, -2), (74, 0.5f, 0.75f, -2), (72, 1.5f, 0.5f, 0), (69, 2.0f, 0.75f, 2), (65, 3.0f, 0.85f, 0)],
            [(68, 0.0f, 1.25f, 1), (71, 1.5f, 0.5f, 0), (74, 2.0f, 0.75f, -2), (76, 3.0f, 0.85f, -2)],

            [(79, 0.0f, 0.75f, -3), (76, 0.75f, 0.5f, 0), (72, 1.5f, 0.75f, 2), (74, 2.5f, 0.5f, 0), (76, 3.0f, 0.85f, -2)],
            [(74, 0.0f, 0.75f, 2), (71, 0.75f, 0.5f, 0), (74, 1.5f, 0.75f, -2), (79, 2.5f, 0.5f, -3), (74, 3.0f, 0.85f, 0)],
            [(76, 0.0f, 0.75f, -2), (72, 0.75f, 0.5f, 0), (69, 1.5f, 1.0f, 3), (72, 2.75f, 0.45f, 0), (74, 3.25f, 0.65f, -2)],
            [(71, 0.0f, 1.0f, 2), (67, 1.0f, 0.75f, 0), (71, 2.0f, 0.75f, -2), (74, 3.0f, 0.85f, -3)],
            [(72, 0.0f, 0.5f, -3), (76, 0.5f, 0.5f, 0), (77, 1.0f, 0.75f, -1), (76, 1.75f, 0.5f, 0), (72, 2.5f, 0.5f, 0), (69, 3.0f, 0.85f, 2)],
            [(72, 0.0f, 0.75f, -3), (76, 0.75f, 0.5f, 0), (79, 1.5f, 1.0f, -3), (76, 2.75f, 0.5f, 0), (72, 3.25f, 0.65f, 2)],
            [(74, 0.0f, 0.75f, -2), (72, 0.75f, 0.5f, 0), (69, 1.5f, 0.75f, 2), (74, 2.5f, 0.5f, -2), (72, 3.0f, 0.85f, 0)],
            [(71, 0.0f, 1.0f, 2), (68, 1.0f, 0.75f, 1), (71, 2.0f, 0.75f, -2), (69, 3.0f, 0.9f, -1)],
        ];

        for (int bar = 0; bar < bars; bar++)
        {
            float start = bar * 4f * beat;
            (int bassMidi, int[] chord) = prog[bar];
            float[] chordHz = Array.ConvertAll(chord, m => MidiToHz(m));

            // Punchy off-beat Pop Sunda organ/brass chord stabs
            for (int b = 0; b < 4; b++)
            {
                ElectricPiano(mix, start + (b * beat) + (beat * 0.5f), beat * 0.42f, chordHz, 0.13f);
                AcousticStrum(mix, start + (b * beat) + (beat * 0.5f), beat * 0.45f, chordHz, 0.11f, down: b % 2 == 0);
            }

            // Jaipong-Pop bouncy walking bass
            PopBass(mix, start, beat * 0.9f, MidiToHz(bassMidi), 0.36f);
            PopBass(mix, start + (beat * 1.5f), beat * 0.85f, MidiToHz(bassMidi + 7), 0.28f);
            PopBass(mix, start + (beat * 2.5f), beat * 0.65f, MidiToHz(bassMidi), 0.29f);
            PopBass(mix, start + (beat * 3.0f), beat * 0.85f, MidiToHz(bassMidi + 12), 0.26f);

            // Upbeat Kendang Sunda Joged + Pop Drums
            Kick(mix, start, 0.4f);
            Kick(mix, start + (beat * 2.0f), 0.34f);
            Snare(mix, start + (beat * 1.0f), 0.24f);
            Snare(mix, start + (beat * 3.0f), 0.26f);

            KendangLow(mix, start, 0.36f, bend: true);
            KendangSlap(mix, start + (beat * 0.75f), 0.18f);
            KendangMid(mix, start + (beat * 1.5f), 0.22f);
            KendangSlap(mix, start + (beat * 2.0f), 0.18f);
            KendangLow(mix, start + (beat * 2.5f), 0.30f, bend: true);
            KendangLow(mix, start + (beat * 3.0f), 0.34f, bend: false);
            KendangSlap(mix, start + (beat * 3.5f), 0.20f);
            for (int i = 0; i < 8; i++)
            {
                HiHat(mix, start + (i * beat * 0.5f), i % 2 == 1 ? 0.08f : 0.035f);
            }

            if (bar % 4 == 3)
            {
                KendangSlap(mix, start + (beat * 3.25f), 0.22f);
                KendangMid(mix, start + (beat * 3.5f), 0.24f);
                KendangLow(mix, start + (beat * 3.75f), 0.32f, bend: true);
            }

            // Infectious Doel Sumbang call-and-response suling & bright pop synth lead
            foreach ((int note, float bOff, float len, int grace) in hooks[bar])
            {
                float t = start + (bOff * beat);
                float dur = len * beat;
                float hz = MidiToHz(note);
                float graceHz = grace != 0 ? MidiToHz(note + grace) : 0f;
                Suling(mix, t, dur, hz, 0.17f, graceHz);
                if (bar >= 8)
                {
                    PopLead(mix, t, dur * 0.9f, MidiToHz(note - 12), 0.10f, grace != 0 ? MidiToHz(note - 12 + grace) : 0f);
                }
            }
        }

        // Cozy angkot dashboard radio colouration: gentle high-pass + warm tape saturation (no harsh buzz).
        float low = 0f;
        for (int i = 0; i < mix.Length; i++)
        {
            low += (mix[i] - low) * 0.022f;
            mix[i] = MathF.Tanh((mix[i] - (low * 0.55f)) * 1.25f) * 0.72f;
        }

        return mix;
    }

    // ------------------------------------------------------------------ synthesis voices

    private static void Add(float[] mix, float start, float duration, Func<float, float> voice)
    {
        int first = (int)(start * Rate);
        int count = (int)(duration * Rate);
        int len = mix.Length;
        for (int i = 0; i < count; i++)
        {
            mix[(first + i) % len] += voice(i / (float)Rate);
        }
    }

    private static void AcousticStrum(float[] mix, float start, float duration, float[] freqs, float gain, bool down)
    {
        float perString = gain / MathF.Sqrt(freqs.Length);
        for (int s = 0; s < freqs.Length; s++)
        {
            int idx = down ? s : freqs.Length - 1 - s;
            AcousticNote(mix, start + (s * 0.008f), duration, freqs[idx], perString);
        }
    }

    private static void AcousticNote(float[] mix, float start, float duration, float freq, float gain) =>
        Add(mix, start, duration, t =>
        {
            float w = t * MathUtil.Tau * freq;
            float body = MathF.Sin(w)
                + (0.48f * MathF.Sin(w * 2f) * MathF.Exp(-t * 2.2f))
                + (0.22f * MathF.Sin(w * 3f) * MathF.Exp(-t * 4.8f))
                + (0.09f * MathF.Sin(w * 4f) * MathF.Exp(-t * 8.5f));
            float env = MathF.Exp(-t * 2.8f) * MathUtil.Saturate(t * 260f) * MathUtil.Saturate((duration - t) * 28f);
            return body * gain * env * 0.65f;
        });

    private static void Kacapi(float[] mix, float start, float duration, float freq, float gain) =>
        Add(mix, start, duration, t =>
        {
            float w = t * MathUtil.Tau * freq;
            float chime = MathF.Sin(w)
                + (0.62f * MathF.Sin(w * 2f) * MathF.Exp(-t * 1.9f))
                + (0.34f * MathF.Sin(w * 3f) * MathF.Exp(-t * 3.8f))
                + (0.14f * MathF.Sin(w * 5f) * MathF.Exp(-t * 9f));
            float env = MathF.Exp(-t * 2.1f) * MathUtil.Saturate(t * 450f) * MathUtil.Saturate((duration - t) * 24f);
            return chime * gain * env * 0.55f;
        });

    private static void ElectricPiano(float[] mix, float start, float duration, float[] freqs, float gain)
    {
        float perNote = gain / freqs.Length;
        foreach (float f in freqs)
        {
            Add(mix, start, duration, t =>
            {
                float w = t * MathUtil.Tau * f;
                // Rhodes/DX7 warm electric piano: soft bell tine on attack settling into rich warm sine body.
                float tine = MathF.Sin((w * 2f) + (1.2f * MathF.Exp(-t * 9f) * MathF.Sin(w * 7f))) * 0.24f * MathF.Exp(-t * 5.5f);
                float body = MathF.Sin(w) + (0.18f * MathF.Sin(w * 2f));
                float trem = 0.92f + (0.08f * MathF.Sin(t * MathUtil.Tau * 4.2f));
                float env = MathF.Exp(-t * 0.65f) * MathUtil.Saturate(t * 90f) * MathUtil.Saturate((duration - t) * 14f);
                return (body + tine) * perNote * env * trem;
            });
        }
    }

    private static void PopBass(float[] mix, float start, float duration, float freq, float gain) =>
        Add(mix, start, duration, t =>
        {
            float w = t * MathUtil.Tau * freq;
            float tone = MathF.Sin(w) + (0.42f * MathF.Sin(w * 2f) * MathF.Exp(-t * 4f)) + (0.12f * MathF.Sin(w * 3f) * MathF.Exp(-t * 9f));
            float env = MathF.Exp(-t * 2.3f) * MathUtil.Saturate(t * 180f) * MathUtil.Saturate((duration - t) * 35f);
            return tone * gain * env * 0.72f;
        });

    private static void Suling(float[] mix, float start, float duration, float freq, float gain, float graceFreq = 0f)
    {
        uint seed = (uint)(start * 1000f) + 19u;
        float phase = 0f;
        float dt = 1f / Rate;
        int first = (int)(start * Rate);
        int count = (int)(duration * Rate);
        int len = mix.Length;
        for (int i = 0; i < count; i++)
        {
            float t = i * dt;
            // Sundanese cengkok: quick expressive pitch glide from grace note into the target pitch.
            float slide = graceFreq > 0f ? MathUtil.Lerp(graceFreq, freq, MathUtil.SmoothStep(0f, 0.065f, t)) : freq;
            float vibrato = 1f + (0.0085f * MathF.Sin(t * MathUtil.Tau * 5.6f) * MathUtil.Saturate((t - 0.08f) * 4f));
            phase += MathUtil.Tau * slide * vibrato * dt;
            float tone = MathF.Sin(phase) + (0.28f * MathF.Sin(phase * 2f)) + (0.07f * MathF.Sin(phase * 3f));
            float breath = (Hash.Unit(i, 0, seed) - 0.5f) * (0.14f + (0.18f * MathF.Exp(-t * 22f)));
            float env = MathUtil.Saturate(t * 20f) * MathUtil.Saturate((duration - t) * 11f);
            mix[(first + i) % len] += (tone + breath) * gain * env * 0.76f;
        }
    }

    private static void PopLead(float[] mix, float start, float duration, float freq, float gain, float graceFreq = 0f)
    {
        float phase = 0f;
        float dt = 1f / Rate;
        int first = (int)(start * Rate);
        int count = (int)(duration * Rate);
        int len = mix.Length;
        for (int i = 0; i < count; i++)
        {
            float t = i * dt;
            float slide = graceFreq > 0f ? MathUtil.Lerp(graceFreq, freq, MathUtil.SmoothStep(0f, 0.05f, t)) : freq;
            float vib = 1f + (0.005f * MathF.Sin(t * MathUtil.Tau * 5.0f) * MathUtil.Saturate((t - 0.1f) * 3f));
            phase += MathUtil.Tau * slide * vib * dt;
            // Warm singing guitar/vocal-synth lead
            float tone = MathF.Sin(phase) + (0.38f * MathF.Sin(phase * 2f) * MathF.Exp(-t * 1.4f)) + (0.15f * MathF.Sin(phase * 3f) * MathF.Exp(-t * 3f));
            float env = MathF.Exp(-t * 1.15f) * MathUtil.Saturate(t * 65f) * MathUtil.Saturate((duration - t) * 16f);
            mix[(first + i) % len] += tone * gain * env * 0.72f;
        }
    }

    private static void Kick(float[] mix, float start, float gain) =>
        Add(mix, start, 0.24f, t =>
        {
            float freq = 52f + (95f * MathF.Exp(-t * 38f));
            return MathF.Sin(t * MathUtil.Tau * freq) * gain * MathF.Exp(-t * 16f) * MathUtil.Saturate(t * 700f);
        });

    private static void Snare(float[] mix, float start, float gain)
    {
        uint seed = (uint)(start * 881f) + 13u;
        Add(mix, start, 0.16f, t =>
        {
            float wire = (Hash.Unit((int)(t * Rate), 3, seed) - 0.5f) * MathF.Exp(-t * 24f);
            float body = MathF.Sin(t * MathUtil.Tau * 195f) * 0.45f * MathF.Exp(-t * 32f);
            return (wire + body) * gain * MathUtil.Saturate(t * 700f);
        });
    }

    private static void HiHat(float[] mix, float start, float gain)
    {
        uint seed = (uint)(start * 611f) + 5u;
        Add(mix, start, 0.055f, t => (Hash.Unit((int)(t * Rate), 2, seed) - 0.5f) * gain * MathF.Exp(-t * 65f));
    }

    private static void KendangLow(float[] mix, float start, float gain, bool bend) =>
        Add(mix, start, 0.28f, t =>
        {
            // Signature Sundanese kendang "dung" rising pitch bend
            float f = bend ? 76f * (1f + (t * 2.1f)) : 92f * (1f + (0.5f * MathF.Exp(-t * 28f)));
            return MathF.Sin(t * MathUtil.Tau * f) * gain * MathF.Exp(-t * 12f) * MathUtil.Saturate(t * 500f);
        });

    private static void KendangMid(float[] mix, float start, float gain) =>
        Add(mix, start, 0.18f, t =>
            (MathF.Sin(t * MathUtil.Tau * 168f) + (0.3f * MathF.Sin(t * MathUtil.Tau * 320f))) * gain * MathF.Exp(-t * 20f) * MathUtil.Saturate(t * 600f));

    private static void KendangSlap(float[] mix, float start, float gain)
    {
        uint seed = (uint)(start * 977f) + 3u;
        Add(mix, start, 0.085f, t =>
            ((Hash.Unit((int)(t * Rate), 1, seed) - 0.5f) * 0.7f + (0.65f * MathF.Sin(t * MathUtil.Tau * 460f))) * gain * MathF.Exp(-t * 52f));
    }

    private static void NormalizeWarm(float[] mix, float targetPeak)
    {
        float peak = 0.001f;
        for (int i = 0; i < mix.Length; i++)
        {
            peak = MathF.Max(peak, MathF.Abs(mix[i]));
        }

        float scale = targetPeak / peak;
        for (int i = 0; i < mix.Length; i++)
        {
            mix[i] = MathF.Tanh(mix[i] * scale * 1.08f) * 0.94f;
        }
    }
}
