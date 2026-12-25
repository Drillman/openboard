using OpenBoard.Core;
using Xunit;

namespace OpenBoard.Core.Tests;

public class HeaderRenameTests
{
    [Fact]
    public void EnterSavesChangedNameAndRedrawsUnchangedOrBlank()
    {
        var state = new HeaderRenameState();
        state.Begin("p1", "Website");
        var renamed = state.Commit("  Web App  ");
        Assert.True(renamed.ShouldRename);
        Assert.Equal("Web App", renamed.NewName);
        Assert.False(state.IsRenaming);

        state.Begin("p1", "Web App");
        var unchanged = state.Commit("Web App");
        Assert.False(unchanged.ShouldRename);
        Assert.True(unchanged.ShouldRedraw);
        Assert.False(state.IsRenaming);

        state.Begin("p1", "Web App");
        var blank = state.Commit("   ");
        Assert.False(blank.ShouldRename);
        Assert.True(blank.ShouldRedraw);
        Assert.False(state.IsRenaming);
    }

    [Fact]
    public void EscapeCancelsWithoutSaving()
    {
        var state = new HeaderRenameState();
        state.Begin("p1", "Website");
        var cancelled = state.Cancel();
        Assert.False(cancelled.ShouldRename);
        Assert.True(cancelled.ShouldRedraw);
        Assert.False(state.IsRenaming);

        Assert.Equal(HeaderRenameOutcome.None, state.OnLostFocus("Draft", iconPointerActive: false));
    }

    [Fact]
    public void LostFocusDefersWhenHeaderIconIsPressedSoIconClickStillFires()
    {
        var state = new HeaderRenameState();
        state.Begin("p1", "Website");

        // Clicking the icon blurs the TextBox first; header must not rebuild yet.
        var blur = state.OnLostFocus("Website", iconPointerActive: true);
        Assert.Equal(HeaderRenameOutcome.None, blur);
        Assert.True(state.IsRenaming);
        Assert.True(state.IsDeferredForIcon);

        // When Click fires on the icon, the pending edit finishes and redraws without losing the click.
        var click = state.OnIconClick("Website");
        Assert.False(click.ShouldRename);
        Assert.True(click.ShouldRedraw);
        Assert.False(state.IsRenaming);
        Assert.False(state.IsDeferredForIcon);
    }

    [Fact]
    public void ClickingIconAfterTypingCommitsRenameAndOpensIconPickerOnModel()
    {
        using var temp = new TempStore(seeded: true);
        var model = temp.Model();
        var project = model.Projects[0];
        model.Destination = Destination.Project(project.Id);

        var state = new HeaderRenameState();
        state.Begin(project.Id, project.Name);
        Assert.Equal(HeaderRenameOutcome.None, state.OnLostFocus("Renamed Web", iconPointerActive: true));

        var click = state.OnIconClick("Renamed Web");
        Assert.True(click.ShouldRename);
        Assert.Equal("Renamed Web", click.NewName);
        model.RenameProject(project, click.NewName!);
        model.ChangeIcon(model.SelectedProject!);

        Assert.Equal("Renamed Web", model.SelectedProject!.Name);
        Assert.Equal(project.Id, model.IconEditorProjectId);
    }

    [Fact]
    public void DraggingOffIconCommitsDeferredBlur()
    {
        var state = new HeaderRenameState();
        state.Begin("p1", "Website");
        Assert.Equal(HeaderRenameOutcome.None, state.OnLostFocus("Updated", iconPointerActive: true));

        var cancelledPress = state.OnIconPressCancelled("Updated");
        Assert.True(cancelledPress.ShouldRename);
        Assert.Equal("Updated", cancelledPress.NewName);
        Assert.False(state.IsRenaming);
    }

    [Fact]
    public void LeavingPageCommitsWithoutRedrawingPreviousHeader()
    {
        var state = new HeaderRenameState();
        state.Begin("p1", "Website");
        var leave = state.OnLeavePage("Website");
        Assert.False(leave.ShouldRename);
        Assert.False(leave.ShouldRedraw);
        Assert.False(state.IsRenaming);

        state.Begin("p1", "Website");
        var leaveChanged = state.OnLeavePage("Portal");
        Assert.True(leaveChanged.ShouldRename);
        Assert.Equal("Portal", leaveChanged.NewName);
        Assert.False(leaveChanged.ShouldRedraw);
    }
}
