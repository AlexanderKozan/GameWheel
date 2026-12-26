namespace GameWheel.Core;

// Keep the down and up events identical even if the keyboard layout changes.
public readonly record struct KeyStroke(ushort VirtualKey, ushort ScanCode);
public enum KeyAction { Pair, Down, Up }

public interface IInputTarget
{
    bool IsForeground { get; }
    bool IsHeld(ushort key);
    ushort MapScanCode(ushort key);
    uint Send(KeyStroke key, KeyAction action);
}

// One sequence per selection. All calls, including cancellation, run on the UI
// thread. Deadlines use a monotonic clock. There is no background send to race.
public sealed class InputSequence
{
    private readonly IInputTarget target;
    private readonly Diagnostics log;
    private readonly InputTiming timing;
    private readonly TimeProvider clock;
    private readonly long start;
    private long pressed;
    private KeyStroke key;
    private PanelEvent? releaseReason;
    private bool held;

    public PanelEvent? Result { get; private set; }
    public bool ReleaseFailed { get; private set; }

    public InputSequence(IInputTarget target, ushort virtualKey, InputPreset preset,
        Diagnostics log, TimeProvider? clock = null)
    {
        this.target = target;
        this.log = log;
        this.clock = clock ?? TimeProvider.System;
        timing = InputTiming.For(preset);
        key = new(virtualKey, 0);
        start = this.clock.GetTimestamp();
    }

    private long Elapsed => (long)clock.GetElapsedTime(start).TotalMilliseconds;

    public void Advance()
    {
        if (Result != null) return;
        if (releaseReason.HasValue) { Release(releaseReason.Value); return; }
        if (!target.IsForeground) { Cancel(PanelEvent.FocusLost); return; }
        if (held)
        {
            if (clock.GetElapsedTime(pressed).TotalMilliseconds >= timing.HoldMs)
                Release(PanelEvent.TapSubmitted);
            return;
        }
        if (Elapsed < timing.RecoveryMs) return;

        if (timing.Method == InputMethod.ScanCode)
        {
            ushort scan = target.MapScanCode(key.VirtualKey);
            if (scan == 0) { Complete(PanelEvent.ScanCodeUnavailable); return; }
            key = key with { ScanCode = scan };
        }
        if (target.IsHeld(key.VirtualKey)) { Complete(PanelEvent.HeldKeyBlocked); return; }
        if (!target.IsForeground) { Complete(PanelEvent.FocusLost); return; }
        log.Record(PanelEvent.TargetVerified);
        bool pair = timing.HoldMs == 0;
        uint count = target.Send(key, pair ? KeyAction.Pair : KeyAction.Down);
        if (count == 0) { Complete(PanelEvent.TapRejected); return; }

        held = count == 1;
        pressed = clock.GetTimestamp();
        log.Stroke(PanelEvent.KeyDown, key, Elapsed);
        if (!pair) return;
        if (held)
        {
            Release(PanelEvent.PartialTap);
            return;
        }
        log.Stroke(PanelEvent.KeyUp, key, Elapsed);
        Complete(PanelEvent.TapSubmitted);
    }

    public void Cancel(PanelEvent reason = PanelEvent.CommandCancelled)
    {
        if (Result != null) return;
        if (held) Release(reason);
        else Complete(reason);
    }

    private void Release(PanelEvent reason)
    {
        // Only key-up may be sent after a focus change. Never start another
        // command while a release needs retrying.
        releaseReason = reason;
        if (target.Send(key, KeyAction.Up) != 1)
        {
            if (!ReleaseFailed) log.Record(PanelEvent.ReleaseFailed);
            ReleaseFailed = true;
            return;
        }
        held = false;
        log.Stroke(PanelEvent.KeyUp, key, Elapsed);
        Complete(ReleaseFailed ? PanelEvent.ReleaseFailed : reason);
    }

    private void Complete(PanelEvent result)
    {
        Result = result;
        log.Record(result);
    }
}
