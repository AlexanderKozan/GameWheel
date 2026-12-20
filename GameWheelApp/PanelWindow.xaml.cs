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
    private readonly OverlayMode mode;
    private readonly Diagnostics log;
    private readonly bool preview;
    private readonly Action<PanelEvent> completed;
    private nint handle;
    private bool finished;
    private bool ready;

    public PanelWindow(Profile profile, bool german, Target target, OverlayMode mode,
        Diagnostics log, bool preview, Action<PanelEvent> completed)
    {
        this.target = target;
        this.mode = mode;
        this.log = log;
        this.preview = preview;
        this.completed = completed;
        InitializeComponent();
        // Active overlays are independent foreground windows. Keep them
        // reachable through the taskbar and Windows accessibility tools.
        ShowInTaskbar = mode == OverlayMode.Active;
        DataContext = new PanelViewModel(profile, german, Finish, preview);
        watch.Tick += (_, _) =>
        {
            if (!OwnsFocus) Finish(null, PanelEvent.FocusLost);
        };
    }

    private bool OwnsFocus => Desktop.OwnsFocus(target, handle, mode);

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        handle = new WindowInteropHelper(this).Handle;
        log.Record(PanelEvent.PanelCreated);
        if (mode != OverlayMode.Active)
            HwndSource.FromHwnd(handle).AddHook(PreventActivation);
        if (!Desktop.Center(target, handle, mode, log))
            log.Record(PanelEvent.PositionFailed);
    }

    private static nint PreventActivation(nint hwnd, int message, nint w, nint l, ref bool handled)
    {
        if (message != 0x21) return 0;
        handled = true;
        return 3; // MA_NOACTIVATE
    }

    protected override void OnContentRendered(EventArgs e)
    {
        base.OnContentRendered(e);
        if (finished || ready) return;
        log.Record(PanelEvent.Rendered);
        if (!target.IsForeground)
        {
            Finish(null, PanelEvent.FocusLost);
            return;
        }
        if (!Desktop.Center(target, handle, mode, log))
        {
            Finish(null, PanelEvent.PositionFailed);
            return;
        }
        log.Record(PanelEvent.Positioned);
        if (mode == OverlayMode.Active && target.IsForeground) Activate();
        if (!OwnsFocus)
        {
            Finish(null, mode == OverlayMode.Active ? PanelEvent.ActivationFailed : PanelEvent.FocusLost);
            return;
        }
        ready = true;
        watch.Start();
    }

    public void Cancel() => Finish(null);
    private void Finish(ushort? key) => Finish(key, key.HasValue ? PanelEvent.Selected : PanelEvent.Cancelled);

    private void Finish(ushort? key, PanelEvent reason)
    {
        if (finished) return;
        finished = true;
        watch.Stop();
        log.Record(reason);
        bool owned = ready && OwnsFocus;
        bool verified = owned && target.IsForeground;
        if (owned && mode == OverlayMode.Active)
        {
            verified = Desktop.Restore(target, handle);
            log.Record(verified ? PanelEvent.Restored : PanelEvent.RestoreFailed);
        }

        Close();
        var result = reason;
        if (OverlayPolicy.CanSubmit(preview, key.HasValue, owned, verified))
            result = Desktop.SendTap(target, key!.Value);
        else if (key.HasValue)
            result = preview ? PanelEvent.PreviewOnly : owned ? PanelEvent.RestoreFailed : PanelEvent.FocusLost;
        if (!Desktop.ReleasePending()) result = PanelEvent.ReleaseFailed;
        if (result != reason) log.Record(result);
        completed(result);
    }

    protected override void OnClosed(EventArgs e)
    {
        watch.Stop();
        log.Record(PanelEvent.Closed);
        if (!finished)
        {
            finished = true;
            completed(Desktop.ReleasePending() ? PanelEvent.Cancelled : PanelEvent.ReleaseFailed);
        }
        base.OnClosed(e);
    }
}
