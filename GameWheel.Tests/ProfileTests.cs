using System.Text.Json;
using GameWheel.Core;
using Xunit;

namespace GameWheel.Tests;

public class ProfileTests
{
    private static string Demo => File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "demo.json"));

    [Fact]
    public void LoadsShippedDemo()
    {
        var tiles = Configuration.ReadProfile(Demo).Commands;
        Assert.Equal(6, tiles.Length);
        Assert.Equal(new Tile("↑", "Jump", "Springen", "Space"), tiles[0]);
        Assert.Equal("F", tiles[5].Key);
    }

    [Theory]
    [InlineData("{")]
    [InlineData("null")]
    [InlineData("{}")]
    [InlineData("{\"commands\":null}")]
    [InlineData("{\"commands\":[],\"hotkey\":\"F9\"}")]
    public void RejectsInvalidSchema(string json) =>
        Assert.Throws<JsonException>(() => Configuration.ReadProfile(json));

    [Theory]
    [InlineData(5)]
    [InlineData(7)]
    public void RequiresSixTiles(int count)
    {
        var commands = Enumerable.Repeat(Configuration.ReadProfile(Demo).Commands[0], count);
        Assert.Throws<InvalidDataException>(() =>
            Configuration.ReadProfile(JsonSerializer.Serialize(new { commands }, JsonSerializerOptions.Web)));
    }

    [Theory]
    [InlineData("Springen", " ")]
    [InlineData("Jump", "")]
    [InlineData("↑", " ")]
    [InlineData("Space", "Ctrl+S")]
    [InlineData("Space", "F9")]
    public void RejectsInvalidTile(string value, string replacement) =>
        Assert.Throws<InvalidDataException>(() => Configuration.ReadProfile(Demo.Replace(value, replacement)));

    [Theory]
    [InlineData("Space", 32)]
    [InlineData("E", 69)]
    [InlineData("0", 48)]
    [InlineData("Z", 90)]
    public void TranslatesKey(string key, int expected) => Assert.Equal(expected, (int)Keys.Translate(key));

    [Fact]
    public void LoadsIndependentPreferences()
    {
        var settings = Configuration.ReadSettings("""{"hotkey":"F9","language":"de"}""");
        Assert.Equal(0x78, (int)Keys.Activation(settings.Hotkey));
        Assert.Equal("de", settings.Language);
    }

    [Theory]
    [InlineData("F12", "en")]
    [InlineData("F9", "fr")]
    [InlineData("A", "de")]
    public void RejectsInvalidSettings(string hotkey, string language) =>
        Assert.Throws<InvalidDataException>(() =>
            Configuration.ReadSettings(JsonSerializer.Serialize(new { hotkey, language })));
}
