using System.IO;
using System.Reflection;
using System.Text.Json;
using System.Windows;
using System.Windows.Interop;
using GameWheel.Core;
using GameWheel.Windows;

namespace GameWheelApp;

public partial class MainWindow : Window
{
    private Profile? profile;
    private PanelWindow? panel;
    private TestWindow? test;
    private bool german;
    private bool registered;
    private HwndSource? source;
    private string ready = "";

    public MainWindow()
    {
        InitializeComponent();
        var version = typeof(MainWindow).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()!.InformationalVersion;
        Title = $"GameWheel v{version.Split('+')[0]}";
        Application.Current.ShutdownMode = ShutdownMode.OnMainWindowClose;
        OpenTest.Content = "Open input test";
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        var folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "GameWheel");
        string Read(string file) => PersonalFiles.Read(AppContext.BaseDirectory, folder, file);

        try
        {
            var settings = Configuration.ReadSettings(Read("settings.json"));
            german = settings.Language == "de";
            OpenTest.Content = german ? "Eingabetest öffnen" : "Open input test";
            profile = Configuration.ReadProfile(Read("demo.json"));
            source = HwndSource.FromHwnd(new WindowInteropHelper(this).Handle);
            source.AddHook(HandleMessage);
            registered = Desktop.Register(source.Handle, Keys.Activation(settings.Hotkey));
            if (!registered)
            {
                Status.Text = german ? $"Taste {settings.Hotkey} nicht verfügbar. settings.json ändern und neu starten."
                    : $"{settings.Hotkey} unavailable. Change settings.json and restart.";
                return;
            }
            ready = german ? $"Zielfenster aktivieren und {settings.Hotkey} drücken. Erneut drücken zum Abbrechen."
                : $"Focus the target window and press {settings.Hotkey}. Press again to cancel.";
            Status.Text = ready;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException or InvalidDataException)
        {
            Status.Text = (german ? "Konfiguration prüfen. " : "Check configuration. ") + folder;
            Status.ToolTip = error.Message;
        }
    }

    private nint HandleMessage(nint hwnd, int message, nint w, nint l, ref bool handled)
    {
        if (!registered || message != Desktop.HotkeyMessage || w != Desktop.HotkeyId) return 0;
        handled = true;
        if (panel != null) panel.Finish(null);
        else
        {
            var target = Desktop.Capture();
            if (target.Handle != 0 && target.Handle != hwnd)
            {
                panel = new PanelWindow(profile!, german, target, ok =>
                {
                    panel = null;
                    Status.Text = ok ? ready : german ? "Eingabe fehlgeschlagen. Fokus und Tasten prüfen."
                        : "Input failed. Check focus and held keys.";
                });
                panel.Show();
            }
        }
        return 0;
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
        if (registered) Desktop.Unregister(source!.Handle);
        source?.RemoveHook(HandleMessage);
        panel?.Finish(null);
        Desktop.ReleasePending();
        base.OnClosed(e);
    }
}
