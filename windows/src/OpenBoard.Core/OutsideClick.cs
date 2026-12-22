namespace OpenBoard.Core;

/// Whether a click closes the dialog it lands beside.
public static class OutsideClick
{
    /// x and y are the click measured from the dialog card's top left corner.
    public static bool Closes(bool turnedOn, bool menuIsOpen, double x, double y, double width, double height, Func<bool>? canDismiss)
    {
        // With a menu open over the dialog, the click only closes the menu.
        if (!turnedOn || menuIsOpen) return false;
        if (x >= 0 && y >= 0 && x <= width && y <= height) return false;
        return canDismiss?.Invoke() ?? true;
    }
}
