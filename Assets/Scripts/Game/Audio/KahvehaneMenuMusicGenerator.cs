using System;
using UnityEngine;

namespace Okey.Game.Audio
{
    /// <summary>
    /// Procedurally synthesizes a warm, nostalgic Turkish kahvehane lounge loop (D Nihavend / Hicaz)
    /// using Karplus-Strong plucked strings (Ud/Nylon), warm bass plucks, velvety pad chords,
    /// subtle wooden bendir frame-drum groove, stereo room reverb, and seamless tail wrap-around.
    /// </summary>
    public sealed class KahvehaneMenuMusicGenerator : IMenuMusicGenerator
    {
        const int DefaultSampleRate = 32000;
        const int BeatsPerBar = 4;
        const int TotalBars = 8;
        const float BeatSeconds = 0.80f; // 75 BPM relaxed cafe tempo
        const float TailSeconds = 2.40f;

        public static readonly string[] TrackNames =
        {
            "Kahvehane Nihavend",
            "Gece Hicaz",
            "Çay Bahçesi Akustik"
        };

        static readonly AudioClip[] cachedClips = new AudioClip[3];
        int trackIndex;

        public int TrackIndex => trackIndex;
        public string TrackName => TrackNames[Mathf.Clamp(trackIndex, 0, TrackNames.Length - 1)];

        public void SetTrack(int index)
        {
            trackIndex = ((index % TrackNames.Length) + TrackNames.Length) % TrackNames.Length;
        }

        public bool HasCachedTrack(int index)
        {
            int idx = ((index % TrackNames.Length) + TrackNames.Length) % TrackNames.Length;
            return cachedClips[idx] != null;
        }

        public int SampleRate => DefaultSampleRate;
        public int Channels => 2;
        public float DurationSeconds => TotalBars * BeatsPerBar * BeatSeconds; // 25.6s

        readonly struct NoteEvent
        {
            public readonly float Beat;
            public readonly int Midi;
            public readonly float DurationBeats;
            public readonly float Velocity;
            public readonly float Pan;

            public NoteEvent(float beat, int midi, float durationBeats, float velocity, float pan)
            {
                Beat = beat;
                Midi = midi;
                DurationBeats = durationBeats;
                Velocity = velocity;
                Pan = pan;
            }
        }

        // Expressive D Nihavend / Hicaz acoustic Ud/nylon melody across 8 bars (32 beats).
        static readonly NoteEvent[] Melody =
        {
            // Bar 1 (Dm): A4 -> Bb4 -> A4 -> G4 -> F4 -> E4
            new(0.0f, 69, 1.4f, 0.72f, -0.18f),
            new(1.5f, 70, 0.5f, 0.58f, -0.14f),
            new(2.0f, 69, 0.75f, 0.66f, -0.18f),
            new(2.75f, 67, 0.75f, 0.60f, -0.10f),
            new(3.5f, 65, 0.5f, 0.54f, -0.14f),

            // Bar 2 (Gm7): G4 -> A4 -> Bb4 -> G4
            new(4.0f, 67, 1.5f, 0.70f, -0.12f),
            new(5.5f, 69, 0.5f, 0.56f, -0.16f),
            new(6.0f, 70, 1.25f, 0.72f, -0.18f),
            new(7.25f, 67, 0.75f, 0.58f, -0.10f),

            // Bar 3 (BbMaj7): F4 -> G4 -> A4 -> F4 -> D4
            new(8.0f, 65, 1.25f, 0.68f, -0.14f),
            new(9.25f, 67, 0.75f, 0.58f, -0.12f),
            new(10.0f, 69, 1.0f, 0.66f, -0.16f),
            new(11.0f, 65, 0.5f, 0.54f, -0.12f),
            new(11.5f, 62, 0.5f, 0.50f, -0.10f),

            // Bar 4 (A7b9 — Hicaz color C#4 / Bb4): E4 -> F4 -> G4 -> E4 -> C#4
            new(12.0f, 64, 1.0f, 0.66f, -0.12f),
            new(13.0f, 65, 0.5f, 0.58f, -0.16f),
            new(13.5f, 67, 0.5f, 0.60f, -0.14f),
            new(14.0f, 64, 1.0f, 0.62f, -0.12f),
            new(15.0f, 61, 1.0f, 0.58f, -0.16f),

            // Bar 5 (Dm): D4 -> F4 -> A4 -> D5 -> C5
            new(16.0f, 62, 1.0f, 0.70f, -0.14f),
            new(17.0f, 65, 0.5f, 0.58f, -0.12f),
            new(17.5f, 69, 0.5f, 0.64f, -0.16f),
            new(18.0f, 74, 1.25f, 0.74f, -0.20f),
            new(19.25f, 72, 0.75f, 0.62f, -0.16f),

            // Bar 6 (Gm): Bb4 -> A4 -> G4 -> F#4 -> G4 (subtle Hicaz turn)
            new(20.0f, 70, 1.25f, 0.72f, -0.18f),
            new(21.25f, 69, 0.75f, 0.60f, -0.14f),
            new(22.0f, 67, 0.75f, 0.64f, -0.12f),
            new(22.75f, 66, 0.5f, 0.56f, -0.14f),
            new(23.25f, 67, 0.75f, 0.62f, -0.12f),

            // Bar 7 (BbMaj7 -> Gm): F4 -> G4 -> A4 -> G4 -> F4 -> E4
            new(24.0f, 65, 1.0f, 0.66f, -0.14f),
            new(25.0f, 67, 0.5f, 0.58f, -0.12f),
            new(25.5f, 69, 0.75f, 0.64f, -0.16f),
            new(26.25f, 67, 0.5f, 0.56f, -0.12f),
            new(26.75f, 65, 0.75f, 0.58f, -0.14f),
            new(27.5f, 64, 0.5f, 0.52f, -0.12f),

            // Bar 8 (A7 -> resolution to Dm): F4 -> E4 -> C#4 -> D4
            new(28.0f, 65, 0.75f, 0.62f, -0.14f),
            new(28.75f, 64, 0.75f, 0.60f, -0.12f),
            new(29.5f, 61, 1.0f, 0.58f, -0.16f),
            new(30.5f, 62, 1.5f, 0.64f, -0.14f)
        };

        // Soft arpeggio accompaniment on nylon guitar/kanun shimmer (gentle right pan).
        static readonly int[][] Chords =
        {
            new[] { 50, 53, 57, 60 }, // Bar 1: Dm7
            new[] { 43, 50, 55, 58 }, // Bar 2: Gm
            new[] { 46, 53, 57, 62 }, // Bar 3: BbMaj7
            new[] { 45, 52, 55, 61 }, // Bar 4: A7
            new[] { 50, 53, 57, 62 }, // Bar 5: Dm
            new[] { 43, 50, 55, 58 }, // Bar 6: Gm
            new[] { 46, 50, 53, 57 }, // Bar 7: BbMaj7
            new[] { 45, 52, 55, 61 }  // Bar 8: A7
        };

        public AudioClip GetOrCreateClip()
        {
            int idx = Mathf.Clamp(trackIndex, 0, cachedClips.Length - 1);
            if (cachedClips[idx]) return cachedClips[idx];
            return CacheFromSamples(GenerateStereoSamplesForTrack(idx), idx);
        }

        public AudioClip CacheFromSamples(float[] stereo, int index = -1)
        {
            int idx = index < 0 ? Mathf.Clamp(trackIndex, 0, cachedClips.Length - 1)
                : ((index % cachedClips.Length) + cachedClips.Length) % cachedClips.Length;
            if (cachedClips[idx]) return cachedClips[idx];
            int frames = stereo.Length / Channels;
            cachedClips[idx] = AudioClip.Create("KahvehaneMenuMuzigi_" + idx, frames, Channels, SampleRate, false);
            cachedClips[idx].SetData(stereo, 0);
            return cachedClips[idx];
        }

        public float[] GenerateStereoSamples() => GenerateStereoSamplesForTrack(trackIndex);

        public float[] GenerateStereoSamplesForTrack(int track)
        {
            int idx = ((track % TrackNames.Length) + TrackNames.Length) % TrackNames.Length;
            int transpose = idx == 1 ? -2 : idx == 2 ? 2 : 0;
            float decayBoost = idx == 1 ? 0.0005f : idx == 2 ? -0.0006f : 0f;
            float bendirMul = idx == 1 ? 0.72f : idx == 2 ? 1.18f : 1f;
            int loopFrames = Mathf.RoundToInt(DurationSeconds * SampleRate);
            int tailFrames = Mathf.RoundToInt(TailSeconds * SampleRate);
            int totalFrames = loopFrames + tailFrames;

            var left = new float[totalFrames];
            var right = new float[totalFrames];
            var rng = new System.Random(10101 + idx * 733);

            // 1. Warm velvety chord pad bed (subtle ambient depth).
            RenderPad(left, right, loopFrames);

            // 2. Gentle right-panned acoustic arpeggio & bass plucks.
            for (int bar = 0; bar < TotalBars; bar++)
            {
                int[] chord = Chords[bar];
                float barBeat = bar * BeatsPerBar;

                // Warm bass pluck on beat 0 and soft fifth/root on beat 2.5
                StampPluck(left, right, barBeat, MidiToFreq(chord[0] - 12 + transpose), 2.2f, 0.34f, 0.04f, 0.9965f + decayBoost, 0.25f, rng);
                StampPluck(left, right, barBeat + 2.5f, MidiToFreq(chord[1] - 12 + transpose), 1.4f, 0.22f, 0.06f, 0.9960f + decayBoost, 0.28f, rng);

                // Gentle plucked arpeggio shimmer (right side)
                StampPluck(left, right, barBeat + 0.5f, MidiToFreq(chord[1] + transpose), 1.6f, 0.16f, 0.28f, 0.9945f + decayBoost, 0.40f, rng);
                StampPluck(left, right, barBeat + 1.5f, MidiToFreq(chord[2] + transpose), 1.6f, 0.18f, 0.32f, 0.9945f + decayBoost, 0.42f, rng);
                StampPluck(left, right, barBeat + 2.0f, MidiToFreq(chord[3] + transpose), 1.6f, 0.15f, 0.36f, 0.9940f + decayBoost, 0.45f, rng);
                StampPluck(left, right, barBeat + 3.0f, MidiToFreq(chord[2] + transpose), 1.2f, 0.14f, 0.30f, 0.9940f + decayBoost, 0.42f, rng);

                // Subtle wooden bendir frame-drum groove (cozy cafe pulse)
                StampBendir(left, right, barBeat + 0.0f, isDum: true, amp: 0.13f * bendirMul, rng);
                StampBendir(left, right, barBeat + 1.0f, isDum: false, amp: 0.055f * bendirMul, rng);
                StampBendir(left, right, barBeat + 2.5f, isDum: true, amp: 0.095f * bendirMul, rng);
                StampBendir(left, right, barBeat + 3.0f, isDum: false, amp: 0.060f * bendirMul, rng);
            }

            // 3. Lead acoustic Ud / nylon melody (left-center warmth).
            for (int i = 0; i < Melody.Length; i++)
            {
                var n = Melody[i];
                int midi = n.Midi + transpose;
                if (idx == 1 && (i % 4 == 1)) midi -= 1; // Hicaz color shift
                else if (idx == 2 && (i % 5 == 2)) midi += 2; // Airy garden lift
                StampPluck(left, right, n.Beat, MidiToFreq(midi), n.DurationBeats + 0.7f,
                    n.Velocity * 0.46f, n.Pan, 0.9958f + decayBoost, idx == 2 ? 0.56f : 0.48f, rng);
            }

            // 4. Warm stereo wooden-room reverb (parallel Schroeder comb filters).
            ApplyStereoRoomReverb(left, right, wetMix: 0.24f);

            // 5. Seamless loop wrap: fold the 2.4s reverb tail back into the start of the loop.
            for (int i = 0; i < tailFrames && i < loopFrames; i++)
            {
                float fade = 1f - (float)i / tailFrames;
                left[i] += left[loopFrames + i] * fade;
                right[i] += right[loopFrames + i] * fade;
            }

            // 6. Soft-clip warmth and peak normalize to 0.80 so it sits gently under UI.
            float peak = 0.0001f;
            for (int i = 0; i < loopFrames; i++)
            {
                left[i] = (float)Math.Tanh(left[i] * 1.15f);
                right[i] = (float)Math.Tanh(right[i] * 1.15f);
                float a = Math.Abs(left[i]);
                float b = Math.Abs(right[i]);
                if (a > peak) peak = a;
                if (b > peak) peak = b;
            }

            float gain = 0.78f / peak;
            var interleaved = new float[loopFrames * Channels];
            for (int i = 0; i < loopFrames; i++)
            {
                interleaved[i * 2] = left[i] * gain;
                interleaved[i * 2 + 1] = right[i] * gain;
            }
            return interleaved;
        }

        void RenderPad(float[] left, float[] right, int loopFrames)
        {
            float barSec = BeatsPerBar * BeatSeconds;
            int barFrames = Mathf.RoundToInt(barSec * SampleRate);

            for (int bar = 0; bar < TotalBars; bar++)
            {
                int start = bar * barFrames;
                int len = Math.Min(barFrames + SampleRate / 2, left.Length - start);
                int[] chord = Chords[bar];

                for (int n = 0; n < chord.Length; n++)
                {
                    float freq = MidiToFreq(chord[n]);
                    float pan = (n % 2 == 0 ? -0.22f : 0.22f);
                    float gainL = Mathf.Sqrt(0.5f * (1f - pan)) * 0.048f;
                    float gainR = Mathf.Sqrt(0.5f * (1f + pan)) * 0.048f;
                    float w1 = 2f * Mathf.PI * freq / SampleRate;
                    float w2 = 2f * Mathf.PI * (freq * 2f) / SampleRate;
                    float phaseOffset = (bar * 1.3f + n * 0.7f);

                    for (int i = 0; i < len; i++)
                    {
                        float t = (float)i / barFrames;
                        float env = SmoothBell(t);
                        float vibrato = 1f + 0.0018f * Mathf.Sin(2f * Mathf.PI * 3.2f * i / SampleRate);
                        float s = (Mathf.Sin(w1 * i * vibrato + phaseOffset) +
                                   0.22f * Mathf.Sin(w2 * i + phaseOffset)) * env;
                        int idx = start + i;
                        left[idx] += s * gainL;
                        right[idx] += s * gainR;
                    }
                }
            }
        }

        void StampPluck(float[] left, float[] right, float beat, float freq, float durBeats,
            float amp, float pan, float decay, float brightness, System.Random rng)
        {
            int start = Mathf.RoundToInt(beat * BeatSeconds * SampleRate);
            int len = Mathf.RoundToInt(durBeats * BeatSeconds * SampleRate);
            if (start < 0 || start >= left.Length) return;
            len = Math.Min(len, left.Length - start);
            if (len <= 0 || freq < 30f) return;

            int period = Math.Max(8, Mathf.RoundToInt(SampleRate / freq));
            var ring = new float[period];

            // Warm filtered pluck excitation (low-passed noise + soft sine fundamental for woody Ud attack).
            float lp = 0f;
            float alpha = Mathf.Clamp(brightness, 0.15f, 0.75f);
            for (int i = 0; i < period; i++)
            {
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp += alpha * (white - lp);
                float body = Mathf.Sin(2f * Mathf.PI * i / period) * 0.35f;
                ring[i] = (lp * 0.65f + body) * amp;
            }

            float gainL = Mathf.Sqrt(0.5f * (1f - Mathf.Clamp(pan, -0.9f, 0.9f)));
            float gainR = Mathf.Sqrt(0.5f * (1f + Mathf.Clamp(pan, -0.9f, 0.9f)));
            int releaseFrames = Math.Min(len / 4, SampleRate / 5);
            int pos = 0;

            for (int i = 0; i < len; i++)
            {
                int next = pos + 1;
                if (next >= period) next = 0;

                float sample = ring[pos];
                // Karplus-Strong low-pass damping filter
                ring[pos] = 0.5f * (sample + ring[next]) * decay;
                pos = next;

                float env = 1f;
                if (i < 96) env = i / 96f; // 3ms anti-click attack
                else if (i > len - releaseFrames) env = (float)(len - i) / releaseFrames;

                float v = sample * env;
                left[start + i] += v * gainL;
                right[start + i] += v * gainR;
            }
        }

        void StampBendir(float[] left, float[] right, float beat, bool isDum, float amp, System.Random rng)
        {
            int start = Mathf.RoundToInt(beat * BeatSeconds * SampleRate);
            int len = Math.Min(SampleRate / (isDum ? 3 : 7), left.Length - start);
            if (start < 0 || len <= 0) return;

            float pan = isDum ? 0.0f : 0.16f;
            float gainL = Mathf.Sqrt(0.5f * (1f - pan));
            float gainR = Mathf.Sqrt(0.5f * (1f + pan));

            for (int i = 0; i < len; i++)
            {
                float t = (float)i / SampleRate;
                float s;
                if (isDum)
                {
                    // Warm deep frame-drum membrane thump (~102 Hz dropping gently to ~84 Hz)
                    float freq = 84f + 26f * Mathf.Exp(-24f * t);
                    float attack = Math.Min(1f, i / 48f);
                    s = Mathf.Sin(2f * Mathf.PI * freq * t) * Mathf.Exp(-10.5f * t) * attack * amp;
                }
                else
                {
                    // Soft wooden rim tap
                    float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
                    float tone = Mathf.Sin(2f * Mathf.PI * 520f * t) * 0.55f + noise * 0.45f;
                    s = tone * Mathf.Exp(-38f * t) * amp;
                }
                left[start + i] += s * gainL;
                right[start + i] += s * gainR;
            }
        }

        void ApplyStereoRoomReverb(float[] left, float[] right, float wetMix)
        {
            int[] delaysL = { 1051, 1327, 1699, 2081 };
            int[] delaysR = { 1103, 1381, 1747, 2143 };
            float[] gains = { 0.62f, 0.58f, 0.54f, 0.50f };

            var wetL = new float[left.Length];
            var wetR = new float[right.Length];

            for (int c = 0; c < delaysL.Length; c++)
            {
                RunComb(left, wetL, delaysL[c], gains[c], 0.25f);
                RunComb(right, wetR, delaysR[c], gains[c], 0.25f);
            }

            float dry = 1f - wetMix * 0.5f;
            for (int i = 0; i < left.Length; i++)
            {
                left[i] = left[i] * dry + wetL[i] * wetMix;
                right[i] = right[i] * dry + wetR[i] * wetMix;
            }
        }

        static void RunComb(float[] input, float[] outputAccum, int delay, float feedback, float scale)
        {
            var buf = new float[delay];
            int idx = 0;
            float lp = 0f;
            for (int i = 0; i < input.Length; i++)
            {
                float y = buf[idx];
                lp = lp * 0.35f + y * 0.65f; // Warm wooden high-frequency absorption
                buf[idx] = input[i] + lp * feedback;
                outputAccum[i] += y * scale;
                idx++;
                if (idx >= delay) idx = 0;
            }
        }

        static float SmoothBell(float t)
        {
            if (t <= 0f || t >= 1.12f) return 0f;
            float fadeIn = Mathf.Clamp01(t / 0.14f);
            float fadeOut = Mathf.Clamp01((1.12f - t) / 0.24f);
            return fadeIn * fadeIn * (3f - 2f * fadeIn) * fadeOut;
        }

        static float MidiToFreq(int midi) => 440f * Mathf.Pow(2f, (midi - 69) / 12f);
    }
}
