using Halo.Core;

namespace Halo.Tests;

public class AppPathsTests
{
    [Fact]
    public void Root_EndsWithHalo()
    {
        Assert.EndsWith("Halo", AppPaths.Root);
    }

    [Fact]
    public void GetFilePath_CombinesWithRoot()
    {
        string path = AppPaths.GetFilePath("settings.json");

        Assert.Equal(Path.Combine(AppPaths.Root, "settings.json"), path);
    }
}
