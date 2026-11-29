using Microsoft.Extensions.DependencyInjection;
using VizArchitect.CodePort;

namespace VizArchitect.CodePort.Net.IntegrationTests;

public class AddCSharpCodeAdapterTests
{
  [Fact]
  public void AddCSharpCodeAdapter_RegistersItAsICodeAdapter()
  {
    // Given
    ServiceCollection services = new ServiceCollection();

    // When
    services.AddCSharpCodeAdapter();
    using ServiceProvider provider = services.BuildServiceProvider();

    // Then
    ICodeAdapter adapter = Assert.Single(provider.GetServices<ICodeAdapter>());
    Assert.IsType<CSharpCodeAdapter>(adapter);
    Assert.Same(adapter, provider.GetRequiredService<ICodeAdapter>());
  }
}
