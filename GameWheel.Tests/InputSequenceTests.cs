using GameWheel.Core;
using Xunit;

namespace GameWheel.Tests;

public class InputSequenceTests
{
    private sealed class Clock : TimeProvider
    {
        public long Ms { get; set; }
        public override long TimestampFrequency => 1000;
        public override long GetTimestamp() => Ms;
    }

    private sealed class Destination : IInputTarget
    {
        public bool IsForeground { get; set; } = true;
        public bool Blocked { get; set; }
        public ushort Scan { get; set; } = 33;
        public Queue<uint> Results { get; } = new();
        public List<(KeyStroke Key, KeyAction Action)> Calls { get; } = [];
        public bool IsHeld(ushort key) => Blocked;
        public ushort MapScanCode(ushort key) => Scan;
        public uint Send(KeyStroke key, KeyAction action)
        {
            Calls.Add((key, action));
            if (Results.TryDequeue(out var count)) return count;
            return action == KeyAction.Pair ? 2u : 1u;
        }
    }

    private readonly Clock clock = new();
    private readonly Destination target = new();
    private readonly Diagnostics log = new();

    private InputSequence Start(InputPreset preset = InputPreset.Compatible)
    {
        log.Start();
        return new(target, 70, preset, log, clock);
    }

    [Fact]
    public void OriginalSendsOneImmediatePair()
    {
        var sequence = Start(InputPreset.Original);
        sequence.Advance();
        sequence.Cancel();
        Assert.Equal((new KeyStroke(70, 0), KeyAction.Pair), Assert.Single(target.Calls));
        Assert.Equal(PanelEvent.TapSubmitted, sequence.Result);
    }

    [Theory]
    [InlineData(InputPreset.Compatible, 150, 80, 0)]
    [InlineData(InputPreset.ScanCode, 150, 80, 33)]
    [InlineData(InputPreset.Extended, 300, 150, 33)]
    public void DelaysDownAndMeasuresHoldFromActualPress(InputPreset preset, int wait, int hold, int scan)
    {
        var sequence = Start(preset);
        clock.Ms = wait - 1;
        sequence.Advance();
        Assert.Empty(target.Calls);
        clock.Ms = wait + 25;
        sequence.Advance();
        target.Scan = 12;
        clock.Ms += hold - 1;
        sequence.Advance();
        var key = new KeyStroke(70, (ushort)scan);
        Assert.Equal((key, KeyAction.Down), Assert.Single(target.Calls));
        clock.Ms++;
        sequence.Advance();
        sequence.Advance();
        Assert.Equal((key, KeyAction.Up), target.Calls[1]);
        Assert.Equal(2, target.Calls.Count);
        Assert.Equal(PanelEvent.TapSubmitted, sequence.Result);
        Assert.Contains($"KeyUp vk=70 scan={scan} elapsed={wait + 25 + hold}ms", log.Report());
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void CancelOrFocusLossDuringRecoveryNeverSends(bool cancel)
    {
        var sequence = Start();
        clock.Ms = 80;
        if (cancel) sequence.Cancel();
        else { target.IsForeground = false; sequence.Advance(); }
        target.IsForeground = true;
        clock.Ms = 500;
        sequence.Advance();
        Assert.Empty(target.Calls);
        Assert.Equal(cancel ? PanelEvent.CommandCancelled : PanelEvent.FocusLost, sequence.Result);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void CancelOrFocusLossDuringHoldReleasesImmediately(bool cancel)
    {
        var sequence = Start(InputPreset.ScanCode);
        clock.Ms = 150;
        sequence.Advance();
        target.IsForeground = false;
        if (cancel) sequence.Cancel();
        else sequence.Advance();
        sequence.Cancel();
        Assert.Equal(2, target.Calls.Count);
        Assert.Equal((new KeyStroke(70, 33), KeyAction.Up), target.Calls[1]);
        Assert.Equal(cancel ? PanelEvent.CommandCancelled : PanelEvent.FocusLost, sequence.Result);
    }

    [Fact]
    public void PartialPairReleasesOnlyTheMissingUp()
    {
        target.Results.Enqueue(1);
        var sequence = Start(InputPreset.Original);
        sequence.Advance();
        Assert.Equal(new[] { KeyAction.Pair, KeyAction.Up }, target.Calls.Select(c => c.Action));
        Assert.Equal(PanelEvent.PartialTap, sequence.Result);
    }

    [Fact]
    public void FailedReleaseIsRetriedWithoutAnotherDown()
    {
        var sequence = Start();
        clock.Ms = 150;
        sequence.Advance();
        target.Results.Enqueue(0);
        sequence.Cancel();
        Assert.True(sequence.ReleaseFailed);
        Assert.Null(sequence.Result);
        sequence.Advance();
        Assert.Equal(new[] { KeyAction.Down, KeyAction.Up, KeyAction.Up }, target.Calls.Select(c => c.Action));
        Assert.Equal(PanelEvent.ReleaseFailed, sequence.Result);
    }

    [Fact]
    public void RejectedPressNeverGeneratesUp()
    {
        var sequence = Start();
        target.Results.Enqueue(0);
        clock.Ms = 150;
        sequence.Advance();
        sequence.Cancel();
        Assert.Equal(PanelEvent.TapRejected, sequence.Result);
        Assert.Single(target.Calls);
    }

    [Fact]
    public void MissingScanCodeDoesNotFallBackToVirtualInput()
    {
        target.Scan = 0;
        var sequence = Start(InputPreset.ScanCode);
        clock.Ms = 150;
        sequence.Advance();
        Assert.Empty(target.Calls);
        Assert.Equal(PanelEvent.ScanCodeUnavailable, sequence.Result);
    }

    [Fact]
    public void HeldKeyIsCheckedAfterRecovery()
    {
        var sequence = Start();
        sequence.Advance();
        target.Blocked = true;
        clock.Ms = 150;
        sequence.Advance();
        Assert.Empty(target.Calls);
        Assert.Equal(PanelEvent.HeldKeyBlocked, sequence.Result);
    }

    [Fact]
    public void DiagnosticCommandDoesNotLogArbitraryProfileText()
    {
        log.Start();
        log.Selected(new Tile("x", "Custom private label", "Privat", "F"));
        log.Selected(new Tile("x", "Jump", "Springen", "F"));
        Assert.Contains("CommandSelected Jump key=F", log.Report());
        Assert.DoesNotContain("private", log.Report());
        Assert.DoesNotContain("Privat", log.Report());
    }
}
