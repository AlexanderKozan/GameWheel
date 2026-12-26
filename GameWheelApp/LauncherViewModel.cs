using GameWheel.Core;

namespace GameWheelApp;

public sealed class LauncherViewModel(bool german)
{
    public string Text(string english, string deutsch) => german ? deutsch : english;
    public string ProfileLabel => Text("Profile", "Profil");
    public string ModeLabel => Text("Panel mode", "Anzeigemodus");
    public string KeyLabel => Text("Hotkey", "Taste");
    public string[] Profiles => [Text("Demonstration", "Demo"), "Skyrim", Text("Personal", "Persönlich"), "Dragon Age: The Veilguard"];
    public string PresetLabel => Text("Input preset", "Eingabeprofil");
    public string[] Presets => ["Original", Text("Compatible", "Kompatibel"), Text("Scan code", "Scancode"), Text("Extended", "Verlängert")];
    public string TimingHint(InputPreset preset)
    {
        var timing = InputTiming.For(preset);
        var method = timing.Method == InputMethod.ScanCode ? Text("Scan code", "Scancode") : Text("Virtual key", "Virtuelle Taste");
        if (preset == InputPreset.Original) return method + Text(" · immediate tap", " · sofortiger Tastendruck");
        return method + Text($" · wait {timing.RecoveryMs} ms · hold {timing.HoldMs} ms",
            $" · {timing.RecoveryMs} ms warten · {timing.HoldMs} ms halten");
    }
    public string[] Modes => ["Standard", Text("Active overlay", "Aktives Fenster"), Text("Screen-centered", "Bildschirmmitte")];
    public string OpenTest => Text("Open input test", "Eingabetest öffnen");
    public string Preview => Text("Test command panel", "Menü testen");
    public string Diagnostics => Text("Diagnostics", "Diagnose");
    public string Privacy => Text("Records GameWheel commands and timing locally. No typed text.",
        "Speichert GameWheel-Befehle und Zeiten lokal. Keine getippten Texte.");
    public string Save => Text("Save diagnostic report", "Bericht speichern");
    public string ModeHint(OverlayMode mode) => mode switch
    {
        OverlayMode.Active => Text("The panel takes focus and returns it before sending input.",
            "Das Menü übernimmt den Fokus und gibt ihn vor der Eingabe zurück."),
        OverlayMode.Screen => Text("Centers on the target monitor. The game keeps focus.",
            "Das Menü erscheint in der Bildschirmmitte. Das Spiel behält den Fokus."),
        _ => Text("Centers over the target window. The game keeps focus.",
            "Das Menü erscheint über dem Zielfenster. Das Spiel behält den Fokus.")
    };
}
