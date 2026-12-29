using System.Windows;
using System.Windows.Media;

namespace Bromodoro;

/// <summary>
/// The sliced tomato everything sits on: shadow, stem, glossy skin and flesh, drawn around the
/// center of the element.
/// </summary>
public sealed class TomatoBody : FrameworkElement
{
    public static readonly DependencyProperty SkinProperty = Register(nameof(Skin));
    public static readonly DependencyProperty FleshProperty = Register(nameof(Flesh));
    public static readonly DependencyProperty FiberProperty = Register(nameof(Fiber));
    public static readonly DependencyProperty ChannelProperty = Register(nameof(Channel));

    public Brush? Skin { get => (Brush?)GetValue(SkinProperty); set => SetValue(SkinProperty, value); }
    public Brush? Flesh { get => (Brush?)GetValue(FleshProperty); set => SetValue(FleshProperty, value); }
    public Brush? Fiber { get => (Brush?)GetValue(FiberProperty); set => SetValue(FiberProperty, value); }

    /// <summary>The dark groove the rim lights sit in.</summary>
    public Brush? Channel { get => (Brush?)GetValue(ChannelProperty); set => SetValue(ChannelProperty, value); }

    public double Radius { get; set; } = 230;

    private static readonly Brush Shadow = MakeShadow();
    private static readonly Brush Stem = Frozen(new LinearGradientBrush(Color.FromRgb(0x7F, 0xD6, 0x6B), Color.FromRgb(0x23, 0x7A, 0x3B), 90));
    private static readonly Geometry Leaves = Geometry.Parse(
        "M0,12 C-12,2 -30,4 -46,14 C-38,-2 -24,-8 -12,-8 C-16,-16 -24,-20 -30,-22 C-18,-24 -8,-20 -3,-12 " +
        "C-3,-20 -4,-26 -9,-32 L1,-34 C4,-27 4,-20 4,-12 C9,-20 19,-24 30,-21 C23,-19 16,-15 12,-8 C25,-8 38,-2 46,14 C30,4 12,2 0,12 Z");

    private static DependencyProperty Register(string name) =>
        DependencyProperty.Register(name, typeof(Brush), typeof(TomatoBody),
            new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

    protected override void OnRender(DrawingContext dc)
    {
        Point c = new(ActualWidth / 2, ActualHeight / 2);
        double r = Radius;

        dc.DrawEllipse(Shadow, null, c + new Vector(0, 6), r * 1.1, r * 1.1);

        double leaf = 0.55 + r / 500;
        dc.PushTransform(new TranslateTransform(c.X, c.Y - r + 2));
        dc.PushTransform(new ScaleTransform(leaf, leaf));
        dc.DrawGeometry(Stem, null, Leaves);
        dc.Pop();
        dc.Pop();

        dc.DrawEllipse(Skin, null, c, r, r);
        // Light catching the wet skin, upper left.
        Pen gloss = new(new SolidColorBrush(Color.FromArgb(0x8C, 0xFF, 0xFF, 0xFF)), 2.5) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };
        dc.DrawGeometry(null, gloss, Shapes.Arc(c, r - 4, 292, 336));
        dc.DrawGeometry(null, gloss, Shapes.Arc(c, r - 4, 341, 344));

        dc.DrawEllipse(Channel, null, c, r - 7, r - 7);
        dc.DrawEllipse(Flesh, null, c, r - 27, r - 27);

        Pen fiber = new(Fiber, 1);
        for (int i = 0; i < 90; i++)
        {
            double length = i % 3 == 0 ? 0.5 : 0.82;
            dc.DrawLine(fiber, Shapes.At(c, (r - 27) * length, i * 4), Shapes.At(c, r - 28, i * 4));
        }
    }

    private static Brush MakeShadow() => Frozen(new RadialGradientBrush
    {
        GradientStops =
        {
            new GradientStop(Color.FromArgb(0x70, 0, 0, 0), 0.86),
            new GradientStop(Color.FromArgb(0x24, 0, 0, 0), 0.93),
            new GradientStop(Color.FromArgb(0, 0, 0, 0), 1),
        },
    });

    private static Brush Frozen(Brush brush)
    {
        brush.Freeze();
        return brush;
    }
}

/// <summary>Round geometry, with angles in degrees clockwise from twelve o'clock.</summary>
public static class Shapes
{
    public static Point At(Point center, double radius, double angle)
    {
        double a = angle * Math.PI / 180;
        return new Point(center.X + radius * Math.Sin(a), center.Y - radius * Math.Cos(a));
    }

    public static Geometry Arc(Point center, double radius, double from, double to)
    {
        StreamGeometry arc = new();
        using (StreamGeometryContext g = arc.Open()) AddArc(g, center, radius, from, to);
        arc.Freeze();
        return arc;
    }

    public static void AddArc(StreamGeometryContext g, Point center, double radius, double from, double to)
    {
        g.BeginFigure(At(center, radius, from), isFilled: false, isClosed: false);
        g.ArcTo(At(center, radius, to), new Size(radius, radius), 0, to - from > 180, SweepDirection.Clockwise, true, false);
    }

    /// <summary>A slice of a ring with straight, evenly spaced sides and rounded corners.</summary>
    public static Geometry Chamber(Point center, double inner, double outer, double middle, double sweep, double gap, double corner)
    {
        // Built smaller by the corner radius, then grown back with a round pen.
        double i = inner + corner, o = outer - corner, side = gap / 2 + corner;
        double innerHalf = sweep / 2 - Math.Asin(side / i) * 180 / Math.PI;
        double outerHalf = sweep / 2 - Math.Asin(side / o) * 180 / Math.PI;
        StreamGeometry core = new();
        using (StreamGeometryContext g = core.Open())
        {
            g.BeginFigure(At(center, i, middle - innerHalf), isFilled: true, isClosed: true);
            g.LineTo(At(center, o, middle - outerHalf), true, false);
            g.ArcTo(At(center, o, middle + outerHalf), new Size(o, o), 0, false, SweepDirection.Clockwise, true, false);
            g.LineTo(At(center, i, middle + innerHalf), true, false);
            g.ArcTo(At(center, i, middle - innerHalf), new Size(i, i), 0, false, SweepDirection.Counterclockwise, true, false);
        }
        Pen round = new(Brushes.Black, corner * 2) { LineJoin = PenLineJoin.Round };
        Geometry grown = Geometry.Combine(core, core.GetWidenedPathGeometry(round, 0.05, ToleranceType.Absolute),
            GeometryCombineMode.Union, null, 0.05, ToleranceType.Absolute);
        grown.Freeze();
        return grown;
    }
}
