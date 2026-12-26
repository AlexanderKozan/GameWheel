using System.Windows.Threading;
using GameWheel.Core;
using GameWheel.Windows;

namespace GameWheelApp;

internal sealed class InputController : IDisposable
{
    private readonly DispatcherTimer timer = new(DispatcherPriority.Input);
    private readonly Diagnostics log;
    private readonly Action<PanelEvent> notify;
    private InputSequence? sequence;
    private KeyboardTarget? keyboard;
    public bool Busy => sequence != null;

    public InputController(Diagnostics log, Action<PanelEvent> notify)
    {
        this.log = log;
        this.notify = notify;
        timer.Tick += (_, _) => Advance();
    }

    public void Start(Target target, Tile tile, InputPreset preset)
    {
        if (Busy) return;
        keyboard = new KeyboardTarget(target, log);
        sequence = new InputSequence(keyboard, Keys.Translate(tile.Key), preset, log);
        timer.Interval = TimeSpan.FromMilliseconds(10);
        timer.Start();
        Advance();
    }

    public void Cancel()
    {
        sequence?.Cancel();
        CheckResult();
    }

    private void Advance()
    {
        sequence?.Advance();
        CheckResult();
    }

    private void CheckResult()
    {
        if (sequence == null) return;
        if (sequence.Result is PanelEvent result)
        {
            timer.Stop();
            keyboard?.Dispose();
            keyboard = null;
            sequence = null;
            notify(result);
        }
        else if (sequence.ReleaseFailed)
        {
            // Retry the exact pending key-up and block new commands.
            timer.Interval = TimeSpan.FromMilliseconds(100);
            notify(PanelEvent.ReleaseFailed);
        }
    }

    public void Dispose()
    {
        timer.Stop();
        for (int attempt = 0; attempt < 3 && Busy; attempt++) Cancel();
        keyboard?.Dispose();
    }
}
