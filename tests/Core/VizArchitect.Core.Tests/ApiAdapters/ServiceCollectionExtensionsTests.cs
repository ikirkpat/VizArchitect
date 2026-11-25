using Microsoft.Extensions.DependencyInjection;
using VizArchitect.Core.Api;
using VizArchitect.Core.ApiAdapters;

namespace VizArchitect.Core.Tests.ApiAdapters;

public class ServiceCollectionExtensionsTests
{
  [Fact]
  public void AddVizArchitectCore_ProvidesSystemSessions()
  {
    // Given
    ServiceCollection services = new ServiceCollection();
    string settingsPath = Path.Combine(Path.GetTempPath(), "never-written", "code-locations.json");
    services.AddVizArchitectCore(options => options.CodeLocationSettingsFilePath = settingsPath);
    using ServiceProvider provider = services.BuildServiceProvider();

    // When
    ISystemSessions first = provider.GetRequiredService<ISystemSessions>();
    ISystemSessions second = provider.GetRequiredService<ISystemSessions>();
    IOpenSystem openSystem = first.CreateNew("shop", "Shop", null);

    // Then
    Assert.Same(first, second);
    Assert.Equal("Shop", openSystem.Current.Name);
    Assert.True(openSystem.HasUnsavedChanges);
  }
}
