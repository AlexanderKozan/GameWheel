using System.Text.Json;
using System.Text.Json.Serialization;

namespace GameWheel.Core;

public enum InputPreset { Original, Compatible, ScanCode, Extended }
public enum InputMethod { VirtualKey, ScanCode }

public readonly record struct InputTiming(InputMethod Method, int RecoveryMs, int HoldMs)
{
    public static InputTiming For(InputPreset preset) => preset switch
    {
        InputPreset.Original => new(InputMethod.VirtualKey, 0, 0),
        InputPreset.Compatible => new(InputMethod.VirtualKey, 150, 80),
        InputPreset.ScanCode => new(InputMethod.ScanCode, 150, 80),
        InputPreset.Extended => new(InputMethod.ScanCode, 300, 150),
        _ => throw new ArgumentOutOfRangeException(nameof(preset))
    };
}

public sealed record Preferences(ProfileChoice Profile, OverlayMode Mode, InputPreset Preset,
    string Hotkey, string Language)
{
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,
        RespectNullableAnnotations = true,
        RespectRequiredConstructorParameters = true,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        Converters = { new JsonStringEnumConverter(allowIntegerValues: false) }
    };

    public Preferences SelectProfile(ProfileChoice choice, Compatibility? defaults = null)
    {
        var next = this with { Profile = choice };
        if (defaults != null)
            next = next with { Mode = defaults.Mode, Preset = defaults.Preset,
                Hotkey = Hotkey == "F9" ? defaults.Hotkey : Hotkey };
        if (choice == ProfileChoice.Skyrim && next.Hotkey == "F9")
            next = next with { Hotkey = "F8" };
        return next;
    }

    public static Preferences Read(string folder)
    {
        var value = ReadFile<Preferences>(folder, "preferences.json");
        if (!Enum.IsDefined(value.Profile) || !Enum.IsDefined(value.Mode) ||
            !Enum.IsDefined(value.Preset) || value.Language is not ("de" or "en"))
            throw new InvalidDataException("preferences");
        Keys.Activation(value.Hotkey);
        return value;
    }

    public void Save(string folder) => SaveFile(folder, "preferences.json", this);

    internal static void SaveFile<T>(string folder, string name, T value)
    {
        Directory.CreateDirectory(folder);
        var path = Path.Combine(folder, name);
        var temporary = Path.Combine(folder, Path.GetRandomFileName());
        try
        {
            File.WriteAllText(temporary, JsonSerializer.Serialize(value, Options));
            File.Move(temporary, path, overwrite: true);
        }
        finally
        {
            if (File.Exists(temporary)) File.Delete(temporary);
        }
    }

    internal static T ReadFile<T>(string folder, string name) where T : class =>
        JsonSerializer.Deserialize<T>(File.ReadAllText(Path.Combine(folder, name)), Options)
        ?? throw new JsonException();
}
