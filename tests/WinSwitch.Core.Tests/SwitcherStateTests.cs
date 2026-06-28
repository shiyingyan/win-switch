using WinSwitch.Core.Switcher;
using FluentAssertions;
using Xunit;

namespace WinSwitch.Core.Tests;

public class SwitcherStateTests
{
    [Fact]
    public void Open_sets_initial_index_and_activates()
    {
        var s = new SwitcherState();
        s.Open(count: 5, initialIndex: 1);
        s.IsActive.Should().BeTrue();
        s.Count.Should().Be(5);
        s.SelectedIndex.Should().Be(1);
        s.TabCount.Should().Be(1);
    }

    [Fact]
    public void Move_forward_wraps_around()
    {
        var s = new SwitcherState();
        s.Open(3, 2);
        s.Move(SwitcherDirection.Forward); // 2 -> 0
        s.SelectedIndex.Should().Be(0);
        s.Move(SwitcherDirection.Forward); // 0 -> 1
        s.SelectedIndex.Should().Be(1);
    }

    [Fact]
    public void Move_backward_wraps_around()
    {
        var s = new SwitcherState();
        s.Open(3, 0);
        s.Move(SwitcherDirection.Backward); // 0 -> 2
        s.SelectedIndex.Should().Be(2);
    }

    [Fact]
    public void Close_returns_selected_index_and_deactivates()
    {
        var s = new SwitcherState();
        s.Open(4, 2);
        s.Move(SwitcherDirection.Forward); // -> 3
        var idx = s.Close();
        idx.Should().Be(3);
        s.IsActive.Should().BeFalse();
    }

    [Fact]
    public void Open_with_zero_count_does_not_activate()
    {
        var s = new SwitcherState();
        s.Open(0, 0);
        s.IsActive.Should().BeFalse();
        s.Close().Should().Be(-1);
    }

    [Fact]
    public void Move_when_inactive_does_nothing()
    {
        var s = new SwitcherState();
        s.Move(SwitcherDirection.Forward);
        s.SelectedIndex.Should().Be(0);
    }
}
