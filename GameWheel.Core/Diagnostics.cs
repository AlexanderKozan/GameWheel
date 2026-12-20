namespace GameWheel.Core;

public enum OverlayMode { Standard, Active, Screen }
public enum ProfileChoice { Demonstration, Skyrim, Personal }

public enum PanelEvent
{
    Started, Stopped, SettingsInvalid, ProfileInvalid, Configuration,
    HotkeyRegistered, HotkeyUnavailable, HotkeyReceived, LauncherIgnored,
    PreviewRequested, TargetUnavailable, TestWindow, ExternalWindow,
    PanelCreated, PositionFailed, Positioned, Rendered, ActivationFailed,
    FocusLost, RestoreFailed, Restored, Cancelled, Selected, PreviewOnly,
    Closed, HeldKeyBlocked, TapSubmitted, TapRejected, PartialTap, ReleaseFailed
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

    public void Configuration(ProfileChoice profile, OverlayMode mode, string hotkey)
    {
        Keys.Activation(hotkey);
        Append($"{PanelEvent.Configuration} {profile} {mode} {hotkey}");
    }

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
