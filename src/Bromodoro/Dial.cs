using System.Windows;

namespace Bromodoro;

/// <summary>
/// The math of turning the rim. Angles are in degrees clockwise from twelve o'clock, and one full
/// turn is an hour, or twelve sessions, so long lengths take more than one turn.
/// </summary>
public sealed class Dial(int unitsPerTurn, int minimum, int maximum)
{
    private double _exact;

    public int UnitsPerTurn => unitsPerTurn;
    public int Maximum => maximum;

    public int Value
    {
        get => (int)Math.Round(_exact);
        set => _exact = Math.Clamp(value, minimum, maximum);
    }

    /// <summary>Turns the short way round from the current value to the given angle.</summary>
    public void TurnTo(double angle)
    {
        double turn = Math.IEEERemainder(angle - _exact * 360 / unitsPerTurn, 360);
        // Clamping the running total means turning back takes effect at once after hitting an end.
        _exact = Math.Clamp(_exact + turn * unitsPerTurn / 360, minimum, maximum);
    }

    public static double AngleOf(Vector fromCenter) =>
        (Math.Atan2(fromCenter.X, -fromCenter.Y) * 180 / Math.PI + 360) % 360;
}
