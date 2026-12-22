using Microsoft.Extensions.DependencyInjection;
using VizArchitect.Core.Api;
using VizArchitect.Core.ApiAdapters;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.IntegrationTests.ApiAdapters;

public class CodeArtifactsPlaceFlowTests
{
  private const string ListFileName = "code-artifacts-folders.json";

  [Fact]
  public async Task Save_NewSystem_KeepsItsCodeArtifactsFolderOnThisMachine()
  {
    // Given
    using TempFolder temp = new TempFolder();
    using ServiceProvider provider = NewProvider(temp);
    ISystemSessions sessions = provider.GetRequiredService<ISystemSessions>();
    string systemFolder = temp.PathOf("shop-system");
    IOpenSystem created = sessions.CreateNew("shop", "Shop", null);

    // When
    await created.Save(systemFolder);

    // Then
    string artifactsFolder = temp.PathOf(Path.Combine("artifacts", "shop"));
    Assert.True(Directory.Exists(Path.Combine(artifactsFolder, "code")));
    Assert.False(Directory.Exists(Path.Combine(systemFolder, "code")));
    Assert.Contains("\"codeArtifacts\": \"machine\"", await File.ReadAllTextAsync(Path.Combine(systemFolder, "shop.vas"), TestContext.Current.CancellationToken));
    string list = await File.ReadAllTextAsync(temp.PathOf(Path.Combine("app-data", ListFileName)), TestContext.Current.CancellationToken);
    Assert.Contains("shop.vas", list);
    IOpenSystem reopened = await sessions.Open(Path.Combine(systemFolder, "shop.vas"), null);
    Assert.Equal(artifactsFolder, reopened.Current.CodeArtifactsFolder);
  }

  [Fact]
  public async Task Save_SwitchedToThisSystemsFilesWithMove_PutsThemInTheSystemFolder()
  {
    // Given
    using TempFolder temp = new TempFolder();
    using ServiceProvider provider = NewProvider(temp);
    ISystemSessions sessions = provider.GetRequiredService<ISystemSessions>();
    string systemFolder = temp.PathOf("shop-system");
    await sessions.CreateNew("shop", "Shop", null).Save(systemFolder);
    IOpenSystem openSystem = await sessions.Open(Path.Combine(systemFolder, "shop.vas"), null);
    openSystem.SetCodeArtifactsPlace(CodeArtifactsStorage.SystemFiles, null);

    // When
    await openSystem.Save(null, CodeArtifactsCarryOver.Move);

    // Then
    Assert.False(Directory.Exists(temp.PathOf(Path.Combine("artifacts", "shop"))));
    Assert.True(Directory.Exists(Path.Combine(systemFolder, "code")));
    Assert.Equal(CodeArtifactsStorage.SystemFiles, openSystem.Current.CodeArtifacts);
    string list = await File.ReadAllTextAsync(temp.PathOf(Path.Combine("app-data", ListFileName)), TestContext.Current.CancellationToken);
    Assert.DoesNotContain("shop.vas", list);
  }

  private static ServiceProvider NewProvider(TempFolder temp)
  {
    ServiceCollection services = new ServiceCollection();
    services.AddVizArchitectCore(options =>
    {
      options.CodeLocationSettingsFilePath = temp.PathOf(Path.Combine("app-data", "code-locations.json"));
      options.CodeArtifactsRoot = temp.PathOf("artifacts");
      options.NoteAuthorFinder = new FixedNoteAuthorFinder();
    });
    return services.BuildServiceProvider();
  }
}
