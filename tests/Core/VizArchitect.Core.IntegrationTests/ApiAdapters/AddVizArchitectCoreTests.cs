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
    string codePath = temp.PathOf("shop-code");
    ServiceCollection services = new ServiceCollection();
    services.AddVizArchitectCore(options => options.CodeLocationSettingsFilePath = settingsFile);
    using ServiceProvider provider = services.BuildServiceProvider();
    ISystemSessions sessions = provider.GetRequiredService<ISystemSessions>();
    await sessions.CreateNew("shop", "Shop", null).Save(systemFolder);
    IOpenSystem openSystem = await sessions.Open(systemFolder, null);

    // When
    await openSystem.SetMachineCodeLocation(codePath);

    // Then
    Assert.True(File.Exists(settingsFile));
    Assert.Contains("shop-code", await File.ReadAllTextAsync(settingsFile, TestContext.Current.CancellationToken));
  }
}
