using System.Windows;
using System.Windows.Input;

namespace GameWheelApp;

public partial class TestWindow : Window
{
    public TestWindow(bool german)
    {
        InitializeComponent();
        Title = german ? "GameWheel · Eingabetest" : "GameWheel · Input test";
        Heading.Text = german ? "Eingaben in diesem Fenster · Neueste zuerst"
                              : "Events in this window · Newest first";
        ContentRendered += (_, _) => Focus();
        PreviewKeyDown += (_, e) => Log("KeyDown", KeyName(e));
        PreviewKeyUp += (_, e) => Log("KeyUp", KeyName(e));
        PreviewMouseDown += (_, e) => Log("MouseDown", e.ChangedButton);
        PreviewMouseUp += (_, e) => Log("MouseUp", e.ChangedButton);
        PreviewMouseWheel += (_, e) => Log("MouseWheel", e.Delta);
    }

    private static Key KeyName(KeyEventArgs e) => e.Key == Key.System ? e.SystemKey : e.Key;

    private void Log(string action, object value)
    {
        Events.Items.Insert(0, $"{DateTime.Now:HH:mm:ss.fff}   {action,-12} {value}");
        if (Events.Items.Count > 200) Events.Items.RemoveAt(200);
    }
}
