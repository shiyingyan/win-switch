using WinSwitch.Services;
using Xunit;

namespace WinSwitch.App.Tests;

public class WindowEnumerationIntegrationTests
{
    [Fact]
    [Trait("Category", "Integration")]
    public void EnumerateApps_produces_valid_groups_with_invariants()
    {
        var svc = new WindowEnumerationService(new VirtualDesktopService());
        var apps = svc.EnumerateApps();

        Assert.NotNull(apps);
        Assert.All(apps, a => Assert.NotEmpty(a.Windows));

        int ownPid = Environment.ProcessId;
        foreach (var a in apps)
        {
            Assert.False(string.IsNullOrWhiteSpace(a.Key));
            foreach (var w in a.Windows)
            {
                Assert.False(string.IsNullOrWhiteSpace(w.Title), "no empty titles");
                Assert.NotEqual(ownPid, w.ProcessId); // never list our own process
            }
        }
    }

    [Fact]
    [Trait("Category", "Integration")]
    public void IconExtractor_returns_icon_for_known_executable()
    {
        var icons = new IconExtractor();
        var src = icons.GetIcon(System.IO.Path.Combine(Environment.SystemDirectory, "notepad.exe"));
        Assert.NotNull(src);
    }
}
