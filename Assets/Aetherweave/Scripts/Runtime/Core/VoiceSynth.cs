using System;

namespace Aetherweave
{
    public enum VoiceMood { Talk, Happy, Shout, Cry, Hurt }

    /// <summary>How a hero sounds. Built from the hero's voicePitch and personality in <see cref="Voice.Profile"/>.</summary>
    public sealed class VoiceProfile
    {
        /// <summary>Speaking pitch in Hz (adult male voices sit around 85-180).</summary>
        public float pitch = 120f;
        /// <summary>Syllables a second.</summary>
        public float speed = 6.5f;
        /// <summary>Body size: above 1 lowers the formants (bigger chest, deeper resonance).</summary>
        public float size = 1f;
        /// <summary>Breathiness / rasp, 0-1.</summary>
        public float breath = 0.15f;
        /// <summary>Growl (a rough subharmonic), 0-1.</summary>
        public float growl;
        /// <summary>How much the pitch moves between syllables, in semitones.</summary>
        public float melody = 2.5f;
        /// <summary>Brightness of the tone, 0-1.</summary>
        public float bright = 0.5f;
        /// <summary>Pitch glide inside each syllable, in semitones (suave drawl when above 0).</summary>
        public float slide;
        /// <summary>Picks this voice's favourite vowels and consonants.</summary>
        public int seed;
    }

    /// <summary>
    /// "Babble" speech: syllables of made-up words in a hero's voice, the way Animal Crossing or Undertale voice their characters.
    /// Plain C# (no Unity types), so Tools/voice can render the same voices to WAV files outside Unity.
    /// Additive synthesis: a glottal source of harmonics, shaped by vowel formants, with noise for consonants and breath.
    /// </summary>
    public static class VoiceSynth
    {
        // male vowel formants (Hz): a, e, i, o, u, and the neutral "uh"
        static readonly float[,] Vowels =
        {
            { 730, 1090, 2440 }, { 530, 1840, 2480 }, { 300, 2200, 2950 }, { 570, 840, 2410 }, { 320, 870, 2240 }, { 600, 1200, 2500 },
        };
        static readonly float[] FormantGain = { 1f, 0.62f, 0.3f };
        static readonly float[] FormantWidth = { 90f, 120f, 170f };

        enum Onset { None, Plosive, Fricative, Nasal, Liquid, Breath }

        public static float[] Render(VoiceProfile p, int syllables, int seed, VoiceMood mood, int sampleRate = 22050)
        {
            var rng = new Random(seed * 7919 + p.seed);
            var plan = new Random(p.seed); // this voice's habits (stable across lines)
            syllables = Math.Max(1, Math.Min(32, syllables));

            float basePitch = p.pitch, speed = p.speed, melody = p.melody, bright = p.bright, breath = p.breath, loud = 1f;
            float endBend = -2f; // semitones over the last syllable
            switch (mood)
            {
                case VoiceMood.Happy: basePitch *= 1.08f; melody *= 1.25f; endBend = 4.5f; break;
                case VoiceMood.Shout: basePitch *= 1.28f; speed *= 1.1f; bright = Math.Min(1f, bright + 0.3f); breath += 0.08f; loud = 1.25f; endBend = -1f; break;
                case VoiceMood.Cry: basePitch *= 1.32f; bright = Math.Min(1f, bright + 0.35f); breath += 0.1f; loud = 1.35f; endBend = -3.5f; melody *= 0.6f; break;
                case VoiceMood.Hurt: basePitch *= 1.15f; speed *= 1.3f; breath += 0.25f; endBend = -5f; break;
            }

            // favourite vowels and onsets give each voice its own "language"
            int[] vowelBag = new int[4];
            for (int i = 0; i < vowelBag.Length; i++) vowelBag[i] = plan.Next(6);
            Onset[] onsetBag = { Onset.Plosive, Onset.Nasal, Onset.Liquid, Onset.Fricative, (Onset)(1 + plan.Next(5)), Onset.None };

            // ---- lay out the syllables
            var start = new float[syllables];
            var dur = new float[syllables];
            var vowel = new int[syllables];
            var onset = new Onset[syllables];
            var semis = new float[syllables];
            var amps = new float[syllables];
            float t = 0.02f;
            for (int s = 0; s < syllables; s++)
            {
                float d = (1f / speed) * (0.75f + 0.5f * (float)rng.NextDouble());
                bool last = s == syllables - 1;
                if (last) d *= mood == VoiceMood.Cry ? 2.6f : mood == VoiceMood.Shout ? 1.5f : 1.3f;
                start[s] = t; dur[s] = d;
                vowel[s] = rng.NextDouble() < 0.7 ? vowelBag[rng.Next(vowelBag.Length)] : rng.Next(6);
                onset[s] = s == 0 && mood == VoiceMood.Cry ? Onset.Breath : onsetBag[rng.Next(onsetBag.Length)];
                float decl = -1.6f * s / Math.Max(1, syllables - 1); // phrases drift down
                if (mood == VoiceMood.Cry) decl = 2.5f * s / Math.Max(1, syllables - 1); // battle cries build up
                semis[s] = decl + melody * ((float)rng.NextDouble() - 0.5f) * 1.6f;
                bool stressed = s == 0 || rng.NextDouble() < 0.3;
                amps[s] = (stressed ? 1f : 0.82f) * (0.9f + 0.1f * (float)rng.NextDouble());
                t += d;
                if (!last) t += rng.NextDouble() < 0.22 ? 0.07f + 0.06f * (float)rng.NextDouble() : 0.012f; // word gaps
            }
            float total = t + 0.06f;
            int n = (int)(total * sampleRate);
            var buf = new float[n];

            // ---- synthesis
            double phase = 0;
            float noiseLp = 0, noisePrev = 0, hpPrev = 0;
            const int Block = 32;
            int maxH = 64;
            var w = new float[maxH + 1];
            int curSyl = 0;
            float f0 = basePitch;
            float[] fm = new float[3];
            for (int b0 = 0; b0 < n; b0 += Block)
            {
                float tb = (float)b0 / sampleRate;
                while (curSyl < syllables - 1 && tb >= start[curSyl + 1]) curSyl++;
                int s = curSyl;
                float local = Clamp01((tb - start[s]) / dur[s]);
                bool lastSyl = s == syllables - 1;

                // pitch: syllable target, glide inside the syllable, end bend, vibrato
                float semi = semis[s] + p.slide * (local - 0.5f) + (lastSyl ? endBend * local : 0f);
                f0 = basePitch * (float)Math.Pow(2, semi / 12f) * (1f + 0.007f * (float)Math.Sin(2 * Math.PI * 5.3 * tb));

                // formants: glide from the onset shape into the vowel
                float glide = Clamp01(local * 6f);
                for (int k = 0; k < 3; k++)
                {
                    float target = Vowels[vowel[s], k];
                    float from = onset[s] == Onset.Nasal ? (k == 0 ? 260 : k == 1 ? 1150 : 2350) : onset[s] == Onset.Liquid ? (k == 0 ? 330 : k == 1 ? 950 : 2300) : target;
                    fm[k] = (from + (target - from) * glide) / p.size;
                }

                // harmonic weights for this block: spectral tilt times formant resonances
                int H = Math.Min(maxH, (int)(Math.Min(5200f, sampleRate * 0.45f) / f0));
                float tilt = 1.15f - 0.55f * bright;
                for (int h = 1; h <= H; h++)
                {
                    float fh = h * f0, g = 0;
                    for (int k = 0; k < 3; k++)
                    {
                        float x = (fh - fm[k]) / (FormantWidth[k] * 0.5f);
                        g += FormantGain[k] / (1f + x * x);
                    }
                    w[h] = (float)(Math.Pow(h, -tilt) * (0.08 + g));
                }

                int b1 = Math.Min(n, b0 + Block);
                for (int i = b0; i < b1; i++)
                {
                    float ti = (float)i / sampleRate;
                    // syllable envelope (attack, release), consonant onset gap
                    float rel = ti - start[s];
                    float env = 0, cons = 0;
                    if (rel >= 0 && rel <= dur[s] + 0.05f)
                    {
                        float onsetLen = onset[s] == Onset.Plosive ? 0.018f : onset[s] == Onset.Fricative ? 0.05f : onset[s] == Onset.Breath ? 0.07f : 0f;
                        float vrel = rel - onsetLen;
                        float a = vrel < 0 ? 0 : Math.Min(1f, vrel / 0.016f);
                        float r = Clamp01((dur[s] + 0.04f - rel) / 0.05f);
                        env = a * r * amps[s];
                        if (onset[s] == Onset.Nasal) env *= 0.55f + 0.45f * Clamp01(rel / 0.05f);
                        if (rel < onsetLen) cons = onset[s] == Onset.Plosive ? (rel < 0.007f ? 0.9f : 0.15f) : onset[s] == Onset.Fricative ? 0.55f * (float)Math.Sin(Math.PI * rel / onsetLen) : 0.35f * (float)Math.Sin(Math.PI * rel / onsetLen);
                    }

                    // voiced part: sum of harmonics via the sine recurrence
                    phase += 2 * Math.PI * f0 / sampleRate;
                    if (phase > 2 * Math.PI * 1000) phase -= 2 * Math.PI * 1000;
                    double c2 = 2 * Math.Cos(phase), sPrev = 0, sCur = Math.Sin(phase), voiced = 0;
                    for (int h = 1; h <= H; h++)
                    {
                        voiced += w[h] * sCur;
                        double sNext = c2 * sCur - sPrev; sPrev = sCur; sCur = sNext;
                    }
                    // growl: a rough subharmonic (big, gruff voices)
                    if (p.growl > 0) voiced *= 1 + p.growl * 0.55 * Math.Sin(phase * 0.5) * (0.6 + 0.4 * Math.Sin(phase * 0.25));

                    // noise: white -> high-passed (s, t, k) or low-passed (h, breath)
                    float wn = (float)rng.NextDouble() * 2f - 1f;
                    float hp = wn - noisePrev; noisePrev = wn;
                    noiseLp += 0.25f * (wn - noiseLp);
                    float hiss = onset[s] == Onset.Fricative && (s + p.seed) % 3 == 0 ? noiseLp * 1.6f : hp * 0.6f;
                    float breathy = breath * noiseLp * (0.6f + 0.4f * (float)Math.Max(0, Math.Sin(phase)));

                    buf[i] = (float)(voiced * 0.32 * env) + cons * hiss + breathy * env * 0.9f;
                }
            }

            // ---- tidy: DC block, normalise, soft clip, fades
            float y = 0, xPrev = 0, peak = 1e-4f;
            for (int i = 0; i < n; i++) { float x = buf[i]; y = x - xPrev + 0.995f * y; xPrev = x; buf[i] = y; peak = Math.Max(peak, Math.Abs(y)); }
            float gain = 0.8f * loud / peak;
            int fade = sampleRate / 200;
            for (int i = 0; i < n; i++)
            {
                float v = buf[i] * gain;
                v = (float)Math.Tanh(v * 1.1f) / (float)Math.Tanh(1.1f);
                if (i < fade) v *= (float)i / fade;
                if (i > n - fade) v *= (float)(n - i) / fade;
                buf[i] = Math.Max(-0.98f, Math.Min(0.98f, v));
            }
            GC.KeepAlive(hpPrev);
            return buf;
        }

        static float Clamp01(float v) { return v < 0 ? 0 : v > 1 ? 1 : v; }
    }
}
