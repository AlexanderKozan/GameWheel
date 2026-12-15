using GameWheel.Core;
using Xunit;

namespace GameWheel.Tests;

public sealed class PersonalFilesTests : IDisposable
{
    private readonly DirectoryInfo root = Directory.CreateTempSubdirectory("GameWheelTests-");

    [Fact]
    public void UpdatesPreservePersonalSettingsAndSeedMissingProfile()
    {
        string folder = Path.Combine(root.FullName, "user");
        string Read(string name) => PersonalFiles.Read(root.FullName, folder, name);
        File.WriteAllText(Path.Combine(root.FullName, "settings.json"), "original");
        Assert.Equal("original", Read("settings.json"));
        File.WriteAllText(Path.Combine(folder, "settings.json"), "custom");
        File.WriteAllText(Path.Combine(root.FullName, "settings.json"), "new default");
        File.WriteAllText(Path.Combine(root.FullName, "demo.json"), "demo");
        Assert.Equal("demo", Read("demo.json"));
        Assert.Equal("custom", Read("settings.json"));
    }

    [Fact]
    public void InvalidPersonalFileIsPreservedForRepair()
    {
        string folder = root.CreateSubdirectory("user").FullName;
        File.WriteAllText(Path.Combine(folder, "settings.json"), "{");
        Assert.Equal("{", PersonalFiles.Read(root.FullName, folder, "settings.json"));
    }

    public void Dispose() => root.Delete(recursive: true);
}
