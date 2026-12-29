using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace Bromodoro;

/// <summary>
/// One seed chamber of the tomato. Either a switch, which glows when on, or an action such as
/// picking a length to dial.
/// </summary>
public sealed class Chamber : ToggleButton
{
    public static readonly DependencyProperty ShapeProperty = Register<Geometry?>(nameof(Shape), null);
    public static readonly DependencyProperty OffsetProperty = Register<Transform?>(nameof(Offset), null);
    public static readonly DependencyProperty GlyphProperty = Register(nameof(Glyph), "");
    public static readonly DependencyProperty NumberProperty = Register(nameof(Number), "");
    public static readonly DependencyProperty CaptionProperty = Register(nameof(Caption), "");
    public static readonly DependencyProperty StateProperty = Register(nameof(State), "");
    public static readonly DependencyProperty IsSelectedProperty = Register(nameof(IsSelected), false);

    public Geometry? Shape { get => (Geometry?)GetValue(ShapeProperty); set => SetValue(ShapeProperty, value); }

    /// <summary>Moves the content from the middle of the plate into this chamber.</summary>
    public Transform? Offset { get => (Transform?)GetValue(OffsetProperty); set => SetValue(OffsetProperty, value); }
    public string Glyph { get => (string)GetValue(GlyphProperty); set => SetValue(GlyphProperty, value); }
    public string Number { get => (string)GetValue(NumberProperty); set => SetValue(NumberProperty, value); }
    public string Caption { get => (string)GetValue(CaptionProperty); set => SetValue(CaptionProperty, value); }
    public string State { get => (string)GetValue(StateProperty); set => SetValue(StateProperty, value); }
    public bool IsSelected { get => (bool)GetValue(IsSelectedProperty); set => SetValue(IsSelectedProperty, value); }

    /// <summary>What it does, in full; shown in the middle of the plate and read by screen readers.</summary>
    public string Description
    {
        get => AutomationProperties.GetName(this);
        set => AutomationProperties.SetName(this, value);
    }

    public bool IsSwitch { get; init; }

    private static DependencyProperty Register<T>(string name, T initial) =>
        DependencyProperty.Register(name, typeof(T), typeof(Chamber), new PropertyMetadata(initial));

    protected override void OnToggle()
    {
        if (IsSwitch) base.OnToggle();
    }

    protected override AutomationPeer OnCreateAutomationPeer() =>
        IsSwitch ? base.OnCreateAutomationPeer() : new ActionPeer(this);

    private sealed class ActionPeer(Chamber owner) : ButtonBaseAutomationPeer(owner), IInvokeProvider
    {
        protected override string GetClassNameCore() => nameof(Chamber);
        protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Button;
        public override object GetPattern(PatternInterface pattern) =>
            pattern == PatternInterface.Invoke ? this : base.GetPattern(pattern);
        void IInvokeProvider.Invoke() => Dispatcher.BeginInvoke(((Chamber)Owner).OnClick);
    }
}
