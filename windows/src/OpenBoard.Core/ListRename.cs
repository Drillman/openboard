namespace OpenBoard.Core;

/// Single-shot inline rename state for work item rows in the List view.
public sealed class ListRenameSession
{
    private bool done;

    public static bool CanStart(ProjectTab tab) => tab == ProjectTab.WorkItems;

    public static bool TryBegin(AppModel model, ProjectTab tab, TaskItem task)
    {
        if (!CanStart(tab) || model.RenamingTaskId is not null) return false;
        model.RenamingTaskId = task.Id;
        return true;
    }

    public bool Commit(AppModel model, TaskItem task, string draft)
    {
        if (done) return false;
        done = true;
        model.RenameTask(task, draft);
        return true;
    }

    public bool Cancel(AppModel model)
    {
        if (done) return false;
        done = true;
        model.RenamingTaskId = null;
        return true;
    }
}
