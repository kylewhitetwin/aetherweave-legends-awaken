// Renders every hero's babble voice to WAV files with the game's own code (Voice.Profile + VoiceSynth).
// Run Tools/voice/preview.sh; files land in Tools/voice/out/.
using System;
using System.IO;
using Aetherweave;

static class VoicePreview
{
    static void Main(string[] args)
    {
        string list = args[0], outDir = args[1];
        Directory.CreateDirectory(outDir);
        foreach (var line in File.ReadAllLines(list))
        {
            var parts = line.Split('\t');
            if (parts.Length < 3) continue;
            var c = UnityEngine.ScriptableObject.CreateInstance<CharacterData>();
            c.id = parts[0];
            c.personality = (Personality)Enum.Parse(typeof(Personality), parts[1]);
            c.voicePitch = float.Parse(parts[2], System.Globalization.CultureInfo.InvariantCulture);
            var p = Voice.Profile(c);
            int sr = 22050;
            var talk = VoiceSynth.Render(p, Math.Max(6, (int)Math.Round(2.2 * p.speed)), 11, VoiceMood.Talk, sr);
            var happy = VoiceSynth.Render(p, 5, 7, VoiceMood.Happy, sr);
            var shout = VoiceSynth.Render(p, 3, 3, VoiceMood.Shout, sr);
            var cry = VoiceSynth.Render(p, 4, 5, VoiceMood.Cry, sr);
            var all = Join(sr, talk, happy, shout, cry);
            WriteWav(Path.Combine(outDir, c.id + ".wav"), all, sr);
            Console.WriteLine(c.id + "  " + parts[1] + "  pitch " + p.pitch.ToString("0") + " Hz, " + p.speed.ToString("0.0") + " syll/s, growl " + p.growl + ", breath " + p.breath);
        }
    }

    static float[] Join(int sr, params float[][] parts)
    {
        int gap = sr * 45 / 100, n = 0;
        foreach (var p in parts) n += p.Length + gap;
        var r = new float[n]; int at = 0;
        foreach (var p in parts) { Array.Copy(p, 0, r, at, p.Length); at += p.Length + gap; }
        return r;
    }

    static void WriteWav(string path, float[] d, int sr)
    {
        using (var w = new BinaryWriter(File.Create(path)))
        {
            w.Write("RIFF".ToCharArray()); w.Write(36 + d.Length * 2); w.Write("WAVEfmt ".ToCharArray());
            w.Write(16); w.Write((short)1); w.Write((short)1); w.Write(sr); w.Write(sr * 2); w.Write((short)2); w.Write((short)16);
            w.Write("data".ToCharArray()); w.Write(d.Length * 2);
            foreach (var v in d) w.Write((short)Math.Round(Math.Max(-1, Math.Min(1, v)) * 32000));
        }
    }
}
