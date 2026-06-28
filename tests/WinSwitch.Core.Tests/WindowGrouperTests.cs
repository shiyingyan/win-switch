using WinSwitch.Core.Windows;
using Xunit;
using FluentAssertions;

namespace WinSwitch.Core.Tests;

public class WindowGrouperTests
{
    [Fact]
    public void Groups_windows_by_process_name()
    {
        var windows = new[]
        {
            new FakeWindow { Hwnd = (IntPtr)1, Title = "A", ProcessName = "code", ProcessId = 10 },
            new FakeWindow { Hwnd = (IntPtr)2, Title = "B", ProcessName = "code", ProcessId = 10 },
            new FakeWindow { Hwnd = (IntPtr)3, Title = "C", ProcessName = "explorer", ProcessId = 20 }
        };

        var apps = WindowGrouper.Group(windows);

        apps.Should().HaveCount(2);
        var code = apps.First(a => a.Key == "code");
        code.Windows.Should().HaveCount(2);
        code.DisplayName.Should().Be("Code");
        apps.First(a => a.Key == "explorer").Windows.Should().HaveCount(1);
    }

    [Fact]
    public void Preserves_first_seen_order()
    {
        var windows = new[]
        {
            new FakeWindow { ProcessName = "zeta" },
            new FakeWindow { ProcessName = "alpha" },
            new FakeWindow { ProcessName = "zeta" }
        };

        var apps = WindowGrouper.Group(windows);
        apps.Select(a => a.Key).Should().Equal(new[] { "zeta", "alpha" });
    }

    [Fact]
    public void Falls_back_to_pid_when_process_name_missing()
    {
        var windows = new[]
        {
            new FakeWindow { ProcessName = "", ProcessId = 555, Hwnd = (IntPtr)7 }
        };

        var apps = WindowGrouper.Group(windows);
        apps.Should().HaveCount(1);
        apps[0].Key.Should().Be("555");
    }
}
