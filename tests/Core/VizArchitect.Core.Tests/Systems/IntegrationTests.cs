using VizArchitect.Core.Systems;
using VizArchitect.Core.Systems.Integrations;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Tests.Systems;

public class IntegrationTests
{
  [Fact]
  public void Identity_IgnoresWhetherItWasFoundInCode()
  {
    // Given
    CodeOwner api = CodeOwner.ForBuildUnit(ItemId.Parse("orders"), ItemId.Parse("api"));
    LinkEnd save = LinkEnd.ForCode(ItemKind.Member, api, CodeKey.Parse("M:Shop.Order.Save"));
    LinkEnd run = LinkEnd.ForCode(ItemKind.Member, api, CodeKey.Parse("M:Shop.Root.Run"));
    Integration planned = new Integration(save, IntegrationCatalog.ReferenceId, run, IntegrationCatalog.TargetId, IntegrationCatalog.CallsId);
    Integration found = planned with { IsFromCode = true };

    // When
    Integration plannedIdentity = planned.Identity;
    Integration foundIdentity = found.Identity;

    // Then
    Assert.Equal(plannedIdentity, foundIdentity);
    Assert.NotEqual(planned, found);
  }
}
