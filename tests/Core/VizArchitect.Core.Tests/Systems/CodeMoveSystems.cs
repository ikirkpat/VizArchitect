using VizArchitect.Core.Systems;
using VizArchitect.Core.Systems.Integrations;
using VizArchitect.Domain.Common;
using static VizArchitect.Core.Tests.CodeMaps.CodeMapBuilderTests;

namespace VizArchitect.Core.Tests.Systems;

/// <summary>
/// A shop with three build units to move code between: Web and Domain in the Orders component, and
/// Pay in the Billing component, plus the Json package. Web's page calls Domain's order (Web
/// depends on Domain, with a saved package reference), and Pay's invoice calls Web's helper (Pay
/// depends on Web, with a "source reference" found in code). Web's page's flow uses the order's
/// Place.
/// </summary>
internal static class CodeMoveSystems
{
  internal static readonly ItemId OrdersId = ItemId.Parse("orders");
  internal static readonly ItemId BillingId = ItemId.Parse("billing");
  internal static readonly ItemId WebId = ItemId.Parse("web");
  internal static readonly ItemId DomainId = ItemId.Parse("domain");
  internal static readonly ItemId PayId = ItemId.Parse("pay");
  internal static readonly BuildUnitKey WebUnit = new BuildUnitKey(OrdersId, WebId);
  internal static readonly BuildUnitKey DomainUnit = new BuildUnitKey(OrdersId, DomainId);
  internal static readonly BuildUnitKey PayUnit = new BuildUnitKey(BillingId, PayId);
  internal static readonly CodeOwner WebOwner = CodeOwner.ForBuildUnit(OrdersId, WebId);
  internal static readonly CodeOwner DomainOwner = CodeOwner.ForBuildUnit(OrdersId, DomainId);
  internal static readonly CodeOwner PayOwner = CodeOwner.ForBuildUnit(BillingId, PayId);
  internal static readonly CodeOwner JsonOwner = CodeOwner.ForPackage("json@1.0.0");

  internal static readonly CodeKey WebNamespace = CodeKey.Parse("N:Web");
  internal static readonly CodeKey Page = CodeKey.Parse("T:Web.Page");
  internal static readonly CodeKey Show = CodeKey.Parse("M:Web.Page.Show");
  internal static readonly CodeKey Helper = CodeKey.Parse("T:Web.Helper");
  internal static readonly CodeKey Format = CodeKey.Parse("M:Web.Helper.Format");
  internal static readonly CodeKey DomainNamespace = CodeKey.Parse("N:Domain");
  internal static readonly CodeKey Order = CodeKey.Parse("T:Domain.Order");
  internal static readonly CodeKey Place = CodeKey.Parse("M:Domain.Order.Place");
  internal static readonly CodeKey DomainHelper = CodeKey.Parse("T:Domain.Helper");
  internal static readonly CodeKey PayNamespace = CodeKey.Parse("N:Pay");
  internal static readonly CodeKey Invoice = CodeKey.Parse("T:Pay.Invoice");
  internal static readonly CodeKey Send = CodeKey.Parse("M:Pay.Invoice.Send");
  internal static readonly CodeKey JsonNamespace = CodeKey.Parse("N:Json");

  internal static readonly string ShowCallsPlaceKey = "show-place";

  private static readonly DateTimeOffset GeneratedAt = new DateTimeOffset(2026, 12, 10, 9, 0, 0, TimeSpan.Zero);

  /// <summary>The shop, as its code was read.</summary>
  internal static SoftwareSystem Shop()
  {
    SoftwareSystem system = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);
    system.AddComponent(OrdersId, "Orders", null);
    system.AddComponent(BillingId, "Billing", null);
    system.AddBuildUnit(OrdersId, WebId, "Web", null, null);
    system.AddBuildUnit(OrdersId, DomainId, "Domain", null, null);
    system.AddBuildUnit(BillingId, PayId, "Pay", null, null);

    system.SetBuildUnitCode(OrdersId, WebId, WebCode());
    system.SetBuildUnitCode(OrdersId, DomainId, DomainCode());
    system.SetBuildUnitCode(BillingId, PayId, PayCode());
    system.SetExternalPackages(new[] { JsonPackage() });

    system.AddIntegration(SavedReference(WebUnit, DomainUnit));
    system.ReplaceCodeSourceReferences(EndOf(PayUnit), new[] { EndOf(WebUnit) });
    return system;
  }

  /// <summary>A "package reference" between two build units, as a hand-made link.</summary>
  internal static Integration SavedReference(BuildUnitKey from, BuildUnitKey to)
  {
    LinkEnd source = EndOf(from);
    LinkEnd target = EndOf(to);
    return new Integration(source, IntegrationCatalog.SourceReferenceId, target, IntegrationCatalog.SourceCodeId, IntegrationCatalog.PackageReferenceId);
  }

  /// <summary>A build unit as a link end.</summary>
  internal static LinkEnd EndOf(BuildUnitKey buildUnit) => LinkEnd.ForBuildUnit(buildUnit.ComponentId, buildUnit.Id);

  /// <summary>Web's page's Show calls Domain's order's Place.</summary>
  internal static Integration ShowCallsPlace() => Calls(WebOwner, Show.Value, DomainOwner, Place.Value, ItemKind.Member);

  /// <summary>Pay's invoice's Send calls Web's helper's Format.</summary>
  internal static Integration SendCallsFormat() => Calls(PayOwner, Send.Value, WebOwner, Format.Value, ItemKind.Member);

  private static BuildUnitCode WebCode()
  {
    LinkEnd place = LinkEnd.ForCode(ItemKind.Member, DomainOwner, Place);
    MethodFlow showFlow = new MethodFlow(new[] { FlowStep.ForMemberUse(ShowCallsPlaceKey, place, 3) });
    CodeNode[] nodes =
    {
      Node(WebNamespace.Value, CodeNodeKind.Namespace, "«namespace»", "Web", null, null),
      Node(Page.Value, CodeNodeKind.Type, "«class»", "Page", WebNamespace.Value, null),
      new CodeNode(Show, CodeNodeKind.Member, "«method»", "Show()", Page, Page, flow: showFlow),
      Node(Helper.Value, CodeNodeKind.Type, "«class»", "Helper", WebNamespace.Value, null),
      Node(Format.Value, CodeNodeKind.Member, "«method»", "Format()", Helper.Value, Helper.Value),
    };

    return new BuildUnitCode(GeneratedAt, null, nodes, new[] { ShowCallsPlace() }, true);
  }

  private static BuildUnitCode DomainCode()
  {
    CodeNode[] nodes =
    {
      Node(DomainNamespace.Value, CodeNodeKind.Namespace, "«namespace»", "Domain", null, null),
      Node(Order.Value, CodeNodeKind.Type, "«class»", "Order", DomainNamespace.Value, null),
      Node(Place.Value, CodeNodeKind.Member, "«method»", "Place()", Order.Value, Order.Value),
      Node(DomainHelper.Value, CodeNodeKind.Type, "«class»", "Helper", DomainNamespace.Value, null),
    };

    return new BuildUnitCode(GeneratedAt, null, nodes, Array.Empty<Integration>(), true);
  }

  private static BuildUnitCode PayCode()
  {
    CodeNode[] nodes =
    {
      Node(PayNamespace.Value, CodeNodeKind.Namespace, "«namespace»", "Pay", null, null),
      Node(Invoice.Value, CodeNodeKind.Type, "«class»", "Invoice", PayNamespace.Value, null),
      Node(Send.Value, CodeNodeKind.Member, "«method»", "Send()", Invoice.Value, Invoice.Value),
    };

    return new BuildUnitCode(GeneratedAt, null, nodes, new[] { SendCallsFormat() }, true);
  }

  private static ExternalPackage JsonPackage()
  {
    CodeNode[] nodes = { Node(JsonNamespace.Value, CodeNodeKind.Namespace, "«namespace»", "Json", null, null) };
    return new ExternalPackage("Json", "1.0.0", false, nodes);
  }
}
