using System.Windows;
using System.Windows.Media;

namespace Bromodoro;

/// <summary>One seed per focus session until the long break; finished ones are gold.</summary>
public sealed class SeedRing : FrameworkElement
{
    public static readonly DependencyProperty CountProperty = Register(nameof(Count), 4);
    public static readonly DependencyProperty DoneProperty = Register(nameof(Done), 0);

    public int Count { get => (int)GetValue(CountProperty); set => SetValue(CountProperty, value); }
    public int Done { get => (int)GetValue(DoneProperty); set => SetValue(DoneProperty, value); }
    public double Radius { get; set; } = 98;

    private static readonly Geometry Seed = Geometry.Parse("M0,-6.5 C3.2,-2.5 4.2,0 4.2,2.2 A4.2,4.2 0 0 1 -4.2,2.2 C-4.2,0 -3.2,-2.5 0,-6.5 Z");

    private static DependencyProperty Register(string name, int initial) =>
        DependencyProperty.Register(name, typeof(int), typeof(SeedRing),
            new FrameworkPropertyMetadata(initial, FrameworkPropertyMetadataOptions.AffectsRender));

    protected override void OnRender(DrawingContext dc)
    {
        Point c = new(ActualWidth / 2, ActualHeight / 2);
        Brush gold = (Brush)FindResource("Jelly"), empty = (Brush)FindResource("SeedEmpty");
        const double spacing = 14;
        for (int i = 0; i < Count; i++)
        {
            // Centered over the top of the core, tips pointing in like real seeds.
            double angle = (i - (Count - 1) / 2.0) * spacing;
            Point at = Shapes.At(c, Radius, angle);
            dc.PushTransform(new TranslateTransform(at.X, at.Y));
            dc.PushTransform(new RotateTransform(angle + 180));
            dc.DrawGeometry(i < Done ? gold : empty, null, Seed);
            dc.Pop();
            dc.Pop();
        }
    }
}
