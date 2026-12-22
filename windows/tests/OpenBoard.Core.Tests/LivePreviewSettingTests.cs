using OpenBoard.Core;
using Xunit;

namespace OpenBoard.Core.Tests;

public class LivePreviewSettingTests
{
    [Fact]
    public void LivePreviewIsOffUntilChosenAndThenRemembered()
    {
        var folder = Directory.CreateTempSubdirectory("openboard-live-");
        try
        {
            var path = Path.Combine(folder.FullName, "settings.json");
            var settings = AppSettings.Load(path);
            Assert.False(settings.Bool(SettingKey.LiveNotesPreview));
            settings.Set(SettingKey.LiveNotesPreview, true);
            Assert.True(AppSettings.Load(path).Bool(SettingKey.LiveNotesPreview));
        }
        finally
        {
            folder.Delete(true);
        }
    }
}
