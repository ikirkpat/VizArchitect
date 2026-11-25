using VizArchitect.Core.Settings;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.IntegrationTests.Settings;

public class JsonCodeLocationSettingsTests
{
  [Fact]
  public async Task SetPath_ThenGet_ReturnsThePathForThatFolder()
  {
    // Given
    using TempFolder temp = new TempFolder();
    string settingsFile = temp.PathOf(Path.Combine("app-data", "code-locations.json"));
    string systemFolder = temp.PathOf("shop-system");
    string codePath = temp.PathOf("shop-code");
    await new JsonCodeLocationSettings(settingsFile).SetPath(systemFolder, codePath);

    // When
    MachineCodeLocation? settings = await new JsonCodeLocationSettings(settingsFile).Get(systemFolder);

    // Then
    Assert.Equal(codePath, settings?.Path);
  }

  [Fact]
  public async Task SetPickedSource_ThenGet_ReturnsThePick()
  {
    // Given
    using TempFolder temp = new TempFolder();
    string settingsFile = temp.PathOf("code-locations.json");
    string systemFolder = temp.PathOf("shop-system");
    JsonCodeLocationSettings settings = new JsonCodeLocationSettings(settingsFile);
    await settings.SetPath(systemFolder, temp.PathOf("shop-code"));
    await settings.SetPickedSource(systemFolder, CodeLocationSource.Shared);

    // When
    MachineCodeLocation? remembered = await new JsonCodeLocationSettings(settingsFile).Get(systemFolder);

    // Then
    Assert.Equal(CodeLocationSource.Shared, remembered?.PickedSource);
    Assert.Equal(temp.PathOf("shop-code"), remembered?.Path);
  }

  [Fact]
  public async Task Get_KeepsTwoSystemFoldersApart_AndReturnsNothingForAnUnknownOne()
  {
    // Given
    using TempFolder temp = new TempFolder();
    JsonCodeLocationSettings settings = new JsonCodeLocationSettings(temp.PathOf("code-locations.json"));
    string firstFolder = temp.PathOf("first");
    string secondFolder = temp.PathOf("second");
    await settings.SetPath(firstFolder, temp.PathOf("first-code"));
    await settings.SetPath(secondFolder + Path.DirectorySeparatorChar, temp.PathOf("second-code"));

    // When
    MachineCodeLocation? first = await settings.Get(firstFolder);
    MachineCodeLocation? second = await settings.Get(secondFolder);
    MachineCodeLocation? unknown = await settings.Get(temp.PathOf("unknown"));

    // Then
    Assert.Equal(temp.PathOf("first-code"), first?.Path);
    Assert.Equal(temp.PathOf("second-code"), second?.Path);
    Assert.Null(unknown);
  }

  [Fact]
  public async Task Get_AnUnreadableSettingsFile_ThrowsIOExceptionNamingTheFile()
  {
    // Given
    using TempFolder temp = new TempFolder();
    string settingsFile = temp.PathOf("code-locations.json");
    File.WriteAllText(settingsFile, "{ broken");
    JsonCodeLocationSettings settings = new JsonCodeLocationSettings(settingsFile);

    // When
    IOException failure = await Assert.ThrowsAsync<IOException>(() => settings.Get(temp.PathOf("shop")));

    // Then
    Assert.Contains("code-locations.json", failure.Message);
  }
}
