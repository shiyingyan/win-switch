using WinSwitch.Core.Windows;
using Xunit;

namespace WinSwitch.Core.Tests;

internal sealed class FakeWindow : IWindowInfo
{
    public IntPtr Hwnd { get; set; }
    public string Title { get; set; } = "App";
    public string ClassName { get; set; } = "";
    public int ProcessId { get; set; } = 1000;
    public string ProcessName { get; set; } = "app";
    public string? ProcessPath { get; set; } = @"C:\apps\app.exe";
    public bool IsVisible { get; set; } = true;
    public bool IsToolWindow { get; set; } = false;
    public bool IsAppWindow { get; set; } = false;
    public bool IsNoActivate { get; set; } = false;
    public bool IsCloaked { get; set; } = false;
    public bool IsOnCurrentDesktop { get; set; } = true;
    public bool HasOwner { get; set; } = false;
}

public class WindowFilterTests
{
    private const int OwnPid = 42;

    [Fact]
    public void Visible_titled_normal_window_is_switchable()
    {
        var w = new FakeWindow();
        Assert.True(WindowFilter.IsSwitchable(w, OwnPid));
    }

    [Theory]
    [InlineData(false, true, false, false, true, false)]   // invisible
    [InlineData(true, false, true, false, true, false)]    // cloaked
    [InlineData(true, true, false, true, true, false)]     // noactivate
    public void Excluded_states_are_not_switchable(bool visible, bool isTool, bool isCloaked, bool isNoActivate, bool onDesktop, bool _)
    {
        var w = new FakeWindow
        {
            IsVisible = visible,
            IsToolWindow = isTool,
            IsCloaked = isCloaked,
            IsNoActivate = isNoActivate,
            IsOnCurrentDesktop = onDesktop
        };
        Assert.False(WindowFilter.IsSwitchable(w, OwnPid));
    }

    [Fact]
    public void Toolwindow_is_hidden_unless_appwindow()
    {
        var tool = new FakeWindow { IsToolWindow = true };
        Assert.False(WindowFilter.IsSwitchable(tool, OwnPid));

        var toolWithApp = new FakeWindow { IsToolWindow = true, IsAppWindow = true };
        Assert.True(WindowFilter.IsSwitchable(toolWithApp, OwnPid));
    }

    [Fact]
    public void Empty_title_excluded_unless_appwindow()
    {
        var noTitle = new FakeWindow { Title = "" };
        Assert.False(WindowFilter.IsSwitchable(noTitle, OwnPid));

        var noTitleApp = new FakeWindow { Title = "", IsAppWindow = true };
        Assert.True(WindowFilter.IsSwitchable(noTitleApp, OwnPid));
    }

    [Fact]
    public void Off_desktop_window_excluded()
    {
        var w = new FakeWindow { IsOnCurrentDesktop = false };
        Assert.False(WindowFilter.IsSwitchable(w, OwnPid));
    }

    [Fact]
    public void Own_process_excluded()
    {
        var w = new FakeWindow { ProcessId = OwnPid };
        Assert.False(WindowFilter.IsSwitchable(w, OwnPid));
    }
}
