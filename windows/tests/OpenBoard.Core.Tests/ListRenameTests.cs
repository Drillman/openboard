using OpenBoard.Core;
using Xunit;

namespace OpenBoard.Core.Tests;

public class ListRenameTests
{
    [Fact]
    public void DoubleClickStartsRenameOnlyOnWorkItemsTab()
    {
        using var temp = new TempStore(seeded: true);
        var model = temp.Model();
        model.Destination = Destination.Project(model.Projects[0].Id);
        var task = model.Tasks[0];

        model.ProjectTab = ProjectTab.Overview;
        Assert.False(ListRenameSession.TryBegin(model, model.ProjectTab, task));
        Assert.Null(model.RenamingTaskId);

        model.ProjectTab = ProjectTab.WorkItems;
        Assert.True(ListRenameSession.TryBegin(model, model.ProjectTab, task));
        Assert.Equal(task.Id, model.RenamingTaskId);

        // Starting another row's rename while one is active must not overwrite it.
        var second = model.Tasks[1];
        Assert.False(ListRenameSession.TryBegin(model, model.ProjectTab, second));
        Assert.Equal(task.Id, model.RenamingTaskId);
    }

    [Fact]
    public void EnterSavesTitleOnceAndIgnoresTrailingBlur()
    {
        using var temp = new TempStore(seeded: true);
        var model = temp.Model();
        model.Destination = Destination.Project(model.Projects[0].Id);
        var task = model.Tasks[0];
        ListRenameSession.TryBegin(model, ProjectTab.WorkItems, task);

        var session = new ListRenameSession();
        Assert.True(session.Commit(model, task, "  Renamed from List  "));
        Assert.Null(model.RenamingTaskId);
        Assert.Equal("Renamed from List", model.Tasks.First(item => item.Id == task.Id).Title);

        // Trailing LostFocus after Enter must not overwrite with stale text.
        Assert.False(session.Commit(model, task, "Stale text"));
        Assert.Equal("Renamed from List", model.Tasks.First(item => item.Id == task.Id).Title);
    }

    [Fact]
    public void FocusLossCommitsRename()
    {
        using var temp = new TempStore(seeded: true);
        var model = temp.Model();
        model.Destination = Destination.Project(model.Projects[0].Id);
        var task = model.Tasks[0];
        ListRenameSession.TryBegin(model, ProjectTab.WorkItems, task);

        var session = new ListRenameSession();
        Assert.True(session.Commit(model, task, "Saved on blur"));
        Assert.Null(model.RenamingTaskId);
        Assert.Equal("Saved on blur", model.Tasks.First(item => item.Id == task.Id).Title);
    }

    [Fact]
    public void EscapeCancelsWithoutSavingEvenWhenBlurFollows()
    {
        using var temp = new TempStore(seeded: true);
        var model = temp.Model();
        model.Destination = Destination.Project(model.Projects[0].Id);
        var task = model.Tasks[0];
        var original = task.Title;
        ListRenameSession.TryBegin(model, ProjectTab.WorkItems, task);

        var session = new ListRenameSession();
        Assert.True(session.Cancel(model));
        Assert.Null(model.RenamingTaskId);
        Assert.False(session.Commit(model, task, "Should not save"));
        Assert.Equal(original, model.Tasks.First(item => item.Id == task.Id).Title);
    }

    [Fact]
    public void BlankDraftKeepsOriginalTitleAndRowDoubleClickStillOpensSheet()
    {
        using var temp = new TempStore(seeded: true);
        var model = temp.Model();
        model.Destination = Destination.Project(model.Projects[0].Id);
        var task = model.Tasks[0];
        var original = task.Title;
        ListRenameSession.TryBegin(model, ProjectTab.WorkItems, task);

        var session = new ListRenameSession();
        Assert.True(session.Commit(model, task, "   "));
        Assert.Null(model.RenamingTaskId);
        Assert.Equal(original, model.Tasks.First(item => item.Id == task.Id).Title);

        model.OpenInSheet(task);
        Assert.Equal(task.Id, model.TaskDraft?.EditingTaskId);
    }
}
