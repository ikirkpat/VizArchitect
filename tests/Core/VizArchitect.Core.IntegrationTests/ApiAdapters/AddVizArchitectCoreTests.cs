using Microsoft.Extensions.DependencyInjection;
using VizArchitect.Core.Api;
using VizArchitect.Core.ApiAdapters;

namespace VizArchitect.Core.IntegrationTests.ApiAdapters;

public class AddVizArchitectCoreTests
{
  [Fact]
  public async Task AddVizArchitectCore_KeepsThisMachinesCodeLocationInTheOptionsSettingsFile()
  {
    // Given
    using TempFolder temp = new TempFolder();
    string settingsFile = temp.PathOf(Path.Combine("app-data", "code-locations.json"));
    string systemFolder = temp.PathOf("shop-system");
    string systemFile = Path.Combine(systemFolder, "shop.vas");
    string codePath = temp.PathOf("shop-code");
    ServiceCollection services = new ServiceCollection();
    services.AddVizArchitectCore(options =>
    {
      options.CodeLocationSettingsFilePath = settingsFile;
      options.CodeArtifactsRoot = temp.PathOf("code-artifacts");
      options.NoteAuthorFinder = new FixedNoteAuthorFinder();
    });
    using ServiceProvider provider = services.BuildServiceProvider();
    ISystemSessions sessions = provider.GetRequiredService<ISystemSessions>();
    await sessions.CreateNew("shop", "Shop", null).Save(systemFolder);
    IOpenSystem openSystem = await sessions.Open(systemFile, null);

    // When
    await openSystem.SetMachineCodeLocation(codePath);

    // Then
    Assert.True(File.Exists(settingsFile));
    Assert.Contains("shop-code", await File.ReadAllTextAsync(settingsFile, TestContext.Current.CancellationToken));
  }

  [Fact]
  public async Task AddVizArchitectCore_WritesTheCodeEditorNextToTheCodeLocationSettingsFile()
  {
    // Given
    using TempFolder temp = new TempFolder();
    string codeLocationsFile = temp.PathOf(Path.Combine("app-data", "code-locations.json"));
    string codeEditorFile = temp.PathOf(Path.Combine("app-data", "code-editor.json"));
    ServiceCollection services = new ServiceCollection();
    services.AddVizArchitectCore(options =>
    {
      options.CodeLocationSettingsFilePath = codeLocationsFile;
      options.NoteAuthorFinder = new FixedNoteAuthorFinder();
    });
    using ServiceProvider provider = services.BuildServiceProvider();
    IMachineSettings settings = provider.GetRequiredService<IMachineSettings>();

    // When
    await settings.SetCodeEditor(new CodeEditorDto("vscode", null));

    // Then
    Assert.True(File.Exists(codeEditorFile));
    Assert.Contains("vscode", await File.ReadAllTextAsync(codeEditorFile, TestContext.Current.CancellationToken));
  }

  [Fact]
  public void AddVizArchitectCore_RegistersTheAppsNoteAuthorFinder()
  {
    // Given
    using TempFolder temp = new TempFolder();
    string settingsFile = temp.PathOf(Path.Combine("app-data", "code-locations.json"));
    FixedNoteAuthorFinder finder = new FixedNoteAuthorFinder();
    ServiceCollection services = new ServiceCollection();
    services.AddVizArchitectCore(options =>
    {
      options.CodeLocationSettingsFilePath = settingsFile;
      options.NoteAuthorFinder = finder;
    });
    using ServiceProvider provider = services.BuildServiceProvider();

    // When
    INoteAuthorFinder registered = provider.GetRequiredService<INoteAuthorFinder>();

    // Then
    Assert.Same(finder, registered);
  }
}
