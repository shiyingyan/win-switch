using WinSwitch.Core.Models;
using Xunit;

namespace WinSwitch.Core.Tests;

public class SmokeTest
{
    [Fact]
    public void AppSettings_Defaults_AreValid()
    {
        var s = new AppSettings();
        Assert.True(s.InterceptAltTab);
        Assert.Equal(AppTheme.System, s.Theme);
    }
}
