using GameWheel.Core;
using Xunit;

namespace GameWheel.Tests;

public class DiagnosticsTests
{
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
