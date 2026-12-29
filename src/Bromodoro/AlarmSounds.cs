using System.IO;
using System.Text;

namespace Bromodoro;

public enum AlarmSound { KitchenTimer, Bell, Chime, Digital, Marimba, Own }

/// <summary>The built-in alarms, made from sine waves so there are no sound files to ship.</summary>
public static class AlarmSounds
{
    private const int Rate = 44100;

    /// <summary>A complete WAV file at the given volume, 0 to 100.</summary>
    public static byte[] Wav(AlarmSound sound, int volume)
    {
        float[] samples = Render(sound);
        // Hearing is not linear; the curve makes half volume sound like about half.
        double gain = Math.Pow(Math.Clamp(volume, 0, 100) / 100.0, 1.5) * 0.95 / samples.Max(Math.Abs);

        MemoryStream stream = new();
        using BinaryWriter w = new(stream);
        int bytes = samples.Length * 2;
        w.Write(Encoding.ASCII.GetBytes("RIFF")); w.Write(36 + bytes);
        w.Write(Encoding.ASCII.GetBytes("WAVEfmt ")); w.Write(16);
        w.Write((short)1); w.Write((short)1); w.Write(Rate); w.Write(Rate * 2); w.Write((short)2); w.Write((short)16);
        w.Write(Encoding.ASCII.GetBytes("data")); w.Write(bytes);
        foreach (float s in samples) w.Write((short)(s * gain * short.MaxValue));
        w.Flush();
        return stream.ToArray();
    }

    private static float[] Render(AlarmSound sound)
    {
        switch (sound)
        {
            case AlarmSound.Bell:
            {
                float[] b = new float[Rate * 6];
                for (int i = 0; i < 3; i++)
                    foreach ((double ratio, double amp, double decay) in
                        new[] { (0.5, 0.5, 1.2), (1, 1, 1.8), (1.19, 0.6, 2.2), (1.5, 0.45, 2.8), (2, 0.6, 3.2), (2.74, 0.35, 4.5) })
                        Strike(b, i * 1.4, 620 * ratio, amp, decay);
                return b;
            }
            case AlarmSound.Chime:
            {
                float[] b = new float[(int)(Rate * 5.5)];
                double[] notes = [659.3, 784, 987.8, 1318.5];
                for (int i = 0; i < 8; i++)
                {
                    double at = i / 4 * 2.2 + i % 4 * 0.26;
                    Strike(b, at, notes[i % 4], 1, 2.6);
                    Strike(b, at, notes[i % 4] * 2, 0.35, 4);
                }
                return b;
            }
            case AlarmSound.Digital:
            {
                float[] b = new float[(int)(Rate * 4.2)];
                for (int group = 0; group < 4; group++)
                    for (int beep = 0; beep < 4; beep++)
                        foreach ((double f, double amp) in new[] { (1950.0, 1.0), (5850, 0.3) })
                            Tone(b, group * 1.05 + beep * 0.15, 0.09, f, amp);
                return b;
            }
            case AlarmSound.Marimba:
            {
                float[] b = new float[Rate * 5];
                double[] tune = [523.3, 659.3, 784, 1046.5, 784, 880, 1046.5];
                for (int i = 0; i < 14; i++)
                {
                    double at = i / 7 * 2.2 + i % 7 * 0.2;
                    Strike(b, at, tune[i % 7], 1, 6);
                    Strike(b, at, tune[i % 7] * 3.95, 0.3, 16);
                }
                return b;
            }
            default: // a clapper rattling between two small bells
            {
                float[] b = new float[(int)(Rate * 5.2)];
                for (int ring = 0; ring < 2; ring++)
                    for (int i = 0; i < 44; i++)
                        foreach ((double f, double amp) in new[] { (2150.0, 1.0), (3420, 0.7), (5130, 0.4) })
                            Strike(b, ring * 2.5 + i * 0.042, f * (i % 2 == 0 ? 1 : 1.07), amp, i == 43 ? 5 : 16);
                return b;
            }
        }
    }

    private static void Strike(float[] buffer, double at, double frequency, double amplitude, double decay)
    {
        int start = (int)(at * Rate);
        int length = Math.Min(buffer.Length - start, (int)(7 / decay * Rate));
        for (int i = 0; i < length; i++)
        {
            double t = (double)i / Rate;
            double fade = Math.Min(1, Math.Min(t * 500, (double)(length - i) / 400)); // no clicks at either end
            buffer[start + i] += (float)(amplitude * fade * Math.Exp(-t * decay) * Math.Sin(2 * Math.PI * frequency * t));
        }
    }

    private static void Tone(float[] buffer, double at, double seconds, double frequency, double amplitude)
    {
        int start = (int)(at * Rate), length = (int)(seconds * Rate);
        for (int i = 0; i < length; i++)
        {
            double fade = Math.Min(1, Math.Min(i, length - i) / 150.0);
            buffer[start + i] += (float)(amplitude * fade * Math.Sin(2 * Math.PI * frequency * i / Rate));
        }
    }
}
