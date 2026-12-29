using System.Windows;
using System.Windows.Media;

namespace Bromodoro;

/// <summary>Sixty lights around the rim: time left, or the length being dialed in.</summary>
public sealed class RimLights : FrameworkElement
{
    private const int Lights = 60;

    public static readonly DependencyProperty ValueProperty = Register(nameof(Value), 1.0);
    public static readonly DependencyProperty DialingProperty = Register(nameof(Dialing), false);
    public static readonly DependencyProperty LitProperty = Register<Brush?>(nameof(Lit), null);
    public static readonly DependencyProperty UnlitProperty = Register<Brush?>(nameof(Unlit), null);

    /// <summary>Turns, 0 to 1; more than 1 while dialing a length over an hour.</summary>
    public double Value { get => (double)GetValue(ValueProperty); set => SetValue(ValueProperty, value); }

    /// <summary>Fills from twelve o'clock with a grip, instead of draining towards it.</summary>
    public bool Dialing { get => (bool)GetValue(DialingProperty); set => SetValue(DialingProperty, value); }
    public Brush? Lit { get => (Brush?)GetValue(LitProperty); set => SetValue(LitProperty, value); }
    public Brush? Unlit { get => (Brush?)GetValue(UnlitProperty); set => SetValue(UnlitProperty, value); }

    public double Radius { get; set; } = 213;

    private static DependencyProperty Register<T>(string name, T initial) =>
        DependencyProperty.Register(name, typeof(T), typeof(RimLights),
            new FrameworkPropertyMetadata(initial, FrameworkPropertyMetadataOptions.AffectsRender));

    protected override void OnRender(DrawingContext dc)
    {
        Point c = new(ActualWidth / 2, ActualHeight / 2);
        int fullTurns = Dialing ? Math.Max(0, (int)Math.Floor(Value - 0.0001)) : 0;
        int lit = (int)Math.Round((Value - fullTurns) * Lights);

        StreamGeometry on = new(), off = new();
        using (StreamGeometryContext gOn = on.Open())
        using (StreamGeometryContext gOff = off.Open())
        {
            // A small gap in degrees, whatever the size of the ring.
            double pad = 60 / Radius;
            for (int i = 0; i < Lights; i++)
            {
                bool isLit = Dialing ? i < lit : i >= Lights - lit;
                Shapes.AddArc(isLit ? gOn : gOff, c, Radius, i * 6 + pad, i * 6 + 6 - pad);
            }
        }

        // Hours already dialed stay half lit under the current turn.
        dc.DrawGeometry(null, new Pen(Unlit, 8), off);
        if (fullTurns > 0)
        {
            dc.PushOpacity(0.45);
            dc.DrawGeometry(null, new Pen(Lit, 8), off);
            dc.Pop();
        }

        dc.PushOpacity(0.28);
        dc.DrawGeometry(null, new Pen(Lit, 15), on);
        dc.Pop();
        dc.DrawGeometry(null, new Pen(Lit, 8), on);

        if (Dialing)
        {
            Point grip = Shapes.At(c, Radius, Value * 360);
            dc.PushOpacity(0.35);
            dc.DrawEllipse(Lit, null, grip, 16, 16);
            dc.Pop();
            dc.DrawEllipse(Brushes.White, null, grip, 10, 10);
            dc.DrawEllipse(Lit, null, grip, 4, 4);
        }
    }
}
