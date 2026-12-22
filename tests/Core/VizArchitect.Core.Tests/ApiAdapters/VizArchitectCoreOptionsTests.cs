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

  [Fact]
  public void CodeArtifactsFoldersFilePathInUse_IsBesideTheCodeLocationSettings()
  {
    // Given
    string settingsFolder = Path.GetFullPath("/app-data/VizArchitect");
    string codeLocationsFile = Path.Combine(settingsFolder, "code-locations.json");
    VizArchitectCoreOptions options = new VizArchitectCoreOptions();
    options.CodeLocationSettingsFilePath = codeLocationsFile;

    // When
    string path = options.CodeArtifactsFoldersFilePathInUse();

    // Then
    Assert.Equal(Path.Combine(settingsFolder, "code-artifacts-folders.json"), path);
  }

  [Fact]
  public void DefaultCodeArtifactsRoot_IsCodeArtifactsInLocalApplicationDataVizArchitect()
  {
    // Given
    string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData, Environment.SpecialFolderOption.DoNotVerify);
    string expected = Path.Combine(localAppData, "VizArchitect", "code-artifacts");

    // When
    string root = VizArchitectCoreOptions.DefaultCodeArtifactsRoot();

    // Then
    Assert.Equal(expected, root);
  }

  [Fact]
  public void DefaultPaths_WhenThePerUserFoldersDoNotExistYet_AreStillFullPaths()
  {
    // Given
    Assert.SkipUnless(OperatingSystem.IsLinux(), "Only Linux names its per-user folders in environment variables.");
    string missingFolder = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
    string? dataHome = Environment.GetEnvironmentVariable("XDG_DATA_HOME");
    string? configHome = Environment.GetEnvironmentVariable("XDG_CONFIG_HOME");
    string root;
    string settingsFile;

    // When
    try
    {
      Environment.SetEnvironmentVariable("XDG_DATA_HOME", missingFolder);
      Environment.SetEnvironmentVariable("XDG_CONFIG_HOME", missingFolder);
      root = VizArchitectCoreOptions.DefaultCodeArtifactsRoot();
      settingsFile = VizArchitectCoreOptions.DefaultCodeLocationSettingsFilePath();
    }
    finally
    {
      Environment.SetEnvironmentVariable("XDG_DATA_HOME", dataHome);
      Environment.SetEnvironmentVariable("XDG_CONFIG_HOME", configHome);
    }

    // Then
    Assert.Equal(Path.Combine(missingFolder, "VizArchitect", "code-artifacts"), root);
    Assert.Equal(Path.Combine(missingFolder, "VizArchitect", "code-locations.json"), settingsFile);
  }

  [Fact]
  public void CodeArtifactsRootInUse_IsTheOneSetOrTheDefault()
  {
    // Given
    VizArchitectCoreOptions unset = new VizArchitectCoreOptions();
    VizArchitectCoreOptions set = new VizArchitectCoreOptions();
    string picked = Path.GetFullPath("/tmp/artifacts");
    set.CodeArtifactsRoot = picked;

    // When
    string unsetRoot = unset.CodeArtifactsRootInUse();
    string setRoot = set.CodeArtifactsRootInUse();

    // Then
    Assert.Equal(VizArchitectCoreOptions.DefaultCodeArtifactsRoot(), unsetRoot);
    Assert.Equal(picked, setRoot);
  }

  [Fact]
  public void NoteAuthorFinder_IsNullByDefault()
  {
    // Given
    VizArchitectCoreOptions options = new VizArchitectCoreOptions();

    // When
    Api.INoteAuthorFinder? finder = options.NoteAuthorFinder;

    // Then
    Assert.Null(finder);
  }
}
