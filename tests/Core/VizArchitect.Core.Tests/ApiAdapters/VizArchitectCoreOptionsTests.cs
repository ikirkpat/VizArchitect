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

  [Fact]
  public void DefaultCodeEditorSettingsFilePath_IsCodeEditorJsonNextToTheCodeLocationsFile()
  {
    // Given
    string appDataFolder = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
    string expected = Path.Combine(appDataFolder, "VizArchitect", "code-editor.json");

    // When
    string path = VizArchitectCoreOptions.DefaultCodeEditorSettingsFilePath();

    // Then
    Assert.Equal(expected, path);
  }
}
