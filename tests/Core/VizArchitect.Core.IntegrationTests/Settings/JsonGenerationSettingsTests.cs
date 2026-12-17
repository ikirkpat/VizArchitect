using VizArchitect.Core.Settings;

namespace VizArchitect.Core.IntegrationTests.Settings;

public class JsonGenerationSettingsTests
{
  [Fact]
  public async Task BuildUnitsAtOnce_FileSaysThree_GivesThree()
  {
    // Given
    using TempFolder temp = new TempFolder();
    string settingsFile = temp.PathOf("generation.json");
    await File.WriteAllTextAsync(settingsFile, "{\"buildUnitsAtOnce\": 3}");
    JsonGenerationSettings settings = new JsonGenerationSettings(settingsFile);

    // When
    int buildUnitsAtOnce = await settings.BuildUnitsAtOnce();

    // Then
    Assert.Equal(3, buildUnitsAtOnce);
  }

  [Fact]
  public async Task BuildUnitsAtOnce_NoFile_GivesFive()
  {
    // Given
    using TempFolder temp = new TempFolder();
    JsonGenerationSettings settings = new JsonGenerationSettings(temp.PathOf("generation.json"));

    // When
    int buildUnitsAtOnce = await settings.BuildUnitsAtOnce();

    // Then
    Assert.Equal(JsonGenerationSettings.DefaultBuildUnitsAtOnce, buildUnitsAtOnce);
    Assert.Equal(5, buildUnitsAtOnce);
  }

  [Theory]
  [InlineData("{\"buildUnitsAtOnce\": 0}")]
  [InlineData("{\"buildUnitsAtOnce\": -2}")]
  [InlineData("{\"buildUnitsAtOnce\": \"abc\"}")]
  [InlineData("{\"buildUnitsAtOnce\": 2.5}")]
  [InlineData("{}")]
  [InlineData("this isn't JSON")]
  public async Task BuildUnitsAtOnce_BadValue_GivesFive(string fileText)
  {
    // Given
    using TempFolder temp = new TempFolder();
    string settingsFile = temp.PathOf("generation.json");
    await File.WriteAllTextAsync(settingsFile, fileText);
    JsonGenerationSettings settings = new JsonGenerationSettings(settingsFile);

    // When
    int buildUnitsAtOnce = await settings.BuildUnitsAtOnce();

    // Then
    Assert.Equal(5, buildUnitsAtOnce);
  }
}
