using VizArchitect.Core.CodeMaps;
using VizArchitect.Core.Systems;
using VizArchitect.Core.Systems.Integrations;
using VizArchitect.Domain.Common;
using static VizArchitect.Core.Tests.CodeMaps.CodeMapBuilderTests;

namespace VizArchitect.Core.Tests.CodeMaps;

public class CodeIndexTests
{
  private static readonly CodeOwner Api = CodeOwner.ForBuildUnit(ItemId.Parse("orders"), ItemId.Parse("api"));
  private static readonly CodeOwner Core = CodeOwner.ForBuildUnit(ItemId.Parse("orders"), ItemId.Parse("core"));
  private static readonly CodeOwner Stripe = CodeOwner.ForPackage("stripe.net@45.0.0");

  [Fact]
  public void LinksTouching_GivesLinksInTheOrderFound_WithEitherEndHeld()
  {
    // Given
    Integration apiToCore = Calls(Api, "M:Shop.Orders.Order.Save", Core, "M:Shop.Core.Store.Put");
    Integration withinApi = Calls(Api, "M:Shop.Root.Run", Api, "M:Shop.Orders.Order.Save");
    Integration apiToStripe = Calls(Api, "M:Shop.Root.Run", Stripe, "M:Stripe.Client.Pay");
    CodeIndex index = new CodeIndex(SystemWithApiCode(apiToCore, withinApi, apiToStripe));

    // When
    List<Integration> touchingApi = index.LinksTouching(new[] { Api }).ToList();
    List<Integration> touchingCore = index.LinksTouching(new[] { Core }).ToList();
    List<Integration> touchingBoth = index.LinksTouching(new[] { Core, Api }).ToList();
    List<Integration> touchingNeither = index.LinksTouching(new[] { CodeOwner.ForPackage("other@1.0.0") }).ToList();

    // Then
    Assert.Equal(new[] { apiToCore, withinApi, apiToStripe }, touchingApi);
    Assert.Equal(new[] { apiToCore }, touchingCore);
    Assert.Equal(new[] { apiToCore, withinApi, apiToStripe }, touchingBoth);
    Assert.Empty(touchingNeither);
  }

  [Fact]
  public void LinksAt_AMember_GivesTheCodeLinksAtEitherEnd()
  {
    // Given
    Integration saveCallsPut = Calls(Api, "M:Shop.Orders.Order.Save", Core, "M:Shop.Core.Store.Put");
    Integration runCallsSave = Calls(Api, "M:Shop.Root.Run", Api, "M:Shop.Orders.Order.Save");
    Integration runCallsPay = Calls(Api, "M:Shop.Root.Run", Stripe, "M:Stripe.Client.Pay");
    CodeIndex index = new CodeIndex(SystemWithApiCode(saveCallsPut, runCallsSave, runCallsPay));
    CodeBoxKey save = new CodeBoxKey(Api, CodeKey.Parse("M:Shop.Orders.Order.Save"));

    // When
    List<Integration> found = index.LinksAt(save).ToList();

    // Then
    Assert.Equal(new[] { saveCallsPut, runCallsSave }, found);
  }

  private static Integration Calls(CodeOwner fromOwner, string from, CodeOwner toOwner, string to)
  {
    LinkEnd source = LinkEnd.ForCode(ItemKind.Member, fromOwner, CodeKey.Parse(from));
    LinkEnd target = LinkEnd.ForCode(ItemKind.Member, toOwner, CodeKey.Parse(to));
    return new Integration(source, IntegrationCatalog.ReferenceId, target, IntegrationCatalog.TargetId, IntegrationCatalog.CallsId, true);
  }
}
