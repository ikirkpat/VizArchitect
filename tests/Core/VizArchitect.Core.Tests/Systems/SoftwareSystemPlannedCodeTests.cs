using VizArchitect.Core.Systems;
using VizArchitect.Core.Systems.Integrations;
using VizArchitect.Domain.Common;
using static VizArchitect.Core.Tests.CodeMaps.CodeMapBuilderTests;

namespace VizArchitect.Core.Tests.Systems;

public class SoftwareSystemPlannedCodeTests
{
  private static readonly ItemId OrdersId = ItemId.Parse("orders");
  private static readonly ItemId ApiId = ItemId.Parse("api");
  private static readonly CodeOwner Api = CodeOwner.ForBuildUnit(OrdersId, ApiId);
  private static readonly CodeKey ShopOrders = CodeKey.Parse("N:Shop.Orders");
  private static readonly CodeKey Order = CodeKey.Parse("T:Shop.Orders.Order");
  private static readonly IReadOnlyDictionary<string, string> NoDetails = new Dictionary<string, string>();

  [Fact]
  public void AddPlannedCodeNode_UnderAMissingParent_Throws()
  {
    // Given
    SoftwareSystem system = SystemWithApiCode();

    // When
    DomainRuleException exception = Assert.Throws<DomainRuleException>(
      () => system.AddPlannedCodeNode(Api, CodeKey.Parse("N:Gone"), CodeKey.Parse("T:Gone.Invoice"), CodeNodeKind.Type, "«class»", "Invoice", null, NoDetails));

    // Then
    Assert.Contains("N:Gone", exception.Message);
  }

  [Fact]
  public void AddPlannedCodeNode_WithATakenKey_Throws()
  {
    // Given
    SoftwareSystem system = SystemWithApiCode();

    // When
    DomainRuleException exception = Assert.Throws<DomainRuleException>(
      () => system.AddPlannedCodeNode(Api, ShopOrders, Order, CodeNodeKind.Type, "«class»", "Order", null, NoDetails));

    // Then
    Assert.Contains(Order.Value, exception.Message);
  }

  [Fact]
  public void AddPlannedCodeNode_OfAKindThatDoesNotFitTheParent_Throws()
  {
    // Given
    SoftwareSystem system = SystemWithApiCode();

    // When
    DomainRuleException memberAtTop = Assert.Throws<DomainRuleException>(
      () => system.AddPlannedCodeNode(Api, null, CodeKey.Parse("M:Pay"), CodeNodeKind.Member, "«method»", "Pay", null, NoDetails));
    DomainRuleException namespaceInType = Assert.Throws<DomainRuleException>(
      () => system.AddPlannedCodeNode(Api, Order, CodeKey.Parse("N:Inner"), CodeNodeKind.Namespace, "«namespace»", "Inner", null, NoDetails));

    // Then
    Assert.Contains("member", memberAtTop.Message);
    Assert.Contains("namespace", namespaceInType.Message);
  }

  [Fact]
  public void AddPlannedCodeNode_KeepsItsDescriptionAndDetails()
  {
    // Given
    SoftwareSystem system = SystemWithApiCode();
    Dictionary<string, string> details = new Dictionary<string, string> { ["parameters"] = "int amount" };

    // When
    system.AddPlannedCodeNode(Api, Order, CodeKey.Parse("M:Shop.Orders.Order.Pay(System.Int32)"), CodeNodeKind.Member, "«method»", "Pay", "Takes money", details);

    // Then
    CodeNode pay = system.CodeNodeOf(Api, CodeKey.Parse("M:Shop.Orders.Order.Pay(System.Int32)"))!;
    Assert.Equal(Order, pay.NamespaceParent);
    Assert.Equal("Takes money", pay.Description);
    Assert.Equal("int amount", pay.Details["parameters"]);
  }

  [Fact]
  public void MovePlannedCodeNode_ChangesItsParent()
  {
    // Given
    SoftwareSystem system = SystemWithApiCode();

    // When
    system.MovePlannedCodeNode(Api, Order, Api, CodeKey.Parse("N:Shop"));

    // Then
    CodeNode moved = system.CodeNodeOf(Api, Order)!;
    Assert.Equal(CodeKey.Parse("N:Shop"), moved.NamespaceParent);
  }

  [Fact]
  public void AddPlannedCodeLink_ThatPairsNoPoints_Throws()
  {
    // Given
    SoftwareSystem system = SystemWithApiCode();
    LinkEnd save = LinkEnd.ForCode(ItemKind.Member, Api, CodeKey.Parse("M:Shop.Orders.Order.Save"));
    LinkEnd run = LinkEnd.ForCode(ItemKind.Member, Api, CodeKey.Parse("M:Shop.Root.Run"));
    Integration wrongPattern = new Integration(save, IntegrationCatalog.ReferenceId, run, IntegrationCatalog.TargetId, IntegrationCatalog.InheritsId);
    Integration calls = new Integration(save, IntegrationCatalog.ReferenceId, run, IntegrationCatalog.TargetId, IntegrationCatalog.CallsId);

    // When
    Assert.Throws<DomainRuleException>(() => system.AddPlannedCodeLink(wrongPattern));
    system.AddPlannedCodeLink(calls);

    // Then
    Assert.Contains(system.AllLinks(), link => link == calls);
  }

  [Fact]
  public void PlannedCodeLinkTargetsFor_TargetCalledInCode_IsRefusedAsAlreadyLinked()
  {
    // Given
    LinkEnd save = LinkEnd.ForCode(ItemKind.Member, Api, CodeKey.Parse("M:Shop.Orders.Order.Save"));
    LinkEnd run = LinkEnd.ForCode(ItemKind.Member, Api, CodeKey.Parse("M:Shop.Root.Run"));
    Integration foundInCode = new Integration(save, IntegrationCatalog.ReferenceId, run, IntegrationCatalog.TargetId, IntegrationCatalog.CallsId, true);
    SoftwareSystem system = SystemWithApiCode(foundInCode);

    // When
    LinkTargets targets = system.PlannedCodeLinkTargetsFor(save, IntegrationCatalog.ReferenceId);

    // Then
    LinkVerdict verdict = targets.CodeVerdicts![run];
    Assert.Null(verdict.Pair);
    Assert.Equal(SoftwareSystem.AlreadyLinkedReason, verdict.RefusedReason);
  }

  [Fact]
  public void PlannedCodeLinkTargetsFor_GivesAVerdictForEveryOtherTypeAndMember()
  {
    // Given
    SoftwareSystem system = SystemWithApiCode();
    CodeNode client = new CodeNode(CodeKey.Parse("T:Stripe.Client"), CodeNodeKind.Type, "«class»", "Client", null, null);
    CodeNode pay = new CodeNode(CodeKey.Parse("M:Stripe.Client.Pay"), CodeNodeKind.Member, "«method»", "Pay()", client.Key, client.Key);
    system.SetExternalPackages(new[] { new ExternalPackage("Stripe.net", "45.0.0", false, new[] { client, pay }) });
    CodeOwner stripe = CodeOwner.ForPackage("stripe.net@45.0.0");
    LinkEnd save = LinkEnd.ForCode(ItemKind.Member, Api, CodeKey.Parse("M:Shop.Orders.Order.Save"));

    // When
    LinkTargets targets = system.PlannedCodeLinkTargetsFor(save, IntegrationCatalog.ReferenceId);

    // Then
    IReadOnlyDictionary<LinkEnd, LinkVerdict> verdicts = targets.CodeVerdicts!;
    Assert.DoesNotContain(save, verdicts.Keys);
    Assert.Contains(LinkEnd.ForCode(ItemKind.Type, Api, Order), verdicts.Keys);
    Assert.Contains(LinkEnd.ForCode(ItemKind.Member, Api, CodeKey.Parse("M:Shop.Root.Run")), verdicts.Keys);
    Assert.Contains(LinkEnd.ForCode(ItemKind.Type, stripe, client.Key), verdicts.Keys);
    Assert.Contains(LinkEnd.ForCode(ItemKind.Member, stripe, pay.Key), verdicts.Keys);
    Assert.Equal(7, verdicts.Count);
    Assert.All(verdicts.Values, verdict => Assert.True(verdict.Pair is not null || verdict.RefusedReason == SoftwareSystem.NoPairReason));
    Assert.Contains(verdicts.Values, verdict => verdict.Pair is not null);
  }

  [Fact]
  public void AddPlannedPackage_AddsIt()
  {
    // Given
    SoftwareSystem system = SystemWithApiCode();

    // When
    system.AddPlannedPackage("Stripe.net", "45.0.0");

    // Then
    ExternalPackage package = Assert.Single(system.ExternalPackages);
    Assert.Equal("stripe.net@45.0.0", package.Key);
    Assert.False(package.IsPlatform);
    Assert.Throws<DomainRuleException>(() => system.AddPlannedPackage("stripe.net", "45.0.0"));
  }

  [Fact]
  public void MoveBuildUnit_ToAnotherComponent_MovesItWithItsCode()
  {
    // Given
    ItemId billingId = ItemId.Parse("billing");
    LinkEnd save = LinkEnd.ForCode(ItemKind.Member, Api, CodeKey.Parse("M:Shop.Orders.Order.Save"));
    LinkEnd run = LinkEnd.ForCode(ItemKind.Member, Api, CodeKey.Parse("M:Shop.Root.Run"));
    Integration calls = new Integration(save, IntegrationCatalog.ReferenceId, run, IntegrationCatalog.TargetId, IntegrationCatalog.CallsId);
    SoftwareSystem system = SystemWithApiCode(calls);
    system.AddComponent(billingId, "Billing", null);
    CodeOwner movedApi = CodeOwner.ForBuildUnit(billingId, ApiId);

    // When
    system.MoveBuildUnit(OrdersId, ApiId, billingId);

    // Then
    Assert.DoesNotContain(system.ComponentWithId(OrdersId).BuildUnits, buildUnit => buildUnit.Id == ApiId);
    BuildUnit api = system.BuildUnitWithId(billingId, ApiId);
    Assert.Equal(billingId, api.ComponentId);
    Assert.NotNull(system.CodeNodeOf(movedApi, Order));
    Integration link = Assert.Single(api.Code!.Links);
    Assert.Equal(movedApi, link.Source.CodeOwner);
    Assert.Equal(movedApi, link.Target.CodeOwner);
  }
  [Fact]
  public void AddPlannedCodeLink_FromANodeInAPackage_IsKeptInThePackagesLinks()
  {
    // Given
    SoftwareSystem system = CodeMoveSystems.Shop();
    system.SetExternalPackages(new[] { JsonWithAWriter(Array.Empty<Integration>()) });
    Integration writeCallsFormat = Calls(CodeMoveSystems.JsonOwner, "M:Json.Writer.Write", CodeMoveSystems.WebOwner, CodeMoveSystems.Format.Value, ItemKind.Member);

    // When
    system.AddPlannedCodeLink(writeCallsFormat);

    // Then
    Assert.Equal(new[] { writeCallsFormat }, system.ExternalPackages[0].Links);
  }

  [Fact]
  public void AllLinks_IncludesPackageLinks()
  {
    // Given
    Integration writeCallsFormat = Calls(CodeMoveSystems.JsonOwner, "M:Json.Writer.Write", CodeMoveSystems.WebOwner, CodeMoveSystems.Format.Value, ItemKind.Member);
    SoftwareSystem system = CodeMoveSystems.Shop();
    system.SetExternalPackages(new[] { JsonWithAWriter(new[] { writeCallsFormat }) });

    // When
    IEnumerable<Integration> links = system.AllLinks();

    // Then
    Assert.Contains(writeCallsFormat, links);
  }

  // The Json package with a Writer type and its Write method, and these links from its code.
  private static ExternalPackage JsonWithAWriter(IReadOnlyList<Integration> links)
  {
    CodeNode[] nodes =
    {
      Node("N:Json", CodeNodeKind.Namespace, "«namespace»", "Json", null, null),
      Node("T:Json.Writer", CodeNodeKind.Type, "«class»", "Writer", "N:Json", null),
      Node("M:Json.Writer.Write", CodeNodeKind.Member, "«method»", "Write()", "T:Json.Writer", "T:Json.Writer"),
    };

    return new ExternalPackage("Json", "1.0.0", false, Array.Empty<CodeNode>()).WithCode(nodes, links);
  }
}
