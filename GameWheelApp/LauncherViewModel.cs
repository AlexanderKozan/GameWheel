using GameWheel.Core;

namespace GameWheelApp;

public sealed class LauncherViewModel(bool german)
{
    public string Text(string english, string deutsch) => german ? deutsch : english;
    public string ProfileLabel => Text("Profile", "Profil");
    public string ModeLabel => Text("Panel mode", "Anzeigemodus");
    public string KeyLabel => Text("Hotkey", "Taste");
    public string Grid => Text("Grid", "Raster");
    public string Wheel => Text("Wheel", "Rad");
    public string Appearance => Text("Accessibility", "Bedienhilfen");
    public string Position => Text("Panel position", "Menüposition");
    public string PanelSize => Text("Panel size", "Menügröße");
    public string IconSize => Text("Icon size", "Symbolgröße");
    public string TextSize => Text("Label size", "Schriftgröße");
    public string Contrast => Text("High contrast", "Hoher Kontrast");
    public string Grouped => Text("Group commands", "Befehle gruppieren");
    public string Background => Text("Background opacity", "Deckkraft");
    public string[] Opacities => ["100 %", "85 %", "70 %"];
    public string Reach => Text("Wheel reach", "Weg zum Rad");
    public string Confirm => Text("Confirm before sending", "Vor dem Senden bestätigen");
    public string[] Confirmations => [Text("Off", "Aus"), Text("Marked commands", "Markierte Befehle"), Text("All commands", "Alle Befehle")];
    public string[] Positions => [Text("Use panel mode", "Wie Anzeigemodus"), Text("Screen center", "Bildschirmmitte"), Text("At pointer", "Am Mauszeiger")];
    public string[] Sizes => [Text("Small", "Klein"), "Normal", Text("Large", "Groß")];
    public string[] Distances => [Text("Short", "Kurz"), "Normal", Text("Long", "Lang")];
    public string OptionsHint => Text("Short reach brings sectors closer to the center. High contrast uses solid colors. Grouping requires profile categories.",
        "Kurzer Weg bringt die Segmente näher zur Mitte. Hoher Kontrast nutzt volle Deckkraft. Gruppierung erfordert Kategorien im Profil.");
    public string Apply => Text("Apply", "Übernehmen");
    public string Cancel => Text("Cancel", "Abbrechen");
    public string Reset => Text("Reset options", "Zurücksetzen");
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
        OverlayMode.Screen => Text("The game keeps focus. Default position is the screen center.",
            "Das Spiel behält den Fokus. Standardposition ist die Bildschirmmitte."),
        _ => Text("The game keeps focus. Default position is the window center.",
            "Das Spiel behält den Fokus. Standardposition ist die Fenstermitte.")
    };
}
