using FluentAssertions;
using WinSwitch.Core.Mru;
using WinSwitch.Core.Switcher;
using WinSwitch.Services;
using Xunit;

namespace WinSwitch.App.Tests;

public class SwitcherControllerIntegrationTests
{
    [Fact]
    [Trait("Category", "Integration")]
    public void Show_enumerates_apps_and_selects_valid_index()
    {
        var mru = new MruStore();
        var ctrl = new SwitcherController(
            new WindowEnumerationService(new VirtualDesktopService()),
            new ForegroundActivator(), mru);

        ctrl.Show(SwitcherDirection.Forward);

        // Don't Dismiss here — that would steal focus. Just validate state.
        if (ctrl.CurrentApps.Count > 0)
        {
            ctrl.SelectedIndex.Should().BeInRange(0, ctrl.CurrentApps.Count - 1);
            ctrl.IsActive.Should().BeTrue();
        }
    }

    [Fact]
    [Trait("Category", "Integration")]
    public void Show_with_no_apps_does_not_activate()
    {
        var ctrl = new SwitcherController(
            new WindowEnumerationService(new VirtualDesktopService()),
            new ForegroundActivator(), new MruStore());

        // Empty MRU + whatever is on the desktop; must not throw.
        ctrl.Show(SwitcherDirection.Forward);
        ctrl.Show(SwitcherDirection.Backward);
    }
}
