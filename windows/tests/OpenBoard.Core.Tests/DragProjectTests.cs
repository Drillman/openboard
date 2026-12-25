using OpenBoard.Core;
using Xunit;

namespace OpenBoard.Core.Tests;

public class DragProjectTests
{
    [Fact]
    public void MovingProjectPersistsOrderAndKeepsSelection()
    {
        using var temp = new TempStore(seeded: true);
        var model = temp.Model();
        var first = model.Projects.First();
        model.Destination = Destination.Project(first.Id);
        model.MoveProject(first.Id, model.Projects.Count - 1);
        Assert.Equal(first.Id, model.Destination.ProjectId);
        Assert.Equal(first.Id, temp.Store.Projects(false).Last().Id);
        model.MoveProject(first.Id, 0);
        Assert.Equal(first.Id, temp.Store.Projects(false).First().Id);
    }

    [Fact]
    public void ManageProjectsDragAcceptsOnlyOwnValidDifferentProjectPayload()
    {
        Assert.True(ProjectReorderDrag.CanAccept("p1", "p2", hasText: true));
        Assert.False(ProjectReorderDrag.CanAccept(null, "p2", hasText: true));
        Assert.False(ProjectReorderDrag.CanAccept("p1", "p1", hasText: true));
        Assert.False(ProjectReorderDrag.CanAccept("p1", "p2", hasText: false));

        var payload = ProjectReorderDrag.Encode("p1");
        Assert.Equal("p1", ProjectReorderDrag.TryResolveSource("p1", "p2", payload));
        Assert.Null(ProjectReorderDrag.TryResolveSource("p1", "p1", payload));
        Assert.Null(ProjectReorderDrag.TryResolveSource("p3", "p2", payload));
        Assert.Null(ProjectReorderDrag.TryResolveSource(null, "p2", payload));
        Assert.Null(ProjectReorderDrag.TryResolveSource("p1", "p2", "foreign text"));
        Assert.Null(ProjectReorderDrag.TryResolveSource("p1", "p2", ProjectReorderDrag.PayloadPrefix));
    }

    [Fact]
    public void ResolvedManageProjectsDropReordersInModel()
    {
        using var temp = new TempStore(seeded: true);
        var model = temp.Model();
        var active = model.AllProjects().Where(project => !project.Archived).ToList();
        var source = active[0];
        var target = active[^1];

        var payload = ProjectReorderDrag.Encode(source.Id);
        var resolved = ProjectReorderDrag.TryResolveSource(source.Id, target.Id, payload);
        Assert.Equal(source.Id, resolved);

        model.MoveProject(resolved!, active.Count - 1);
        Assert.Equal(source.Id, model.AllProjects().Where(project => !project.Archived).Last().Id);
    }
}
