using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Windows;
using System.Windows.Interop;
using GameWheel.Core;
using GameWheel.Windows;
using Microsoft.Win32;

namespace GameWheelApp;

public partial class MainWindow : Window
{
    private readonly Diagnostics log = new();
    private readonly InputController input;
    private readonly string folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "GameWheel");
    private LauncherViewModel labels = new(false);
    private LayoutSettings layout = new();
    private Profile? profile;
    private PanelWindow? panel;
    private TestWindow? test;
    private bool german, updating = true, saving, invalidSettings;
    private nint handle;
    private HwndSource? source;
    private string? registered;
    private int registrationError;

    private OverlayMode Mode => (OverlayMode)Modes.SelectedIndex;
    private ProfileChoice Choice => (ProfileChoice)Profiles.SelectedIndex;
    private InputPreset Preset => (InputPreset)Presets.SelectedIndex;
    private string Hotkey => (string)Hotkeys.SelectedItem;
    private Preferences Selection => new(Choice, Mode, Preset, Hotkey, german ? "de" : "en");
    private string T(string en, string de) => labels.Text(en, de);

    public MainWindow()
    {
        input = new(log, Completed);
        InitializeComponent();
        var version = typeof(MainWindow).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()!.InformationalVersion;
        Title = $"GameWheel v{version.Split('+')[0]}";
        Application.Current.ShutdownMode = ShutdownMode.OnMainWindowClose;
        Application.Current.Exit += (_, _) => input.Dispose();
    }

    private static bool FileError(Exception e) =>
        e is IOException or UnauthorizedAccessException or InvalidDataException or JsonException;

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        handle = new WindowInteropHelper(this).Handle;
        source = HwndSource.FromHwnd(handle);
        source.AddHook(HandleMessage);
        var preferences = LoadPreferences();
        german = preferences.Language == "de";
        Hotkeys.ItemsSource = Enumerable.Range(1, 11).Select(i => $"F{i}").ToArray();
        Hotkeys.SelectedItem = preferences.Hotkey;
        SetLanguage(preferences, false);
        if (File.Exists(Path.Combine(folder, LayoutSettings.FileName)))
        {
            try { layout = LayoutSettings.Read(folder); }
            catch (Exception error) when (FileError(error))
            {
                Warn(T("Layout unreadable. Using Grid.", "Layout nicht lesbar. Raster aktiv."));
            }
        }
        updating = true;
        (layout.Layout == CommandLayout.Grid ? GridLayout : WheelLayout).IsChecked = true;
        updating = false;
    }

    private Preferences LoadPreferences()
    {
        if (File.Exists(Path.Combine(folder, "preferences.json")))
        {
            try { return Preferences.Read(folder); }
            catch (Exception error) when (FileError(error))
            {
                Warn(T("Preferences unreadable. Using previous defaults.", "Einstellungen nicht lesbar. Bisherige Vorgaben aktiv."));
            }
        }
        // Older versions share the two legacy files. Leave both untouched.
        string key = "F9";
        var choice = ProfileChoice.Demonstration;
        try
        {
            var settings = Configuration.ReadSettings(PersonalFiles.Read(AppContext.BaseDirectory, folder, "settings.json"));
            german = settings.Language == "de";
            key = settings.Hotkey;
        }
        catch (Exception error) when (FileError(error)) { invalidSettings = true; }

        try
        {
            var personal = ReadProfile(ProfileChoice.Personal);
            if (!personal.Commands.SequenceEqual(ReadProfile(ProfileChoice.Demonstration).Commands))
                choice = ProfileChoice.Personal;
        }
        catch (Exception error) when (FileError(error)) { choice = ProfileChoice.Personal; }

        return new(choice, OverlayMode.Standard, InputPreset.Original, key, german ? "de" : "en");
    }

    private Profile ReadProfile(ProfileChoice choice) => Configuration.ReadProfile(choice switch
    {
        ProfileChoice.Personal => PersonalFiles.Read(AppContext.BaseDirectory, folder, "demo.json"),
        ProfileChoice.Skyrim => File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "skyrim.json")),
        ProfileChoice.DragonAge => File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "dragon-age.json")),
        _ => File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "demo.json"))
    });

    private void SetLanguage(Preferences preferences, bool persist)
    {
        updating = true;
        DataContext = labels = new(german);
        LanguageButton.Content = german ? "English" : "Deutsch";
        // WPF may defer inherited bindings during SourceInitialized. Populate
        // all three lists before reading their selected indices in Configure.
        Profiles.ItemsSource = labels.Profiles;
        Modes.ItemsSource = labels.Modes;
        Presets.ItemsSource = labels.Presets;
        Profiles.SelectedIndex = (int)preferences.Profile;
        Modes.SelectedIndex = (int)preferences.Mode;
        Presets.SelectedIndex = (int)preferences.Preset;
        updating = false;
        Configure(persist);
    }

    private void SwitchLanguage(object sender, RoutedEventArgs e)
    {
        german = !german;
        test?.Close();
        SetLanguage(Selection, true);
    }

    private void Changed(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
    {
        if (updating || Profiles.SelectedIndex < 0 || Modes.SelectedIndex < 0 ||
            Presets.SelectedIndex < 0 || Hotkeys.SelectedIndex < 0) return;
        if (sender == Hotkeys) invalidSettings = false;
        Configure(true, sender == Profiles);
    }

    private void Warn(string message)
    {
        SettingsWarning.Text = message;
        SettingsWarning.Visibility = Visibility.Visible;
    }

    private void Configure(bool persist, bool applyDefaults = false)
    {
        input.Cancel();
        panel?.Cancel();
        try { profile = ReadProfile(Choice); }
        catch (Exception error) when (FileError(error)) { profile = null; }
        if (applyDefaults)
        {
            var defaults = Selection.SelectProfile(Choice, profile?.Defaults);
            updating = true;
            Modes.SelectedIndex = (int)defaults.Mode;
            Presets.SelectedIndex = (int)defaults.Preset;
            Hotkeys.SelectedItem = defaults.Hotkey;
            updating = false;
        }
        if (Choice == ProfileChoice.Skyrim && Hotkey == "F9")
        {
            updating = true;
            Hotkeys.SelectedItem = "F8";
            updating = false;
        }
        Preview.IsEnabled = profile != null;
        Hint.Text = labels.ModeHint(Mode);
        Timing.Text = labels.TimingHint(Preset);
        if (registered != null && (registered != Hotkey || profile == null))
        {
            Desktop.Unregister(handle);
            registered = null;
        }
        if (registered == null && profile != null && !invalidSettings)
        {
            if (Desktop.Register(handle, Keys.Activation(Hotkey))) registered = Hotkey;
            else registrationError = Marshal.GetLastPInvokeError();
        }
        RecordConfiguration();
        ShowStatus();
        UpdateDiagnostics();
        if (persist && registered != null)
        {
            try
            {
                Selection.Save(folder);
                SettingsWarning.Visibility = Visibility.Collapsed;
            }
            catch (Exception error) when (FileError(error))
            {
                Warn(T("Changes apply only to this session. Saving failed.",
                    "Speichern fehlgeschlagen. Änderungen gelten nur für diese Sitzung."));
            }
        }
    }

    private void RecordConfiguration()
    {
        log.Configuration(Choice, Mode, Hotkey, Preset);
        log.Layout(layout);
        if (invalidSettings) log.Record(PanelEvent.SettingsInvalid);
        if (profile == null) log.Record(PanelEvent.ProfileInvalid);
        if (registered != null) log.Record(PanelEvent.HotkeyRegistered);
        else if (!invalidSettings && profile != null) log.Record(PanelEvent.HotkeyUnavailable, registrationError);
    }

    private void ShowStatus()
    {
        Status.Text = invalidSettings ? T("Invalid settings. Choose a different hotkey.", "Einstellungen ungültig. Andere Taste wählen.")
            : profile == null ? T("Cannot load profile. Select another.", "Profil fehlerhaft. Anderes Profil wählen.")
            : registered == null ? T($"{Hotkey} unavailable. Choose another key.", $"{Hotkey} nicht verfügbar. Andere Taste wählen.")
            : T($"Focus the target and press {Hotkey}. Press again to cancel.",
                $"Zielfenster aktivieren und {Hotkey} drücken. Erneut drücken zum Abbrechen.");
    }

    private nint HandleMessage(nint hwnd, int message, nint w, nint l, ref bool handled)
    {
        if (registered == null || message != Desktop.HotkeyMessage || w != Desktop.HotkeyId) return 0;
        handled = true;
        log.Record(PanelEvent.HotkeyReceived);
        if (input.Busy) input.Cancel();
        else if (panel != null) panel.Cancel();
        else if (!saving) OpenPanel(false);
        UpdateDiagnostics();
        return 0;
    }

    private void ShowPreview(object sender, RoutedEventArgs e) => OpenPanel(true);

    private void ChooseLayout(object sender, RoutedEventArgs e)
    {
        if (updating) return;
        ApplyLayout(layout with { Layout = sender == GridLayout ? CommandLayout.Grid : CommandLayout.Wheel });
    }

    private void EditAppearance(object sender, RoutedEventArgs e)
    {
        input.Cancel();
        panel?.Cancel();
        saving = true;
        try
        {
            var dialog = new AppearanceWindow(labels, layout) { Owner = this };
            if (dialog.ShowDialog() == true) ApplyLayout(dialog.Options);
        }
        finally { saving = false; }
    }

    private void ApplyLayout(LayoutSettings value)
    {
        input.Cancel();
        panel?.Cancel();
        layout = value;
        log.Layout(layout);
        UpdateDiagnostics();
        try { layout.Save(folder); }
        catch (Exception error) when (FileError(error))
        {
            Warn(T("Cannot save layout. Changes apply to this session only.",
                "Layout nicht gespeichert. Änderungen gelten nur für diese Sitzung."));
        }
    }

    private void OpenPanel(bool preview)
    {
        if (panel != null || profile == null || input.Busy) return;
        if (preview) log.Record(PanelEvent.PreviewRequested);
        var target = Desktop.Capture();
        if (!target.IsForeground || (preview && target.Handle != handle))
        {
            log.Record(PanelEvent.TargetUnavailable);
            return;
        }
        if (!preview && target.Handle == handle)
        {
            log.Record(PanelEvent.LauncherIgnored);
            return;
        }
        var origin = preview ? PanelEvent.PreviewRequested :
            test != null && new WindowInteropHelper(test).Handle == target.Handle
                ? PanelEvent.TestWindow : PanelEvent.ExternalWindow;
        if (!preview) log.Record(origin);
        var preset = Preset;
        panel = new PanelWindow(profile, german, target, Mode, log, origin, layout, (result, tile) =>
        {
            panel = null;
            if (tile != null) input.Start(target, tile, preset);
            else Completed(result);
        });
        panel.Show();
    }

    private void Completed(PanelEvent result)
    {
        ShowStatus();
        if (result == PanelEvent.ReleaseFailed && input.Busy)
            Status.Text = T("Key release failed. Retrying…", "Taste konnte nicht freigegeben werden. Neuer Versuch…");
        else if (result is not (PanelEvent.Cancelled or PanelEvent.CommandCancelled or PanelEvent.TapSubmitted or PanelEvent.PreviewOnly))
            Status.Text = T("Command interrupted. Check diagnostics.", "Vorgang unterbrochen. Diagnose prüfen.");
        UpdateDiagnostics();
    }

    private void ToggleRecording(object sender, RoutedEventArgs e)
    {
        if (log.Recording) log.Stop();
        else
        {
            log.Start();
            RecordConfiguration();
        }
        UpdateDiagnostics();
    }

    private void UpdateDiagnostics()
    {
        Toggle.Content = log.Recording ? T("Stop diagnostics", "Diagnose stoppen") : T("Start diagnostics", "Diagnose starten");
        Save.IsEnabled = log.Count > 0;
        Counter.Text = log.Recording ? T("● Recording", "● Aufnahme") : T("Off", "Aus");
        Notice.Text = log.Count == 0 ? "" : T($"{log.Count} events in memory", $"{log.Count} Ereignisse im Speicher");
        var grid = log.Summary(CommandLayout.Grid);
        var wheel = log.Summary(CommandLayout.Wheel);
        Comparison.Text = grid.Count + wheel.Count == 0 ? "" :
            T("Median selection time", "Mittlere Auswahlzeit (Median)") +
            $"   ·   {labels.Grid} {Duration(grid)}   ·   {labels.Wheel} {Duration(wheel)}";

        static string Duration((int Count, double MedianMs) value) =>
            value.Count == 0 ? "—" : $"{value.MedianMs / 1000:0.00} s ({value.Count})";
    }

    private void Export(object sender, RoutedEventArgs e)
    {
        saving = true;
        try
        {
            var dialog = new SaveFileDialog
            {
                FileName = $"GameWheel-{DateTime.Now:yyyyMMdd-HHmmss}.txt",
                Filter = "Text (*.txt)|*.txt",
                Title = labels.Save
            };
            if (dialog.ShowDialog(this) != true) return;
            File.WriteAllText(dialog.FileName, Title + Environment.NewLine + log.Report());
            Notice.Text = T("Report saved on this PC.", "Bericht auf diesem PC gespeichert.");
        }
        catch (Exception error) when (FileError(error))
        {
            Notice.Text = T("Save failed. Choose another folder.", "Speichern fehlgeschlagen. Anderen Ordner wählen.");
        }
        finally { saving = false; }
    }

    private void ShowTest(object sender, RoutedEventArgs e)
    {
        if (test == null)
        {
            test = new TestWindow(german);
            test.Closed += (_, _) => test = null;
            test.Show();
        }
        test.WindowState = WindowState.Normal;
        test.Activate();
    }

    protected override void OnClosed(EventArgs e)
    {
        input.Dispose();
        if (registered != null) Desktop.Unregister(handle);
        source?.RemoveHook(HandleMessage);
        panel?.Cancel();
        base.OnClosed(e);
    }
}
