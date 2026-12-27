using System.Text.Json;
using System.Text.Json.Serialization;

namespace GameWheel.Core;

public record Settings(string Hotkey, string Language);
public record Tile(string Icon, string En, string De, string Key, bool Confirm = false);
public record Compatibility(OverlayMode Mode, InputPreset Preset, string Hotkey);
public record Category(string Icon, string En, string De, int[] Slots);
public record Profile(Tile[] Commands, Compatibility? Defaults = null, Category[]? Categories = null);

public static class Configuration
{
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        RespectNullableAnnotations = true,
        RespectRequiredConstructorParameters = true,
        Converters = { new JsonStringEnumConverter(allowIntegerValues: false) }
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
        if (profile.Defaults is { } defaults)
        {
            Keys.Activation(defaults.Hotkey);
            if (!Enum.IsDefined(defaults.Mode) || !Enum.IsDefined(defaults.Preset))
                throw new InvalidDataException("mode / preset");
        }
        if (profile.Categories is { } groups)
        {
            // One-based slots keep each key binding in one place. Leave room for Back.
            if (groups.Length is < 2 or > 6 || profile.Commands.Length is < 6 or > 30)
                throw new InvalidDataException("categories (2–6) / commands (6–30)");
            var slots = new HashSet<int>();
            foreach (var group in groups)
            {
                if (group is null || string.IsNullOrWhiteSpace(group.Icon) ||
                    string.IsNullOrWhiteSpace(group.En) || string.IsNullOrWhiteSpace(group.De) ||
                    group.Slots.Length is < 1 or > 5 ||
                    group.Slots.Any(slot => slot < 1 || slot > profile.Commands.Length || !slots.Add(slot)))
                    throw new InvalidDataException("category / slots");
            }
            if (slots.Count != profile.Commands.Length) throw new InvalidDataException("missing slot");
        }
        else if (profile.Commands.Length != 6) throw new InvalidDataException("commands (6)");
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
