using System.Diagnostics;
using Raylib_cs;

sealed class SynthAudio : IDisposable
{
    public Sound KeyClick { get; }
    public Sound ModemChime { get; }
    public Sound LaunchAlarm { get; }

    public SynthAudio()
    {
        KeyClick = BuildToneSound(980f, 420f, 0.028f, 0.22f, square: true);
        ModemChime = BuildToneSound(1200f, 2400f, 0.26f, 0.25f, square: false);
        LaunchAlarm = BuildToneSound(520f, 880f, 0.42f, 0.28f, square: true);
    }

    public static void SpeakJoshua(string phrase)
    {
        try
        {
            var psi = new ProcessStartInfo("espeak-ng")
            {
                UseShellExecute = false,
                CreateNoWindow = true
            };
            psi.ArgumentList.Add("-v");
            psi.ArgumentList.Add("en-us");
            psi.ArgumentList.Add("-s");
            psi.ArgumentList.Add("135");
            psi.ArgumentList.Add("-p");
            psi.ArgumentList.Add("32");
            psi.ArgumentList.Add(phrase);
            Process.Start(psi);
        }
        catch
        {
            // Skip speech if espeak-ng is unavailable
        }
    }

    private static Sound BuildToneSound(float freqStart, float freqEnd, float durationSec, float volume, bool square)
    {
        const int sampleRate = 22050;
        int sampleCount = Math.Max(1, (int)(sampleRate * durationSec));
        int dataBytes = sampleCount * 2;
        byte[] wav = new byte[44 + dataBytes];

        using (var ms = new MemoryStream(wav))
        using (var bw = new BinaryWriter(ms))
        {
            bw.Write("RIFF"u8);
            bw.Write(36 + dataBytes);
            bw.Write("WAVE"u8);
            bw.Write("fmt "u8);
            bw.Write(16);
            bw.Write((short)1);
            bw.Write((short)1);
            bw.Write(sampleRate);
            bw.Write(sampleRate * 2);
            bw.Write((short)2);
            bw.Write((short)16);
            bw.Write("data"u8);
            bw.Write(dataBytes);

            double phase = 0;
            for (int i = 0; i < sampleCount; i++)
            {
                float t = i / (float)sampleCount;
                float env = 1f - t;
                float freq = freqStart + (freqEnd - freqStart) * t;
                phase += 2.0 * Math.PI * freq / sampleRate;
                double raw = square ? Math.Sign(Math.Sin(phase)) : Math.Sin(phase);
                short sample = (short)Math.Clamp(raw * env * volume * short.MaxValue, short.MinValue, short.MaxValue);
                bw.Write(sample);
            }
        }

        string tempWav = Path.Combine(Path.GetTempPath(), $"wopr_{Guid.NewGuid():N}.wav");
        try
        {
            File.WriteAllBytes(tempWav, wav);
            Wave wave = Raylib.LoadWave(tempWav);
            Sound sound = Raylib.LoadSoundFromWave(wave);
            Raylib.UnloadWave(wave);
            return sound;
        }
        finally
        {
            if (File.Exists(tempWav))
                File.Delete(tempWav);
        }
    }

    public void Dispose()
    {
        Raylib.UnloadSound(KeyClick);
        Raylib.UnloadSound(ModemChime);
        Raylib.UnloadSound(LaunchAlarm);
    }
}
