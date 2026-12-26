using System.Text.Json;
using System.Text.Json.Serialization;

namespace GameWheel.Core;

public record Settings(string Hotkey, string Language);
public record Tile(string Icon, string En, string De, string Key);
public record Profile(Tile[] Commands);

public static class Configuration
{
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        RespectNullableAnnotations = true,
        RespectRequiredConstructorParameters = true
    };

    public static Settings ReadSettings(string json)
    {
        var settings = JsonSerializer.Deserialize<Settings>(json, Options) ?? throw new JsonException();
        if (settings.Language is not ("en" or "de"))
            throw new InvalidDataException("language (en/de)");
        Keys.Activation(settings.Hotkey);
        return settings;
    }

    public static Profile ReadProfile(string json)
    {
        var profile = JsonSerializer.Deserialize<Profile>(json, Options) ?? throw new JsonException();
        if (profile.Commands.Length != 6)
            throw new InvalidDataException("commands (6)");
        foreach (var tile in profile.Commands)
        {
            if (tile is null || string.IsNullOrWhiteSpace(tile.Icon) ||
                string.IsNullOrWhiteSpace(tile.En) || string.IsNullOrWhiteSpace(tile.De))
                throw new InvalidDataException("icon / en / de");
            Keys.Translate(tile.Key);
        }
        return profile;
    }
}

public static class Keys
{
    public static ushort Activation(string key)
    {
        for (int number = 1; number <= 11; number++)
            if (key == $"F{number}")
                return (ushort)(0x70 + number - 1);
        throw new InvalidDataException("hotkey (F1–F11)");
    }

    public static ushort Translate(string key) => key switch
    {
        "Space" => 0x20,
        "Esc" => 0x1B,
        [>= 'A' and <= 'Z'] or [>= '0' and <= '9'] => key[0],
        _ => throw new InvalidDataException("key (A–Z / 0–9 / Space / Esc)")
    };
}
