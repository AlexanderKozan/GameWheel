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

    public Preferences SelectProfile(ProfileChoice choice)
    {
        var next = this with { Profile = choice };
        if (choice == ProfileChoice.DragonAge)
            next = next with { Mode = OverlayMode.Active, Preset = InputPreset.Compatible };
        if (choice is ProfileChoice.DragonAge or ProfileChoice.Skyrim && Hotkey == "F9")
            next = next with { Hotkey = "F8" };
        return next;
    }

    public static Preferences Read(string folder)
    {
        var json = File.ReadAllText(Path.Combine(folder, "preferences.json"));
        var value = JsonSerializer.Deserialize<Preferences>(json, Options) ?? throw new JsonException();
        if (!Enum.IsDefined(value.Profile) || !Enum.IsDefined(value.Mode) ||
            !Enum.IsDefined(value.Preset) || value.Language is not ("de" or "en"))
            throw new InvalidDataException("preferences");
        Keys.Activation(value.Hotkey);
        return value;
    }

    public void Save(string folder)
    {
        Directory.CreateDirectory(folder);
        var path = Path.Combine(folder, "preferences.json");
        var temporary = Path.Combine(folder, Path.GetRandomFileName());
        try
        {
            File.WriteAllText(temporary, JsonSerializer.Serialize(this, Options));
            File.Move(temporary, path, overwrite: true);
        }
        finally
        {
            if (File.Exists(temporary)) File.Delete(temporary);
        }
    }
}
