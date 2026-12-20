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
    private readonly string folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "GameWheel");
    private LauncherViewModel labels = new(false);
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
    private string Hotkey => (string)Hotkeys.SelectedItem;
    private string T(string en, string de) => labels.Text(en, de);

    public MainWindow()
    {
        InitializeComponent();
        var version = typeof(MainWindow).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()!.InformationalVersion;
        Title = $"GameWheel v{version.Split('+')[0]}";
        Application.Current.ShutdownMode = ShutdownMode.OnMainWindowClose;
    }

    private static bool FileError(Exception e) =>
        e is IOException or UnauthorizedAccessException or InvalidDataException or JsonException;

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        handle = new WindowInteropHelper(this).Handle;
        source = HwndSource.FromHwnd(handle);
        source.AddHook(HandleMessage);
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

        Hotkeys.ItemsSource = Enumerable.Range(1, 11).Select(i => $"F{i}").ToArray();
        Hotkeys.SelectedItem = key;
        SetLanguage(choice, OverlayMode.Standard);
    }

    private Profile ReadProfile(ProfileChoice choice) => Configuration.ReadProfile(choice switch
    {
        ProfileChoice.Personal => PersonalFiles.Read(AppContext.BaseDirectory, folder, "demo.json"),
        ProfileChoice.Skyrim => File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "skyrim.json")),
        _ => File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "demo.json"))
    });

    private void SetLanguage(ProfileChoice choice, OverlayMode mode)
    {
        updating = true;
        DataContext = labels = new(german);
        LanguageButton.Content = german ? "English" : "Deutsch";
        Profiles.SelectedIndex = (int)choice;
        Modes.SelectedIndex = (int)mode;
        updating = false;
        Configure();
    }

    private void SwitchLanguage(object sender, RoutedEventArgs e)
    {
        german = !german;
        test?.Close();
        SetLanguage(Choice, Mode);
    }

    private void Changed(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
    {
        if (updating || Profiles.SelectedIndex < 0 || Modes.SelectedIndex < 0 || Hotkeys.SelectedIndex < 0) return;
        if (sender == Hotkeys) invalidSettings = false;
        Configure();
    }

    private void Configure()
    {
        panel?.Cancel();
        if (Choice == ProfileChoice.Skyrim && Hotkey == "F9")
        {
            updating = true;
            Hotkeys.SelectedItem = "F8";
            updating = false;
        }
        try { profile = ReadProfile(Choice); }
        catch (Exception error) when (FileError(error)) { profile = null; }
        Preview.IsEnabled = profile != null;
        Hint.Text = labels.ModeHint(Mode);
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
    }

    private void RecordConfiguration()
    {
        log.Configuration(Choice, Mode, Hotkey);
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
        if (panel != null) panel.Cancel();
        else if (!saving) OpenPanel(false);
        UpdateDiagnostics();
        return 0;
    }

    private void ShowPreview(object sender, RoutedEventArgs e) => OpenPanel(true);

    private void OpenPanel(bool preview)
    {
        if (panel != null || profile == null) return;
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
        if (!preview)
            log.Record(test != null && new WindowInteropHelper(test).Handle == target.Handle
                ? PanelEvent.TestWindow : PanelEvent.ExternalWindow);
        panel = new PanelWindow(profile, german, target, Mode, log, preview, result =>
        {
            panel = null;
            ShowStatus();
            if (result is not (PanelEvent.Cancelled or PanelEvent.TapSubmitted or PanelEvent.PreviewOnly))
                Status.Text = T("Panel interrupted. Check diagnostics.", "Vorgang unterbrochen. Diagnose prüfen.");
            UpdateDiagnostics();
        });
        panel.Show();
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
        if (registered != null) Desktop.Unregister(handle);
        source?.RemoveHook(HandleMessage);
        panel?.Cancel();
        Desktop.ReleasePending();
        base.OnClosed(e);
    }
}
