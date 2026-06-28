using System.IO;
using FluentAssertions;
using WinSwitch.Core.Models;
using WinSwitch.Services;
using Xunit;

namespace WinSwitch.App.Tests;

public class SettingsServiceTests : IDisposable
{
    private readonly string _tempDir;

    public SettingsServiceTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), "WinSwitchTest_" + Guid.NewGuid().ToString("N")[..8]);
        Directory.CreateDirectory(_tempDir);
    }

    public void Dispose()
    {
        try { Directory.Delete(_tempDir, true); } catch { }
    }

    [Fact]
    public void Load_ReturnsDefaults_WhenFileDoesNotExist()
    {
        var svc = new SettingsService(_tempDir);
        var settings = svc.Load();
        settings.Should().NotBeNull();
        settings.InterceptAltTab.Should().BeTrue();
        settings.SameAppSwitcherEnabled.Should().BeTrue();
        settings.SwitcherMode.Should().Be(SwitcherMode.IconRow);
        settings.Language.Should().Be(AppLanguage.zhCN);
        settings.Theme.Should().Be(AppTheme.System);
    }

    [Fact]
    public void SaveLoad_RoundTripsCorrectly()
    {
        var svc = new SettingsService(_tempDir);
        var original = new AppSettings
        {
            InterceptAltTab = false,
            SameAppSwitcherEnabled = false,
            SwitcherMode = SwitcherMode.IconRowWithThumbnails,
            AutoStart = true,
            Language = AppLanguage.enUS,
            Theme = AppTheme.Dark
        };

        svc.Save(original);
        var loaded = svc.Load();

        loaded.InterceptAltTab.Should().BeFalse();
        loaded.SameAppSwitcherEnabled.Should().BeFalse();
        loaded.SwitcherMode.Should().Be(SwitcherMode.IconRowWithThumbnails);
        loaded.AutoStart.Should().BeTrue();
        loaded.Language.Should().Be(AppLanguage.enUS);
        loaded.Theme.Should().Be(AppTheme.Dark);
    }

    [Fact]
    public void Load_HandlesCorruptedJson_Gracefully()
    {
        File.WriteAllText(Path.Combine(_tempDir, "settings.json"), "{ this is not valid json }");
        var svc = new SettingsService(_tempDir);
        var settings = svc.Load();
        settings.Should().NotBeNull();
        settings.InterceptAltTab.Should().BeTrue();
    }
}

public class StringsTests
{
    [Fact]
    public void English_Strings_AreNonEmpty()
    {
        Strings.Current = AppLanguage.enUS;
        Strings.AppName.Should().NotBeNullOrEmpty();
        Strings.SettingsTitle.Should().NotBeNullOrEmpty();
        Strings.InterceptAltTab.Should().NotBeNullOrEmpty();
        Strings.HelpTitle.Should().NotBeNullOrEmpty();
    }

    [Fact]
    public void Chinese_Strings_AreNonEmpty()
    {
        Strings.Current = AppLanguage.zhCN;
        Strings.AppName.Should().NotBeNullOrEmpty();
        Strings.SettingsTitle.Should().NotBeNullOrEmpty();
        Strings.InterceptAltTab.Should().NotBeNullOrEmpty();
        Strings.HelpTitle.Should().NotBeNullOrEmpty();
    }

    [Fact]
    public void Get_ReturnsCorrectLanguage()
    {
        Strings.Current = AppLanguage.enUS;
        Strings.Get("hello", "nihao").Should().Be("hello");
        Strings.Current = AppLanguage.zhCN;
        Strings.Get("hello", "nihao").Should().Be("nihao");
    }
}

public class ThemeServiceTests
{
    [Fact]
    public void Resolve_System_ReturnsLightOrDark()
    {
        var svc = new ThemeService();
        var resolved = svc.Resolve(AppTheme.System);
        resolved.Should().BeOneOf(AppTheme.Light, AppTheme.Dark);
    }

    [Fact]
    public void Resolve_Light_ReturnsLight()
    {
        var svc = new ThemeService();
        svc.Resolve(AppTheme.Light).Should().Be(AppTheme.Light);
    }

    [Fact]
    public void Resolve_Dark_ReturnsDark()
    {
        var svc = new ThemeService();
        svc.Resolve(AppTheme.Dark).Should().Be(AppTheme.Dark);
    }

    [Fact]
    public void IsDark_System_MatchesResolve()
    {
        var svc = new ThemeService();
        svc.IsDark(AppTheme.System).Should().Be(svc.Resolve(AppTheme.System) == AppTheme.Dark);
    }
}
