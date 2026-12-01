using VizArchitect.Core.ApiAdapters;

namespace VizArchitect.Core.Tests.ApiAdapters;

public class VizArchitectCoreOptionsTests
{
  [Fact]
  public void DefaultCodeLocationSettingsFilePath_IsCodeLocationsJsonInTheAppDataVizArchitectFolder()
  {
    // Given
    string appDataFolder = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
    string expected = Path.Combine(appDataFolder, "VizArchitect", "code-locations.json");

    // When
    string path = VizArchitectCoreOptions.DefaultCodeLocationSettingsFilePath();

    // Then
    Assert.Equal(expected, path);
  }
}
