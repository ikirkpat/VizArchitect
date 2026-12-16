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

  [Fact]
  public void ChildrenOf_GroupedByNamespace_ShowsNamespaceNodesLabeledFolderAndFileWithTheirModules()
  {
    // Given
    ItemId ordersId = ItemId.Parse("orders");
    ItemId webId = ItemId.Parse("web");
    SoftwareSystem system = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);
    system.AddComponent(ordersId, "Orders", null);
    system.AddBuildUnit(ordersId, webId, "Web", null, null);
    CodeNode[] nodes =
    {
      Node("folder:src", CodeNodeKind.Folder, "«folder»", "src", null, null),
      Node("ns-folder:src", CodeNodeKind.Namespace, "«folder»", "src", null, null),
      Node("file:src/students.ts", CodeNodeKind.File, "«file»", "students.ts", null, "folder:src"),
      Node("ns-file:src/students.ts", CodeNodeKind.Namespace, "«file»", "students.ts", "ns-folder:src", null),
      Node("module:src/students.ts", CodeNodeKind.Type, "«module»", "students", "ns-file:src/students.ts", "file:src/students.ts"),
    };
    system.SetBuildUnitCode(ordersId, webId, new BuildUnitCode(DateTimeOffset.UnixEpoch, null, nodes, Array.Empty<Integration>()));
    CodeOwner web = CodeOwner.ForBuildUnit(ordersId, webId);
    CodeIndex index = new CodeIndex(system);

    // When
    CodeNode top = Assert.Single(index.ChildrenOf(web, null, CodeGrouping.Namespace));
    CodeNode file = Assert.Single(index.ChildrenOf(web, top.Key, CodeGrouping.Namespace));
    CodeNode module = Assert.Single(index.ChildrenOf(web, file.Key, CodeGrouping.Namespace));

    // Then
    Assert.Equal(("ns-folder:src", "«folder»"), (top.Key.Value, top.KindLabel));
    Assert.Equal(("ns-file:src/students.ts", "«file»"), (file.Key.Value, file.KindLabel));
    Assert.Equal("module:src/students.ts", module.Key.Value);
  }

  private static Integration Calls(CodeOwner fromOwner, string from, CodeOwner toOwner, string to)
  {
    LinkEnd source = LinkEnd.ForCode(ItemKind.Member, fromOwner, CodeKey.Parse(from));
    LinkEnd target = LinkEnd.ForCode(ItemKind.Member, toOwner, CodeKey.Parse(to));
    return new Integration(source, IntegrationCatalog.ReferenceId, target, IntegrationCatalog.TargetId, IntegrationCatalog.CallsId, true);
  }
}
