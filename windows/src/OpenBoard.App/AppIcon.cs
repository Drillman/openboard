using System.Runtime.InteropServices;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using OpenBoard.Core;
using WinRT.Interop;

namespace OpenBoard.App;

public static partial class AppIcon
{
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
            var (style, look) = Choice(settings);
            var file = IconFile(settings);
            window.AppWindow.SetIcon(file);
            TaskbarIdentity.Apply(window, AppIconArt.TaskbarAppId(style, look), file);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or COMException)
        {
        }
    }

    public static void Clear(Window window)
    {
        try
        {
            TaskbarIdentity.Clear(window);
        }
        catch (COMException)
        {
        }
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

    private static unsafe partial class TaskbarIdentity
    {
        private static readonly Guid PropertyStoreIid = new("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99");
        private static readonly Guid AppUserModelGuid = new("9F4C2855-9F79-4B39-A8D0-E1D42DE1D5F3");
        private static readonly PropertyKey RelaunchCommand = new(AppUserModelGuid, 2);
        private static readonly PropertyKey RelaunchIconResource = new(AppUserModelGuid, 3);
        private static readonly PropertyKey RelaunchDisplayName = new(AppUserModelGuid, 4);
        private static readonly PropertyKey AppUserModelId = new(AppUserModelGuid, 5);
        private const ushort VtEmpty = 0;
        private const ushort VtLpwstr = 31;

        public static void Apply(Window window, string appId, string iconFile)
        {
            var hwnd = WindowNative.GetWindowHandle(window);
            if (hwnd == nint.Zero || Environment.ProcessPath is not { Length: > 0 } exePath) return;
            var iid = PropertyStoreIid;
            if (SHGetPropertyStoreForWindow(hwnd, ref iid, out var store) != 0 || store == nint.Zero) return;
            try
            {
                SetString(store, AppUserModelId, appId);
                SetString(store, RelaunchCommand, $"\"{exePath}\"");
                SetString(store, RelaunchDisplayName, "OpenBoard");
                SetString(store, RelaunchIconResource, $"{iconFile},0");
                Commit(store);
            }
            finally
            {
                Release(store);
            }
        }

        public static void Clear(Window window)
        {
            var hwnd = WindowNative.GetWindowHandle(window);
            if (hwnd == nint.Zero) return;
            var iid = PropertyStoreIid;
            if (SHGetPropertyStoreForWindow(hwnd, ref iid, out var store) != 0 || store == nint.Zero) return;
            try
            {
                ClearKey(store, AppUserModelId);
                ClearKey(store, RelaunchCommand);
                ClearKey(store, RelaunchDisplayName);
                ClearKey(store, RelaunchIconResource);
                Commit(store);
            }
            finally
            {
                Release(store);
            }
        }

        private static void SetString(nint store, PropertyKey key, string value)
        {
            var prop = new PropVariant { vt = VtLpwstr, pwszVal = Marshal.StringToCoTaskMemUni(value) };
            try
            {
                SetValue(store, &key, &prop);
            }
            finally
            {
                PropVariantClear(&prop);
            }
        }

        private static void ClearKey(nint store, PropertyKey key)
        {
            var prop = new PropVariant { vt = VtEmpty };
            SetValue(store, &key, &prop);
        }

        private static void Release(nint comObject)
        {
            var vtable = *(nint**)comObject;
            ((delegate* unmanaged[Stdcall]<nint, uint>)vtable[2])(comObject);
        }

        private static void SetValue(nint store, PropertyKey* key, PropVariant* value)
        {
            var vtable = *(nint**)store;
            ((delegate* unmanaged[Stdcall]<nint, PropertyKey*, PropVariant*, int>)vtable[6])(store, key, value);
        }

        private static void Commit(nint store)
        {
            var vtable = *(nint**)store;
            ((delegate* unmanaged[Stdcall]<nint, int>)vtable[7])(store);
        }

        [StructLayout(LayoutKind.Sequential, Pack = 4)]
        private struct PropertyKey(Guid fmtid, uint pid)
        {
            public Guid fmtid = fmtid;
            public uint pid = pid;
        }

        [StructLayout(LayoutKind.Explicit, Size = 24)]
        private struct PropVariant
        {
            [FieldOffset(0)] public ushort vt;
            [FieldOffset(8)] public nint pwszVal;
        }

        [LibraryImport("shell32.dll")]
        private static partial int SHGetPropertyStoreForWindow(nint hwnd, ref Guid riid, out nint store);

        [LibraryImport("ole32.dll")]
        private static partial int PropVariantClear(PropVariant* value);
    }
}
