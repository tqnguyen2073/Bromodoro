using System.IO;
using Xunit;

namespace Bromodoro.Tests;

public sealed class StoreTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "bromodoro-" + Guid.NewGuid());
    private string DataFile => Path.Combine(_folder, "data.json");

    public void Dispose()
    {
        if (Directory.Exists(_folder)) Directory.Delete(_folder, recursive: true);
    }

    [Fact]
    public void MissingFileGivesDefaults() => Assert.Equal(25, new Store(_folder).Load().Settings.FocusMinutes);

    [Fact]
    public void RoundTripsAPausedSession()
    {
        AppData data = new();
        data.Settings.FocusMinutes = 50;
        data.Settings.Anchor = WidgetAnchor.Clock;
        data.Days["2026-01-05"] = new DayTotal { Sessions = 3, Minutes = 75 };
        PomodoroTimer timer = new(data, TimeProvider.System);
        timer.Start();
        data.Session.RemainingSeconds = 90;
        new Store(_folder).Save(data);

        AppData loaded = new Store(_folder).Load();
        PomodoroTimer restored = new(loaded, TimeProvider.System);
        Assert.Equal(WidgetAnchor.Clock, loaded.Settings.Anchor);
        Assert.Equal(3, loaded.Days["2026-01-05"].Sessions);
        Assert.False(restored.IsRunning);
        Assert.Equal(TimeSpan.FromSeconds(90), restored.Remaining);
        Assert.Equal(TimeSpan.FromMinutes(50), restored.Total);
    }

    [Theory]
    [InlineData("{ not json")]
    [InlineData("")]
    public void BrokenFileIsKeptAsideAndDefaultsUsed(string content)
    {
        Directory.CreateDirectory(_folder);
        File.WriteAllText(DataFile, content);
        Assert.Equal(25, new Store(_folder).Load().Settings.FocusMinutes);
        Assert.True(File.Exists(DataFile + ".bad"));
    }

    [Fact]
    public void OutOfRangeAndNullValuesAreRepaired()
    {
        Directory.CreateDirectory(_folder);
        File.WriteAllText(DataFile, """{"Settings":{"FocusMinutes":-4,"SessionsPerLongBreak":900},"Session":null}""");
        AppData data = new Store(_folder).Load();
        Assert.Equal(1, data.Settings.FocusMinutes);
        Assert.Equal(Settings.MaxSessions, data.Settings.SessionsPerLongBreak);
        Assert.NotNull(data.Session);
    }
}
