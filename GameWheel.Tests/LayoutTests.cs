using System.Text.Json;
using GameWheel.Core;
using Xunit;

namespace GameWheel.Tests;

public class LayoutTests
{
    private static string Json => File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "dragon-age.json"));
    private static Profile Game => Configuration.ReadProfile(Json);

    [Theory]
    [InlineData(CommandLayout.Grid)]
    [InlineData(CommandLayout.Wheel)]
    public void BothLayoutsExposeIdenticalBindings(CommandLayout layout)
    {
        var game = Game;
        var menu = new CommandMenu(game, new(layout), false);
        Assert.Equal(new[] { "F", "Space", "E", "M", "I", "Esc" }, menu.Entries().Select(item => item.Hint));
        for (int index = 0; index < 6; index++) Assert.Equal(game.Commands[index], menu.Select(index));
    }

    [Theory]
    [InlineData(CommandLayout.Grid)]
    [InlineData(CommandLayout.Wheel)]
    public void MarkedCommandRequiresConfirmationAndBackKeepsParent(CommandLayout layout)
    {
        var menu = new CommandMenu(Game, new(layout, Grouped: true, Confirm: Confirmation.Marked), true);
        Assert.Equal("Aktionen", menu.Entries()[1].Label);
        Assert.Null(menu.Select(1));
        Assert.Equal("E", menu.Select(0)!.Key);
        Assert.Null(menu.Select(1));
        Assert.Equal("Pause · Esc", menu.Entries()[0].Hint);
        Assert.Null(menu.Select(1));
        Assert.Equal("Benutzen", menu.Entries()[0].Label);
        Assert.Null(menu.Select(2));
        Assert.Equal(EntryKind.Group, menu.Entries()[1].Kind);
        Assert.Null(menu.Select(1));
        Assert.Null(menu.Select(1));
        Assert.Equal("Esc", menu.Select(0)!.Key);
    }

    [Fact]
    public void LegacyProfileFallsBackToDirectCommandsWithOptionalConfirmation()
    {
        var profile = new Profile(Game.Commands);
        var menu = new CommandMenu(profile, new(Grouped: true, Confirm: Confirmation.All), false);
        Assert.Null(menu.Select(3));
        Assert.Equal(EntryKind.Confirm, menu.Entries()[0].Kind);
        Assert.Equal("M", menu.Select(0)!.Key);
    }

    [Fact]
    public void SeventhActionIsAccessibleThroughGroups()
    {
        var game = Game;
        var profile = game with
        {
            Defaults = null,
            Commands = [..game.Commands, new("★", "Extra", "Extra", "X")],
            Categories = [..game.Categories!, new("★", "More", "Mehr", [7])]
        };
        var json = JsonSerializer.Serialize(profile, JsonSerializerOptions.Web);
        var parsed = Configuration.ReadProfile(json);
        Assert.Equal(6, new CommandMenu(parsed, new(), false).Entries().Length);
        var menu = new CommandMenu(parsed, new(Grouped: true), false);
        Assert.Null(menu.Select(3));
        Assert.Equal("X", menu.Select(0)!.Key);
    }

    [Theory]
    [InlineData("[1, 1]")]
    [InlineData("[2]")]
    [InlineData("[1, 7]")]
    [InlineData("[0, 2]")]
    [InlineData("[1, 2, 3, 4, 5, 6]")]
    [InlineData("[]")]
    public void InvalidGroupSlotsFailClosed(string slots) =>
        Assert.Throws<InvalidDataException>(() => Configuration.ReadProfile(Json.Replace("[1, 2]", slots)));

    [Fact]
    public void InvalidCompatibilityFailsClosed()
    {
        Assert.Throws<JsonException>(() => Configuration.ReadProfile(Json.Replace("ScanCode", "Turbo")));
        Assert.Throws<InvalidDataException>(() => Configuration.ReadProfile(Json.Replace("F8", "F20")));
    }

    [Theory]
    [InlineData(0, 600, 0, 1920, 0)]
    [InlineData(960, 600, 0, 1920, 660)]
    [InlineData(1919, 600, 0, 1920, 1320)]
    [InlineData(100, 600, -1920, 0, -600)]
    [InlineData(-9999, 600, -1920, 0, -1920)]
    [InlineData(200, 600, 0, 400, 0)]
    public void PlacementStaysWithinWorkArea(int center, int length, int min, int max, int expected) =>
        Assert.Equal(expected, PanelPosition.Origin(center, length, min, max));

    [Fact]
    public void LayoutPersistsIndependentlyOfGameSettings()
    {
        var temp = Directory.CreateTempSubdirectory("Layout-");
        try
        {
            var personal = new LayoutSettings(CommandLayout.Wheel, PanelPlacement.Pointer, Scale.Small,
                Scale.Large, Scale.Large, Scale.Small, OpacityLevel.Light, true, true, Confirmation.All);
            var prefs = new Preferences(ProfileChoice.Personal, OverlayMode.Active, InputPreset.Extended, "F5", "de");
            prefs.Save(temp.FullName);
            personal.Save(temp.FullName);
            Assert.Equal(personal, LayoutSettings.Read(temp.FullName));
            Assert.Equal(prefs, Preferences.Read(temp.FullName));
            File.WriteAllText(Path.Combine(temp.FullName, LayoutSettings.FileName), """{"layout":"Unknown"}""");
            Assert.Throws<JsonException>(() => LayoutSettings.Read(temp.FullName));
            Assert.Equal(prefs, Preferences.Read(temp.FullName));
        }
        finally { temp.Delete(true); }
    }
}
