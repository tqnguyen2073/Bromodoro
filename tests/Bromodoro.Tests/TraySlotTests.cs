using Xunit;

namespace Bromodoro.Tests;

public class TraySlotTests
{
    private static Taskbar.Rect Icon(int left) => new() { Left = left, Top = 1032, Right = left + 32, Bottom = 1080 };

    [Fact]
    public void AdjacentIconsMakeOneRoomInAnyOrder()
    {
        Taskbar.Rect? room = TraySlot.Span([Icon(1506), Icon(1442), Icon(1474)]);
        Assert.Equal(1442, room?.Left);
        Assert.Equal(1538, room?.Right);
    }

    [Fact]
    public void IconsInTheOverflowMenuDoNotCount() => Assert.Null(TraySlot.Span([Icon(1538), Icon(1538), Icon(1538)]));

    [Fact]
    public void IconsWithSomethingBetweenThemDoNotCount() => Assert.Null(TraySlot.Span([Icon(1400), Icon(1432), Icon(1496)]));
}
