using OpenBoard.Core;
using Xunit;

namespace OpenBoard.Core.Tests;

public class InspectorTests
{
    [Theory]
    [InlineData(250, 1000, Inspector.MinWidth)]
    [InlineData(540, 900, 500)]
    [InlineData(540, 600, Inspector.MinWidth)]
    [InlineData(540, 1100, 540)]
    public void WidthLeavesSpaceForTheBoard(double preferred, double available, double expected) =>
        Assert.Equal(expected, Inspector.Width(preferred, available));

    [Theory]
    [InlineData(34, 500, 800, 334)]
    [InlineData(334, 800, 800, 334)]
    [InlineData(334, 860, 800, 274)]
    [InlineData(900, 1400, 800, 300)]
    [InlineData(34, 900, 800, Inspector.MinNotesHeight)]
    public void NotesFillThePanelDownToItsBottom(double notes, double content, double shown, double expected) =>
        Assert.Equal(expected, Inspector.NotesHeight(notes, content, shown));
}
