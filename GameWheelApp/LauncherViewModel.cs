using GameWheel.Core;

namespace GameWheelApp;

public sealed class LauncherViewModel(bool german)
{
    public string Text(string english, string deutsch) => german ? deutsch : english;
    public string ProfileLabel => Text("Profile", "Profil");
    public string ModeLabel => Text("Panel mode", "Anzeigemodus");
    public string KeyLabel => Text("Hotkey", "Taste");
    public string[] Profiles => [Text("Demonstration", "Demo"), "Skyrim", Text("Personal", "Persönlich")];
    public string[] Modes => ["Standard", Text("Active overlay", "Aktives Fenster"), Text("Screen-centered", "Bildschirmmitte")];
    public string OpenTest => Text("Open input test", "Eingabetest öffnen");
    public string Preview => Text("Test command panel", "Menü testen");
    public string Diagnostics => Text("Diagnostics", "Diagnose");
    public string Privacy => Text("Only GameWheel events are recorded. Reports stay on this PC.",
        "Nur GameWheel-Ereignisse werden erfasst. Berichte bleiben auf diesem PC.");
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
