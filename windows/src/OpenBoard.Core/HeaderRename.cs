namespace OpenBoard.Core;

public readonly record struct HeaderRenameOutcome(bool ShouldRename, string? NewName, bool ShouldRedraw)
{
    public static HeaderRenameOutcome None => new(false, null, false);
}

/// Inline project-name editing in the page header, keeping the header intact while the icon button is pressed.
public sealed class HeaderRenameState
{
    public bool IsRenaming { get; private set; }
    public bool IsDeferredForIcon { get; private set; }
    public string? ProjectId { get; private set; }
    public string? OriginalName { get; private set; }

    public void Begin(string projectId, string currentName)
    {
        IsRenaming = true;
        IsDeferredForIcon = false;
        ProjectId = projectId;
        OriginalName = currentName;
    }

    public HeaderRenameOutcome Commit(string draft, bool redraw = true)
    {
        if (!IsRenaming) return HeaderRenameOutcome.None;
        var original = OriginalName;
        Reset();
        var trimmed = draft.Trim();
        if (trimmed.Length > 0 && trimmed != original) return new HeaderRenameOutcome(true, trimmed, false);
        return new HeaderRenameOutcome(false, null, redraw);
    }

    public HeaderRenameOutcome Cancel()
    {
        if (!IsRenaming) return HeaderRenameOutcome.None;
        Reset();
        return new HeaderRenameOutcome(false, null, true);
    }

    public HeaderRenameOutcome OnLostFocus(string draft, bool iconPointerActive)
    {
        if (!IsRenaming) return HeaderRenameOutcome.None;
        if (iconPointerActive)
        {
            IsDeferredForIcon = true;
            return HeaderRenameOutcome.None;
        }
        return Commit(draft, redraw: true);
    }

    public HeaderRenameOutcome OnIconClick(string draft) => Commit(draft, redraw: true);

    public HeaderRenameOutcome OnIconPressCancelled(string draft) =>
        IsDeferredForIcon ? Commit(draft, redraw: true) : HeaderRenameOutcome.None;

    public HeaderRenameOutcome OnLeavePage(string draft) => Commit(draft, redraw: false);

    private void Reset()
    {
        IsRenaming = false;
        IsDeferredForIcon = false;
        ProjectId = null;
        OriginalName = null;
    }
}
