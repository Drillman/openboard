using System.Runtime.InteropServices;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using OpenBoard.Core;
using WinRT.Interop;

namespace OpenBoard.App;

public static partial class AppIcon
{
    private static readonly Dictionary<Window, (nint Small, nint Big)> AppliedIcons = new();

    private static (AppIconStyle, AppIconLook) Choice(AppSettings settings) =>
        (settings.Choice(SettingKey.AppIcon, AppIconStyle.Columns), settings.Choice(SettingKey.AppIconLook, AppIconLook.Light));

    public static string IconFile(AppSettings settings)
    {
        var (style, look) = Choice(settings);
        var folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "OpenBoard", "Icons");
        Directory.CreateDirectory(folder);
        var file = Path.Combine(folder, AppIconArt.FileName(style, look));
        if (!File.Exists(file))
        {
            var temp = file + ".tmp";
            File.WriteAllBytes(temp, AppIconArt.Ico(style, look));
            File.Move(temp, file, true);
        }
        return file;
    }

    public static void Apply(Window window, AppSettings settings)
    {
        try
        {
            var file = IconFile(settings);
            window.AppWindow.SetIcon(file);
            ApplyWindowIcons(window, file);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or COMException)
        {
        }
    }

    public static void Clear(Window window)
    {
        if (!AppliedIcons.Remove(window, out var previous)) return;
        DestroyPair(previous);
    }

    public static ImageSource Source(AppSettings settings, int size = 32)
    {
        var (style, look) = Choice(settings);
        return Bitmap(style, look, size);
    }

    public static ImageSource Bitmap(AppIconStyle style, AppIconLook look, int size)
    {
        var png = AppIconArt.Png(AppIconArt.Render(style, look, size), size);
        var bitmap = new BitmapImage();
        using var stream = new Windows.Storage.Streams.InMemoryRandomAccessStream();
        using (var writer = new Windows.Storage.Streams.DataWriter(stream.GetOutputStreamAt(0)))
        {
            writer.WriteBytes(png);
            writer.StoreAsync().AsTask().GetAwaiter().GetResult();
        }
        stream.Seek(0);
        bitmap.SetSource(stream);
        return bitmap;
    }

    private const uint WmSetIcon = 0x0080;
    private const nint IconSmall = 0;
    private const nint IconBig = 1;
    private const uint ImageIcon = 1;
    private const uint LrLoadFromFile = 0x0010;
    private const int SmCxIcon = 11;
    private const int SmCyIcon = 12;
    private const int SmCxSmIcon = 49;
    private const int SmCySmIcon = 50;

    private static void ApplyWindowIcons(Window window, string file)
    {
        var hwnd = WindowNative.GetWindowHandle(window);
        if (hwnd == nint.Zero) return;

        // Keep the default AppUserModelID so existing pinned and Start Menu shortcuts keep matching
        // the running window; WM_SETICON updates the title bar, Alt+Tab, and unpinned taskbar button.
        var dpi = GetDpiForWindow(hwnd);
        if (dpi == 0) dpi = 96;
        var small = LoadImage(nint.Zero, file, ImageIcon, GetSystemMetricsForDpi(SmCxSmIcon, dpi), GetSystemMetricsForDpi(SmCySmIcon, dpi), LrLoadFromFile);
        var big = LoadImage(nint.Zero, file, ImageIcon, GetSystemMetricsForDpi(SmCxIcon, dpi), GetSystemMetricsForDpi(SmCyIcon, dpi), LrLoadFromFile);
        if (small == nint.Zero && big == nint.Zero) return;

        AppliedIcons.TryGetValue(window, out var previous);
        var nextSmall = previous.Small;
        if (small != nint.Zero)
        {
            SendMessage(hwnd, WmSetIcon, IconSmall, small);
            if (previous.Small != nint.Zero) DestroyIcon(previous.Small);
            nextSmall = small;
        }
        var nextBig = previous.Big;
        if (big != nint.Zero)
        {
            SendMessage(hwnd, WmSetIcon, IconBig, big);
            if (previous.Big != nint.Zero) DestroyIcon(previous.Big);
            nextBig = big;
        }
        AppliedIcons[window] = (nextSmall, nextBig);
    }

    private static void DestroyPair((nint Small, nint Big) pair)
    {
        if (pair.Small != nint.Zero) DestroyIcon(pair.Small);
        if (pair.Big != nint.Zero) DestroyIcon(pair.Big);
    }

    [LibraryImport("user32.dll", EntryPoint = "LoadImageW", StringMarshalling = StringMarshalling.Utf16)]
    private static partial nint LoadImage(nint hInst, string name, uint type, int cx, int cy, uint fuLoad);

    [LibraryImport("user32.dll", EntryPoint = "SendMessageW")]
    private static partial nint SendMessage(nint hwnd, uint msg, nint wParam, nint lParam);

    [LibraryImport("user32.dll")]
    private static partial uint GetDpiForWindow(nint hwnd);

    [LibraryImport("user32.dll")]
    private static partial int GetSystemMetricsForDpi(int index, uint dpi);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool DestroyIcon(nint hIcon);
}
