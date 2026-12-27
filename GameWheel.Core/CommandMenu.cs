namespace GameWheel.Core;

public enum EntryKind { Action, Group, Back, Confirm }
public record MenuEntry(EntryKind Kind, string Icon, string Label, string Hint,
    Tile? Command = null, Category? Group = null);

// Both layouts share one navigation path. Only a final action returns a tile.
public sealed class CommandMenu(Profile profile, LayoutSettings settings, bool german)
{
    private Category? category;
    private Tile? pending;
    private string T(string en, string de) => german ? de : en;
    private string Label(Tile tile) => T(tile.En, tile.De);
    private MenuEntry Action(Tile tile) => new(EntryKind.Action, tile.Icon, Label(tile), tile.Key, tile);
    private MenuEntry Back => new(EntryKind.Back, "↶", T("Back", "Zurück"), "");

    public MenuEntry[] Entries()
    {
        if (pending != null)
            return [new(EntryKind.Confirm, "✓", T("Confirm", "Bestätigen"), Label(pending) + " · " + pending.Key, pending), Back];
        if (category != null)
            return [.. category.Slots.Select(slot => Action(profile.Commands[slot - 1])), Back];
        if (settings.Grouped && profile.Categories != null)
            return profile.Categories.Select(group => new MenuEntry(EntryKind.Group, group.Icon,
                T(group.En, group.De), "›", Group: group)).ToArray();
        return profile.Commands.Take(6).Select(Action).ToArray();
    }

    public Tile? Select(int index)
    {
        var item = Entries()[index];
        switch (item.Kind)
        {
            case EntryKind.Group:
                category = item.Group;
                break;
            case EntryKind.Back:
                if (pending != null) pending = null;
                else category = null;
                break;
            case EntryKind.Confirm:
                return pending;
            case EntryKind.Action:
                if (settings.Confirm == Confirmation.All ||
                    (settings.Confirm == Confirmation.Marked && item.Command!.Confirm))
                    pending = item.Command;
                else return item.Command;
                break;
        }
        return null;
    }
}
