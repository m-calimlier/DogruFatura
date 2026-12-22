using DogruFatura.Core.Services;

namespace DogruFatura.Tests;

public sealed class InstallationProfileTests
{
    [Fact]
    public void DistributionAndPersonalUseDifferentRoots()
    {
        var type = typeof(SchoolDataStore).Assembly.GetType("DogruFatura.Core.Services.RuntimeInstallationProfile");
        Assert.NotNull(type);
        var method = type.GetMethod("GetRoot")!;
        var desktop = Path.Combine(Path.GetTempPath(), "profile-desktop");
        var personal = (string)method.Invoke(null, new object[] { desktop, false })!;
        var distribution = (string)method.Invoke(null, new object[] { desktop, true })!;
        Assert.Equal(Path.Combine(desktop, "DoğruFatura"), personal);
        Assert.NotEqual(personal, distribution);
    }
}
