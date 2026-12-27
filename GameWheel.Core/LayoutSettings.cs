namespace GameWheel.Core;

public enum CommandLayout { Grid, Wheel }
public enum PanelPlacement { Automatic, Monitor, Pointer }
public enum Scale { Small, Normal, Large }
public enum OpacityLevel { Solid, Light, Glass }
public enum Confirmation { Off, Marked, All }

public sealed record LayoutSettings(
    CommandLayout Layout = CommandLayout.Grid,
    PanelPlacement Placement = PanelPlacement.Automatic,
    Scale PanelSize = Scale.Normal,
    Scale IconSize = Scale.Normal,
    Scale TextSize = Scale.Normal,
    Scale WheelReach = Scale.Normal,
    OpacityLevel Background = OpacityLevel.Solid,
    bool HighContrast = false,
    bool Grouped = false,
    Confirmation Confirm = Confirmation.Off)
{
    public const string FileName = "layout.json";
    public static LayoutSettings Read(string folder)
    {
        var value = Preferences.ReadFile<LayoutSettings>(folder, FileName);
        if (!Enum.IsDefined(value.Layout) || !Enum.IsDefined(value.Placement) ||
            !Enum.IsDefined(value.PanelSize) || !Enum.IsDefined(value.IconSize) ||
            !Enum.IsDefined(value.TextSize) || !Enum.IsDefined(value.WheelReach) ||
            !Enum.IsDefined(value.Background) || !Enum.IsDefined(value.Confirm))
            throw new InvalidDataException("layout");
        return value;
    }

    public void Save(string folder) => Preferences.SaveFile(folder, FileName, this);
}

public static class PanelPosition
{
    public static int Origin(int center, int length, int min, int max) =>
        Math.Clamp(center - length / 2, min, Math.Max(min, max - length));
}
