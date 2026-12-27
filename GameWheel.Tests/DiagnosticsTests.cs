using GameWheel.Core;
using Xunit;

namespace GameWheel.Tests;

public class DiagnosticsTests
{
    [Fact]
    public void ComparisonSeparatesLayoutsAndExcludesPracticeAndCancellation()
    {
        var log = new Diagnostics();
        log.ChoiceTime(CommandLayout.Grid, PanelEvent.ExternalWindow, PanelEvent.Selected, 10);
        log.Start();
        log.Layout(new(CommandLayout.Wheel));
        log.ChoiceTime(CommandLayout.Wheel, PanelEvent.PreviewRequested, PanelEvent.Selected, 5);
        log.ChoiceTime(CommandLayout.Wheel, PanelEvent.TestWindow, PanelEvent.Selected, 6);
        log.ChoiceTime(CommandLayout.Grid, PanelEvent.ExternalWindow, PanelEvent.Cancelled, 7);
        log.ChoiceTime(CommandLayout.Grid, PanelEvent.ExternalWindow, PanelEvent.Selected, 1000);
        log.ChoiceTime(CommandLayout.Grid, PanelEvent.ExternalWindow, PanelEvent.Selected, 501);
        log.ChoiceTime(CommandLayout.Wheel, PanelEvent.ExternalWindow, PanelEvent.Selected, 550);
        log.Stop();
        log.ChoiceTime(CommandLayout.Wheel, PanelEvent.ExternalWindow, PanelEvent.Selected, 2);
        Assert.Equal((2, 750.5), log.Summary(CommandLayout.Grid));
        Assert.Equal((1, 550.0), log.Summary(CommandLayout.Wheel));
        Assert.Contains("External choices Grid count=2 median=750.5ms", log.Report());
        Assert.Contains("Layout Wheel placement=Automatic", log.Report());
        Assert.Contains("Choice Wheel TestWindow Selected elapsed=6ms", log.Report());
        log.Start();
        for (int i = 0; i < Diagnostics.Limit; i++) log.Record(PanelEvent.Rendered);
        Assert.Equal(0, log.Summary(CommandLayout.Grid).Count);
    }

    [Fact]
    public void OnlyRecordsWithinOptInIntervals()
    {
        var log = new Diagnostics();
        log.Record(PanelEvent.Selected);
        Assert.Empty(log.Report());
        log.Start();
        log.Configuration(ProfileChoice.Skyrim, OverlayMode.Active, "F8");
        log.Record(PanelEvent.HotkeyUnavailable, 1409);
        log.Stop();
        log.Record(PanelEvent.Selected);
        var report = log.Report();
        Assert.Contains("Configuration Skyrim Active F8", report);
        Assert.Contains("HotkeyUnavailable error=1409", report);
        Assert.DoesNotContain("Selected", report);
        Assert.EndsWith("Stopped", report);
    }

    [Fact]
    public void RejectsFreeTextInHotkeyField()
    {
        var log = new Diagnostics();
        log.Start();
        Assert.Throws<InvalidDataException>(() =>
            log.Configuration(ProfileChoice.Personal, OverlayMode.Screen, "Private text"));
        Assert.DoesNotContain("Private", log.Report());
    }

    [Fact]
    public void KeepsOnlyMostRecentEvents()
    {
        var log = new Diagnostics();
        log.Start();
        for (var i = 0; i < Diagnostics.Limit; i++) log.Record(PanelEvent.HotkeyReceived);
        Assert.Equal(Diagnostics.Limit, log.Count);
        Assert.DoesNotContain("Started", log.Report());
    }

    [Theory]
    [InlineData(false, true, true, true, true)]
    [InlineData(true, true, true, true, false)]
    [InlineData(false, false, true, true, false)]
    [InlineData(false, true, false, true, false)]
    [InlineData(false, true, true, false, false)]
    public void RequiresSelectionAndVerifiedFocus(bool preview, bool select, bool owned, bool verified, bool expected)
        => Assert.Equal(expected, OverlayPolicy.CanSubmit(preview, select, owned, verified));

    [Fact]
    public void LoadsShippedSkyrimCommands()
    {
        var json = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "skyrim.json"));
        var profile = Configuration.ReadProfile(json);
        Assert.Equal(new[] { "Space", "Q", "I", "M", "J", "P" }, profile.Commands.Select(c => c.Key));
    }
}
