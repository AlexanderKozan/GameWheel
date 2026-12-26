using System.Windows.Input;
using GameWheel.Core;

namespace GameWheelApp;

public record CommandTile(string Icon, string Label, string Key, ICommand Select);

public class PanelViewModel(Profile profile, bool german, Action<Tile?> finish, bool preview)
{
    public string Title => preview ? (german ? "Vorschau · Keine Eingabe" : "Preview · No input") : german ? "Aktion wählen" : "Choose an action";
    public string CancelLabel => german ? "Abbrechen" : "Cancel";
    public ICommand Cancel { get; } = new ClickCommand(() => finish(null));
    public CommandTile[] Tiles { get; } = profile.Commands.Select(tile =>
        new CommandTile(tile.Icon, german ? tile.De : tile.En, tile.Key,
            new ClickCommand(() => finish(tile)))).ToArray();

    private sealed class ClickCommand(Action click) : ICommand
    {
        public event EventHandler? CanExecuteChanged { add { } remove { } }
        public bool CanExecute(object? parameter) => true;
        public void Execute(object? parameter) => click();
    }
}
