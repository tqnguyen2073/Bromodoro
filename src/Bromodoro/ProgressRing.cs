using System.Windows;
using System.Windows.Media;

namespace Bromodoro;

/// <summary>A ring that empties clockwise as time runs out.</summary>
public sealed class ProgressRing : FrameworkElement
{
    public static readonly DependencyProperty ValueProperty = Register(nameof(Value), 1.0);
    public static readonly DependencyProperty ThicknessProperty = Register(nameof(Thickness), 2.5);
    public static readonly DependencyProperty FillProperty = Register<Brush?>(nameof(Fill), null);
    public static readonly DependencyProperty TrackProperty = Register<Brush?>(nameof(Track), null);

    /// <summary>Fraction of time left, 0 to 1.</summary>
    public double Value { get => (double)GetValue(ValueProperty); set => SetValue(ValueProperty, value); }
    public double Thickness { get => (double)GetValue(ThicknessProperty); set => SetValue(ThicknessProperty, value); }
    public Brush? Fill { get => (Brush?)GetValue(FillProperty); set => SetValue(FillProperty, value); }
    public Brush? Track { get => (Brush?)GetValue(TrackProperty); set => SetValue(TrackProperty, value); }

    private static DependencyProperty Register<T>(string name, T initial) =>
        DependencyProperty.Register(name, typeof(T), typeof(ProgressRing),
            new FrameworkPropertyMetadata(initial, FrameworkPropertyMetadataOptions.AffectsRender));

    protected override void OnRender(DrawingContext dc)
    {
        Point center = new(ActualWidth / 2, ActualHeight / 2);
        double radius = Math.Min(center.X, center.Y) - Thickness / 2;
        if (radius <= 0) return;

        dc.DrawEllipse(null, new Pen(Track, Thickness), center, radius, radius);

        double value = Math.Clamp(Value, 0, 1);
        Pen pen = new(Fill, Thickness) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };
        if (value > 0.999)
        {
            dc.DrawEllipse(null, pen, center, radius, radius);
        }
        else if (value > 0)
        {
            // What is left always ends at twelve o'clock.
            double angle = 2 * Math.PI * (1 - value);
            Point from = new(center.X + radius * Math.Sin(angle), center.Y - radius * Math.Cos(angle));
            Point to = new(center.X, center.Y - radius);
            StreamGeometry arc = new();
            using (StreamGeometryContext g = arc.Open())
            {
                g.BeginFigure(from, isFilled: false, isClosed: false);
                g.ArcTo(to, new Size(radius, radius), 0, value > 0.5, SweepDirection.Clockwise, true, false);
            }
            dc.DrawGeometry(null, pen, arc);
        }
    }
}
