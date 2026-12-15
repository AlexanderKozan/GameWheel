using System.Windows;
using System.Windows.Interop;
using System.Windows.Threading;
using GameWheel.Core;
using GameWheel.Windows;

namespace GameWheelApp;

public partial class PanelWindow : Window
{
    private readonly DispatcherTimer watch = new() { Interval = TimeSpan.FromMilliseconds(75) };
    private readonly Target target;
    private readonly Action<bool> completed;
    private bool finished;

    public PanelWindow(Profile profile, bool german, Target target, Action<bool> completed)
    {
        this.target = target;
        this.completed = completed;
        InitializeComponent();
        DataContext = new PanelViewModel(profile, german, Finish);
        watch.Tick += (_, _) =>
        {
            if (!target.IsForeground) Finish(null);
        };
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        var handle = new WindowInteropHelper(this).Handle;
        HwndSource.FromHwnd(handle).AddHook(PreventActivation);
        Desktop.Center(target, handle);
    }

    private static nint PreventActivation(nint hwnd, int message, nint w, nint l, ref bool handled)
    {
        if (message != 0x21) return 0; // WM_MOUSEACTIVATE
        handled = true;
        return 3; // MA_NOACTIVATE, still deliver the mouse click
    }

    protected override void OnContentRendered(EventArgs e)
    {
        base.OnContentRendered(e);
        if (finished) return;
        if (!Desktop.Center(target, new WindowInteropHelper(this).Handle)) Finish(null);
        else watch.Start();
    }

    public void Finish(ushort? key)
    {
        if (finished) return;
        finished = true;
        Close();
        completed(key.HasValue ? Desktop.SendTap(target, key.Value) : Desktop.ReleasePending());
    }

    protected override void OnClosed(EventArgs e)
    {
        watch.Stop();
        if (!finished)
        {
            finished = true;
            completed(Desktop.ReleasePending());
        }
        base.OnClosed(e);
    }
}
