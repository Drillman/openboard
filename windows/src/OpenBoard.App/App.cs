using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Markup;
using Microsoft.UI.Xaml.XamlTypeInfo;
using OpenBoard.Core;

namespace OpenBoard.App;

public sealed class App : Application, IXamlMetadataProvider
{
    private readonly XamlControlsXamlMetaDataProvider provider = new();
    private MainWindow? window;

    public App()
    {
        UnhandledException += (_, e) =>
        {
            Program.Log($"unhandled: {e.Exception}");
            if (window is not null)
            {
                e.Handled = true;
                window.ShowError(e.Exception.Message);
            }
        };
    }

    public IXamlType GetXamlType(Type type) => provider.GetXamlType(type);
    public IXamlType GetXamlType(string fullName) => provider.GetXamlType(fullName);
    public XmlnsDefinition[] GetXmlnsDefinitions() => provider.GetXmlnsDefinitions();

    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        Resources.MergedDictionaries.Add(new XamlControlsResources());
        var launch = Program.Launch;
        var settings = launch.LoadSettings();
        Accent.Apply(Resources, settings);
        OpenStore(launch, settings);
    }

    private void OpenStore(Launch launch, AppSettings settings, Window? recovery = null)
    {
        ProjectStore? store = null;
        try
        {
            store = ProjectStore.Open(launch.StorePath);
            if (launch.Seed) SeedData.FillIfEmpty(store);
        }
        catch (Exception error) when (error is CoreException or DllNotFoundException or InvalidOperationException or IOException or UnauthorizedAccessException)
        {
            store?.Dispose();
            Program.Log($"store failed: {error}");
            Ui.IsDark = settings.Choice(SettingKey.Appearance, AppAppearance.System) switch
            {
                AppAppearance.Dark => true,
                AppAppearance.Light => false,
                _ => RequestedTheme == ApplicationTheme.Dark,
            };
            var failed = recovery ?? new Window { Title = "OpenBoard" };
            var details = Ui.Text("", wrap: true);
            Button FolderButton(string title, string path)
            {
                var button = Ui.Button(title, () =>
                {
                    try { Explorer.Open(path); }
                    catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException)
                    {
                        details.Text = ex.Message;
                    }
                });
                button.IsEnabled = Directory.Exists(path);
                return button;
            }
            var retry = Ui.Button("Retry", () => OpenStore(launch, settings, failed), accent: true).Id("startup-retry");
            var data = FolderButton("Open data folder", Path.GetDirectoryName(Path.GetFullPath(launch.StorePath))!);
            var backups = FolderButton("Show Backups", Backups.Folder(launch.StorePath));
            failed.Content = new Grid
            {
                Background = Ui.SolidBase,
                RequestedTheme = Ui.IsDark ? ElementTheme.Dark : ElementTheme.Light,
                Children =
                {
                    Ui.Scroll(Ui.Unavailable("", "Your data could not be opened.", $"{error.Message}\n\n{launch.StorePath}",
                        Ui.Column(8, retry, data, backups, details))),
                },
            };
            failed.Activate();
            return;
        }
        var model = new AppModel(store, launch.StorePath, settings);
        window = new MainWindow(model, launch);
        window.Activate();
        recovery?.Close();
        Program.Log("window shown");
    }
}
