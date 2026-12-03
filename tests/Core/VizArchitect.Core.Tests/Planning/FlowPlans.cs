using VizArchitect.Core.Systems;
using VizArchitect.Core.Systems.Integrations;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Tests.Planning;

/// <summary>
/// A shop whose Service.Run method's flow uses Service.Save once and then returns, for tests of
/// planned flow changes. The code has the "calls" link from Run to Save its flow implies; Load is
/// a member no flow uses yet.
/// </summary>
internal static class FlowPlans
{
  internal static readonly ItemId OrdersId = ItemId.Parse("orders");
  internal static readonly ItemId ApiId = ItemId.Parse("api");
  internal static readonly CodeOwner Api = CodeOwner.ForBuildUnit(OrdersId, ApiId);
  internal static readonly CodeKey ServiceKey = CodeKey.Parse("T:Shop.Service");
  internal static readonly CodeKey RunKey = CodeKey.Parse("M:Shop.Service.Run");
  internal static readonly LinkEnd Run = LinkEnd.ForCode(ItemKind.Member, Api, RunKey);
  internal static readonly LinkEnd Save = LinkEnd.ForCode(ItemKind.Member, Api, CodeKey.Parse("M:Shop.Service.Save"));
  internal static readonly LinkEnd Load = LinkEnd.ForCode(ItemKind.Member, Api, CodeKey.Parse("M:Shop.Service.Load"));

  private static readonly DateTimeOffset GeneratedAt = new DateTimeOffset(2026, 12, 3, 10, 0, 0, TimeSpan.Zero);

  internal static SoftwareSystem Shop()
  {
    SoftwareSystem system = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);
    system.AddComponent(OrdersId, "Orders", null);
    system.AddBuildUnit(OrdersId, ApiId, "Orders API", null, null);

    MethodFlow flow = new MethodFlow(new[] { FlowStep.ForMemberUse("0", Save, 10), FlowStep.ForExit("1", "return", 11) });
    CodeNode[] nodes =
    {
      new CodeNode(ServiceKey, CodeNodeKind.Type, "«class»", "Service", null, null),
      new CodeNode(RunKey, CodeNodeKind.Member, "«method»", "Run()", ServiceKey, ServiceKey, flow: flow),
      new CodeNode(Save.CodeKey!, CodeNodeKind.Member, "«method»", "Save()", ServiceKey, ServiceKey),
      new CodeNode(Load.CodeKey!, CodeNodeKind.Member, "«method»", "Load()", ServiceKey, ServiceKey),
    };
    Integration[] links = { Calls(Run, Save) with { IsFromCode = true } };
    system.SetBuildUnitCode(OrdersId, ApiId, new BuildUnitCode(GeneratedAt, null, nodes, links, true));
    return system;
  }

  internal static Integration Calls(LinkEnd source, LinkEnd target)
  {
    return new Integration(source, IntegrationCatalog.ReferenceId, target, IntegrationCatalog.TargetId, IntegrationCatalog.CallsId);
  }
}
