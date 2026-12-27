using System.Text.Json;
using GameWheel.Core;
using Xunit;

namespace GameWheel.Tests;

public sealed class PreferencesTests : IDisposable
{
    private static Profile DragonAge => Configuration.ReadProfile(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "dragon-age.json")));
    private readonly DirectoryInfo folder = Directory.CreateTempSubdirectory("GameWheelTests-");
    private readonly Preferences original = new(ProfileChoice.Personal, OverlayMode.Standard, InputPreset.Original, "F9", "de");

    [Fact]
    public void DragonAgeUsesVerifiedBindings()
    {
        var json = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "dragon-age.json"));
        var profile = Configuration.ReadProfile(json);
        Assert.Equal(new[] { "Jump:F", "Dodge:Space", "Interact:E", "Map:M", "Inventory:I", "Pause:Esc" },
            profile.Commands.Select(t => $"{t.En}:{t.Key}"));
        Assert.Equal(27, (int)Keys.Translate("Esc"));
    }

    [Fact]
    public void SelectingDragonAgeAppliesDefaultsButReloadPreservesChanges()
    {
        var game = original.SelectProfile(ProfileChoice.DragonAge, DragonAge.Defaults);
        Assert.Equal(new Preferences(ProfileChoice.DragonAge, OverlayMode.Active, InputPreset.ScanCode, "F8", "de"), game);
        game.Save(folder.FullName);
        var changed = game with { Mode = OverlayMode.Screen, Hotkey = "F7", Preset = InputPreset.Extended, Language = "en" };
        changed.Save(folder.FullName);
        Assert.Equal(changed, Preferences.Read(folder.FullName));
    }

    [Fact]
    public void KeepsLegacyFilesAndCustomHotkey()
    {
        var legacy = Path.Combine(folder.FullName, "settings.json");
        File.WriteAllText(legacy, "existing");
        var game = (original with { Hotkey = "F6" }).SelectProfile(ProfileChoice.DragonAge, DragonAge.Defaults);
        game.Save(folder.FullName);
        Assert.Equal("F6", game.Hotkey);
        Assert.Equal("existing", File.ReadAllText(legacy));
        Assert.Equal("F8", original.SelectProfile(ProfileChoice.Skyrim).Hotkey);
    }

    [Theory]
    [InlineData("{}")]
    [InlineData("null")]
    [InlineData("""{"profile":"DragonAge","mode":"Active","preset":"Fast","hotkey":"F8","language":"en"}""")]
    [InlineData("""{"profile":"Personal","mode":99,"preset":"Original","hotkey":"F9","language":"de"}""")]
    public void InvalidDataCannotBecomeAnActivePreference(string json)
    {
        File.WriteAllText(Path.Combine(folder.FullName, "preferences.json"), json);
        Assert.Throws<JsonException>(() => Preferences.Read(folder.FullName));
    }

    public void Dispose() => folder.Delete(true);
}
