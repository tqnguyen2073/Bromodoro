using System.Windows;
using Xunit;

namespace Bromodoro.Tests;

public class DialTests
{
    private static Dial Minutes(int value) => new(60, 1, 180) { Value = value };

    [Theory]
    [InlineData(0, -1, 0)]
    [InlineData(1, 0, 90)]
    [InlineData(0, 1, 180)]
    [InlineData(-1, 0, 270)]
    public void AnglesRunClockwiseFromTwelve(double x, double y, double expected) =>
        Assert.Equal(expected, Dial.AngleOf(new Vector(x, y)), 6);

    [Fact]
    public void OneTurnIsAnHour()
    {
        Dial dial = Minutes(25);
        dial.TurnTo(240);
        Assert.Equal(40, dial.Value);
    }

    [Fact]
    public void TurningPastTwelveGoesIntoTheNextHour()
    {
        Dial dial = Minutes(55);
        dial.TurnTo(60);
        Assert.Equal(70, dial.Value);
        dial.TurnTo(330);
        Assert.Equal(55, dial.Value);
    }

    [Fact]
    public void StopsAtTheEndsAndTurnsBackAtOnce()
    {
        Dial dial = Minutes(5);
        dial.TurnTo(300);
        Assert.Equal(1, dial.Value);
        dial.TurnTo(60);
        Assert.Equal(10, dial.Value);
    }
}
