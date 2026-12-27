using System.Windows.Input;
using GameWheel.Core;

namespace GameWheelApp;

public record CommandTile(MenuEntry Entry, ICommand Select, double IconSize, double TextSize);

public class PanelViewModel(Profile profile, bool german, Action<Tile?> finish, bool preview, LayoutSettings settings)
{
    private readonly CommandMenu menu = new(profile, settings, german);
    public event Action? Navigated;
    public string Title => preview ? (german ? "Vorschau · Keine Eingabe" : "Preview · No input") : german ? "Aktion wählen" : "Choose an action";
    public string CancelLabel => german ? "Abbrechen" : "Cancel";
    public string CenterHint => preview ? (german ? "Vorschau" : "Preview") : "×";
    public ICommand Cancel { get; } = new ClickCommand(() => finish(null));
    public double TextSize => settings.TextSize switch { Scale.Small => 18, Scale.Large => 27, _ => 22 };
    private double IconSize => settings.IconSize switch { Scale.Small => 30, Scale.Large => 48, _ => 38 };
    public CommandTile[] Tiles => menu.Entries().Select((entry, index) =>
        new CommandTile(entry, new ClickCommand(() => Select(index)), IconSize, TextSize)).ToArray();

    private void Select(int index)
    {
        if (menu.Select(index) is { } tile) finish(tile);
        else Navigated?.Invoke();
    }

    private sealed class ClickCommand(Action click) : ICommand
    {
        public event EventHandler? CanExecuteChanged { add { } remove { } }
        public bool CanExecute(object? parameter) => true;
        public void Execute(object? parameter) => click();
    }
}
