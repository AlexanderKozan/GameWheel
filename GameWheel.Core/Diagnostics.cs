namespace GameWheel.Core;

public enum OverlayMode { Standard, Active, Screen }
public enum ProfileChoice { Demonstration, Skyrim, Personal, DragonAge }

public enum PanelEvent
{
    Started, Stopped, SettingsInvalid, ProfileInvalid, Configuration,
    HotkeyRegistered, HotkeyUnavailable, HotkeyReceived, LauncherIgnored,
    PreviewRequested, TargetUnavailable, TestWindow, ExternalWindow,
    PanelCreated, PositionFailed, Positioned, Rendered, ActivationFailed,
    FocusLost, RestoreFailed, Restored, Cancelled, Selected, PreviewOnly,
    Closed, HeldKeyBlocked, TapSubmitted, TapRejected, PartialTap, ReleaseFailed,
    TargetVerified, ScanCodeUnavailable, KeyDown, KeyUp, CommandCancelled, WatchUnavailable
}

// Only structured application events can enter a report. No external text,
// window titles, paths, typed keys or contents of the input test window.
public sealed class Diagnostics
{
    private readonly Queue<string> entries = new();
    public bool Recording { get; private set; }
    public int Count => entries.Count;
    public const int Limit = 1000;

    public void Start()
    {
        Recording = true;
        Record(PanelEvent.Started);
    }

    public void Stop()
    {
        Record(PanelEvent.Stopped);
        Recording = false;
    }

    public void Configuration(ProfileChoice profile, OverlayMode mode, string hotkey,
        InputPreset preset = InputPreset.Original)
    {
        Keys.Activation(hotkey);
        var timing = InputTiming.For(preset);
        Append($"{PanelEvent.Configuration} {profile} {mode} {hotkey} {preset} " +
            $"{timing.Method} recovery={timing.RecoveryMs}ms hold={timing.HoldMs}ms");
    }

    public void Selected(Tile tile)
    {
        Keys.Translate(tile.Key);
        // Personal profiles can contain arbitrary text. Only report known labels.
        string name = tile.En switch
        {
            "Jump" or "Dodge" or "Interact" or "Map" or "Inventory" or "Pause" or
            "Crouch" or "Light" or "Favorites" or "Journal" or "Magic" => tile.En,
            _ => "Custom"
        };
        Append($"CommandSelected {name} key={tile.Key}");
    }

    public void Stroke(PanelEvent step, KeyStroke key, long elapsedMs) =>
        Append($"{step} vk={key.VirtualKey} scan={key.ScanCode} elapsed={elapsedMs}ms");

    public void Record(PanelEvent step, int? error = null) =>
        Append(error.HasValue ? $"{step} error={error}" : step.ToString());

    public void Bounds(int width, int height) => Append($"Bounds {width}x{height}");

    private void Append(string message)
    {
        if (!Recording) return;
        if (entries.Count == Limit) entries.Dequeue();
        entries.Enqueue($"{DateTime.Now:HH:mm:ss.fff}  {message}");
    }

    public string Report() => string.Join(Environment.NewLine, entries.ToArray());
}

public static class OverlayPolicy
{
    public static bool CanSubmit(bool preview, bool selection, bool ownedFocus, bool targetVerified) =>
        !preview && selection && ownedFocus && targetVerified;
}
