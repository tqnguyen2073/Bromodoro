using Xunit;

namespace Bromodoro.Tests;

public class AlarmSoundsTests
{
    private static short[] Samples(AlarmSound sound, int volume)
    {
        byte[] wav = AlarmSounds.Wav(sound, volume);
        Assert.Equal("RIFF"u8.ToArray(), wav[..4]);
        Assert.Equal(wav.Length - 8, BitConverter.ToInt32(wav, 4));
        Assert.Equal(wav.Length - 44, BitConverter.ToInt32(wav, 40));
        short[] samples = new short[(wav.Length - 44) / 2];
        Buffer.BlockCopy(wav, 44, samples, 0, wav.Length - 44);
        return samples;
    }

    private static int Peak(short[] samples) => samples.Max(s => Math.Abs((int)s));

    [Theory]
    [InlineData(AlarmSound.KitchenTimer)]
    [InlineData(AlarmSound.Bell)]
    [InlineData(AlarmSound.Chime)]
    [InlineData(AlarmSound.Digital)]
    [InlineData(AlarmSound.Marimba)]
    public void IsLoudLongAndEndsQuietly(AlarmSound sound)
    {
        short[] samples = Samples(sound, 100);
        Assert.InRange(Peak(samples), 30000, 32000);
        Assert.InRange(samples.Length / 44100.0, 4, 7);
        Assert.True(Peak(samples[^50..]) < 1000, "would end with a click");
    }

    [Fact]
    public void VolumeTurnsItDown()
    {
        Assert.True(Peak(Samples(AlarmSound.Bell, 40)) < Peak(Samples(AlarmSound.Bell, 80)));
        Assert.Equal(0, Peak(Samples(AlarmSound.Bell, 0)));
    }
}
