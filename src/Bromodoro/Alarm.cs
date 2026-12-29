using System.IO;
using System.Media;
using System.Windows.Media;
using System.Windows.Threading;

namespace Bromodoro;

/// <summary>Plays the alarm the user picked, until it ends or something stops it.</summary>
public sealed class Alarm
{
    private readonly Settings _settings;
    private readonly DispatcherTimer _limit = new() { Interval = TimeSpan.FromSeconds(30) };
    private SoundPlayer? _builtIn; // fields, so neither player is collected while it plays
    private MediaPlayer? _file;

    public Alarm(Settings settings)
    {
        _settings = settings;
        _limit.Tick += (_, _) => Stop(); // the user's own file may be a whole song
    }

    public void Play()
    {
        Stop();
        if (_settings.Volume == 0) return;

        if (_settings.Alarm != AlarmSound.Own)
        {
            PlayBuiltIn(_settings.Alarm);
        }
        else if (File.Exists(_settings.OwnSound))
        {
            _file = new MediaPlayer { Volume = _settings.Volume / 100.0 };
            _file.MediaFailed += (_, _) => PlayBuiltIn(default);
            _file.Open(new Uri(_settings.OwnSound));
            _file.Play();
            _limit.Start();
        }
        else
        {
            PlayBuiltIn(default); // never stay silent because a file was moved
        }
    }

    public void Stop()
    {
        _limit.Stop();
        _builtIn?.Stop();
        _builtIn = null;
        _file?.Close();
        _file = null;
    }

    private void PlayBuiltIn(AlarmSound sound)
    {
        _builtIn = new SoundPlayer(new MemoryStream(AlarmSounds.Wav(sound, _settings.Volume)));
        _builtIn.Play();
    }
}
