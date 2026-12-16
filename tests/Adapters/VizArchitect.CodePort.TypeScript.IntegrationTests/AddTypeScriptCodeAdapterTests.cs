using Microsoft.Extensions.DependencyInjection;
using VizArchitect.CodePort;
using VizArchitect.Domain.Common;

namespace VizArchitect.CodePort.TypeScript.IntegrationTests;

public class AddTypeScriptCodeAdapterTests
{
  [Fact]
  public void AddTypeScriptCodeAdapter_RegistersTheAdapterAndItsPlanningHelp()
  {
    // Given
    ServiceCollection services = new ServiceCollection();

    // When
    services.AddTypeScriptCodeAdapter();
    using ServiceProvider provider = services.BuildServiceProvider();

    // Then
    ICodeAdapter adapter = Assert.Single(provider.GetServices<ICodeAdapter>());
    Assert.Equal(ItemId.Parse("typescript"), adapter.Id);
    Assert.Equal("TypeScript", adapter.Name);
    Assert.Equal(CodeGrouping.Folder, adapter.NaturalGrouping);
    Assert.Same(adapter, provider.GetRequiredService<ICodeAdapter>());

    ICodePlanningHelp help = Assert.Single(provider.GetServices<ICodePlanningHelp>());
    Assert.Equal(adapter.Id, help.AdapterId);
  }
}
