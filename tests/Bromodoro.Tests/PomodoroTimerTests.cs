using Xunit;

namespace Bromodoro.Tests;

public class PomodoroTimerTests
{
    private sealed class FakeClock : TimeProvider
    {
        private DateTimeOffset _now = new(2026, 1, 5, 9, 0, 0, TimeSpan.Zero);
        public override DateTimeOffset GetUtcNow() => _now;
        public override long GetTimestamp() => _now.Ticks;
        public override long TimestampFrequency => TimeSpan.TicksPerSecond;
        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
        public void Advance(TimeSpan by) => _now += by;
    }

    private readonly FakeClock _clock = new();
    private readonly AppData _data = new();
    private readonly PomodoroTimer _timer;

    public PomodoroTimerTests() => _timer = new PomodoroTimer(_data, _clock);

    private void Run(double minutes)
    {
        for (int i = 0; i < minutes * 60; i++)
        {
            _clock.Advance(TimeSpan.FromSeconds(1));
            _timer.Tick();
        }
    }

    private void Finish()
    {
        _timer.Start();
        Run(_timer.Remaining.TotalMinutes);
    }

    [Fact]
    public void CountsDownOnlyWhileRunning()
    {
        _timer.Start();
        Run(10);
        _timer.Pause();
        Run(10);
        Assert.Equal(TimeSpan.FromMinutes(15), _timer.Remaining);
    }

    [Fact]
    public void FinishedFocusIsCountedAndWaitsForBreak()
    {
        Phase? ended = null;
        _timer.PhaseEnded += p => ended = p;
        Finish();

        Assert.Equal(Phase.Focus, ended);
        Assert.Equal(Phase.ShortBreak, _timer.Phase);
        Assert.False(_timer.IsRunning);
        Assert.True(_timer.AwaitingStart);
        Assert.Equal(1, _timer.Today.Sessions);
        Assert.Equal(25, _timer.Today.Minutes);
    }

    [Fact]
    public void LongBreakComesAfterTheConfiguredNumberOfSessions()
    {
        _data.Settings.SessionsPerLongBreak = 2;
        Finish();
        Finish();
        Finish();
        Assert.Equal(Phase.LongBreak, _timer.Phase);
        Finish();
        Assert.Equal(Phase.Focus, _timer.Phase);
        Assert.Equal(0, _timer.FocusDone);
    }

    [Fact]
    public void AutoStartRunsTheNextPhase()
    {
        _data.Settings.AutoStartBreaks = true;
        Finish();
        Assert.True(_timer.IsRunning);
        Run(5);
        Assert.Equal(Phase.Focus, _timer.Phase);
        Assert.False(_timer.IsRunning);
    }

    [Fact]
    public void SkippedFocusIsNotCounted()
    {
        _timer.Start();
        Run(10);
        _timer.Skip();
        Assert.Equal(Phase.ShortBreak, _timer.Phase);
        Assert.True(_timer.IsRunning);
        Assert.Equal(0, _timer.Today.Sessions);
        Assert.Equal(0, _timer.FocusDone);
    }

    [Fact]
    public void SkippingTheOfferedBreakStartsFocus()
    {
        Finish();
        _timer.Skip();
        Assert.Equal(Phase.Focus, _timer.Phase);
        Assert.True(_timer.IsRunning);
    }

    [Fact]
    public void SkippingAnIdlePhaseStaysIdle()
    {
        _timer.Skip();
        Assert.False(_timer.IsRunning);
    }

    [Fact]
    public void SleepPausesFocusWithoutLosingTime()
    {
        _timer.Start();
        Run(5);
        _clock.Advance(TimeSpan.FromHours(3));
        _timer.Tick();
        Assert.False(_timer.IsRunning);
        Assert.Equal(Phase.Focus, _timer.Phase);
        Assert.Equal(TimeSpan.FromMinutes(20), _timer.Remaining);
    }

    [Fact]
    public void SleepUsesUpABreak()
    {
        Finish();
        _timer.Start();
        _clock.Advance(TimeSpan.FromHours(3));
        _timer.Tick();
        Assert.Equal(Phase.Focus, _timer.Phase);
    }

    private void AssertFreshDay(PomodoroTimer timer)
    {
        Assert.Equal(Phase.Focus, timer.Phase);
        Assert.False(timer.IsRunning);
        Assert.False(timer.IsStarted);
        Assert.False(timer.AwaitingStart);
        Assert.Equal(0, timer.FocusDone);
        Assert.Equal(0, timer.Today.Sessions);
        Assert.Equal(1, _data.Days["2026-01-05"].Sessions);
    }

    [Fact]
    public void NewDayStartsOverWhileTheAppStaysOpen()
    {
        Finish();
        int changes = 0;
        _timer.Changed += () => changes++;
        _clock.Advance(TimeSpan.FromDays(1));
        _timer.Tick();
        _timer.Tick();
        AssertFreshDay(_timer);
        Assert.Equal(1, changes);
    }

    [Fact]
    public void NewDayStartsOverWhenTheAppIsReopened()
    {
        Finish();
        _timer.Start();
        Run(2);
        _timer.Pause();
        _clock.Advance(TimeSpan.FromDays(1));
        AssertFreshDay(new PomodoroTimer(_data, _clock));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void SleepingIntoANewDayStartsOver(bool duringBreak)
    {
        _data.Settings.AutoStartFocus = true;
        Finish();
        _timer.Start();
        if (!duringBreak) _timer.Skip();
        Assert.Equal(duringBreak ? Phase.ShortBreak : Phase.Focus, _timer.Phase);
        Run(1);
        _clock.Advance(TimeSpan.FromDays(1));
        _timer.Tick();
        AssertFreshDay(_timer);
    }

    [Fact]
    public void ReopeningOnTheSameDayKeepsTheSession()
    {
        Finish();
        _clock.Advance(TimeSpan.FromHours(3));
        PomodoroTimer reopened = new(_data, _clock);
        Assert.Equal(Phase.ShortBreak, reopened.Phase);
        Assert.Equal(1, reopened.FocusDone);
    }

    [Fact]
    public void WorkingPastMidnightIsNotInterrupted()
    {
        Finish();
        _timer.Skip();
        _timer.Pause();
        _clock.Advance(new TimeSpan(14, 25, 0)); // 23:50
        _timer.Start();
        Run(25);
        Assert.Equal(2, _timer.FocusDone);
        Assert.Equal(Phase.ShortBreak, _timer.Phase);
        Run(1);
        Assert.True(_timer.AwaitingStart);
        Assert.Equal(1, _timer.Today.Sessions);
    }

    [Fact]
    public void StartingOverClearsTheCountButNotTheDay()
    {
        Assert.False(_timer.CanStartOver); // already at the first session
        Finish();
        _timer.Start();
        Run(1);
        Assert.False(_timer.CanStartOver);
        _timer.Reset();
        Assert.True(_timer.CanStartOver);
        Assert.Equal(1, _timer.FocusDone);

        _timer.StartOver();
        Assert.Equal(Phase.Focus, _timer.Phase);
        Assert.False(_timer.IsRunning);
        Assert.Equal(0, _timer.FocusDone);
        Assert.False(_timer.CanStartOver);
        Assert.Equal(1, _timer.Today.Sessions);
    }

    [Fact]
    public void LengthChangeAppliesToUnstartedPhaseOnly()
    {
        _data.Settings.FocusMinutes = 50;
        Assert.Equal(TimeSpan.FromMinutes(50), _timer.Remaining);
        _timer.Start();
        _data.Settings.FocusMinutes = 10;
        Assert.Equal(TimeSpan.FromMinutes(50), _timer.Remaining);
        _timer.Reset();
        Assert.Equal(TimeSpan.FromMinutes(10), _timer.Remaining);
    }
}
