using VizArchitect.Core.Planning;
using VizArchitect.Core.Systems;
using VizArchitect.Core.Systems.Integrations;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Tests.Planning;

/// <summary>
/// A shop for tests of what follows a plan's removals and signature changes. Its Orders API build
/// unit holds Checkout.Run, which calls Store.Load (its flow uses Load once, then returns) and the
/// json package's Reader.Read. Orders API is read by the "csharp" adapter, the one
/// <c>FakeCodePlanningHelp</c> helps, and has a saved package reference to Orders Core; Orders Web
/// is a build unit with no links.
/// </summary>
internal static class FollowPlans
{
  internal static readonly ItemId OrdersId = ItemId.Parse("orders");
  internal static readonly ItemId ApiId = ItemId.Parse("api");
  internal static readonly ItemId CoreId = ItemId.Parse("core");
  internal static readonly ItemId WebId = ItemId.Parse("web");
  internal static readonly ItemId CSharpId = ItemId.Parse("csharp");
  internal static readonly CodeOwner Api = CodeOwner.ForBuildUnit(OrdersId, ApiId);
  internal static readonly CodeOwner Web = CodeOwner.ForBuildUnit(OrdersId, WebId);
  internal static readonly string JsonKey = "json@1.0.0";
  internal static readonly CodeOwner Json = CodeOwner.ForPackage(JsonKey);

  internal static readonly CodeKey ShopKey = CodeKey.Parse("N:Shop");
  internal static readonly CodeKey CheckoutKey = CodeKey.Parse("T:Shop.Checkout");
  internal static readonly CodeKey RunKey = CodeKey.Parse("M:Shop.Checkout.Run");
  internal static readonly CodeKey StoreKey = CodeKey.Parse("T:Shop.Store");
  // The key FakeCodePlanningHelp makes for Load with no parameters, so an edit through the API
  // that puts Load back as the code has it gives back the code's key.
  internal static readonly CodeKey LoadKey = CodeKey.Parse("T:Shop.Store.Load");
  internal static readonly CodeKey ReaderKey = CodeKey.Parse("T:Json.Reader");
  internal static readonly CodeKey ReadKey = CodeKey.Parse("M:Json.Reader.Read");

  internal static readonly LinkEnd Run = LinkEnd.ForCode(ItemKind.Member, Api, RunKey);
  internal static readonly LinkEnd Load = LinkEnd.ForCode(ItemKind.Member, Api, LoadKey);
  internal static readonly LinkEnd Read = LinkEnd.ForCode(ItemKind.Member, Json, ReadKey);
  internal static readonly LinkEnd ApiUnit = LinkEnd.ForBuildUnit(OrdersId, ApiId);
  internal static readonly LinkEnd CoreUnit = LinkEnd.ForBuildUnit(OrdersId, CoreId);
  internal static readonly LinkEnd WebUnit = LinkEnd.ForBuildUnit(OrdersId, WebId);

  internal static readonly PlanItemRef Checkout = PlanItemRef.ForCode(ItemKind.Type, Api, CheckoutKey);
  internal static readonly PlanItemRef RunPlace = PlanItemRef.ForCode(ItemKind.Member, Api, RunKey);
  internal static readonly PlanItemRef Store = PlanItemRef.ForCode(ItemKind.Type, Api, StoreKey);
  internal static readonly PlanItemRef LoadPlace = PlanItemRef.ForCode(ItemKind.Member, Api, LoadKey);
  internal static readonly PlanItemRef JsonPackage = PlanItemRef.ForPackage(JsonKey);
  internal static readonly PlanItemRef ReadPlace = PlanItemRef.ForCode(ItemKind.Member, Json, ReadKey);
  internal static readonly PlanItemRef CoreBuildUnit = PlanItemRef.ForBuildUnit(OrdersId, CoreId);
  internal static readonly PlanItemRef ApiBuildUnit = PlanItemRef.ForBuildUnit(OrdersId, ApiId);

  /// <summary>The key of the step in Run's flow that uses Load.</summary>
  internal const string UsesLoadStepKey = "0";

  internal static readonly PlanItemRef UsesLoadStep = PlanItemRef.ForFlowStep(Api, RunKey, UsesLoadStepKey);

  private static readonly DateTimeOffset GeneratedAt = new DateTimeOffset(2026, 12, 15, 10, 0, 0, TimeSpan.Zero);

  internal static SoftwareSystem Shop()
  {
    SoftwareSystem system = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);
    system.AddComponent(OrdersId, "Orders", null);
    system.AddBuildUnit(OrdersId, ApiId, "Orders API", null, null, CSharpId);
    system.AddBuildUnit(OrdersId, CoreId, "Orders Core", null, null);
    system.AddBuildUnit(OrdersId, WebId, "Orders Web", null, null);
    system.AddIntegration(PackageReference(ApiUnit, CoreUnit));

    CodeNode[] packageNodes =
    {
      new CodeNode(ReaderKey, CodeNodeKind.Type, "«class»", "Reader", null, null),
      new CodeNode(ReadKey, CodeNodeKind.Member, "«method»", "Read()", ReaderKey, ReaderKey),
    };
    system.SetExternalPackages(new[] { new ExternalPackage("json", "1.0.0", false, packageNodes) });

    MethodFlow flow = new MethodFlow(new[] { FlowStep.ForMemberUse(UsesLoadStepKey, Load, 10), FlowStep.ForExit("1", "return", 11) });
    CodeNode[] nodes =
    {
      new CodeNode(ShopKey, CodeNodeKind.Namespace, "«namespace»", "Shop", null, null),
      new CodeNode(CheckoutKey, CodeNodeKind.Type, "«class»", "Checkout", ShopKey, null),
      new CodeNode(RunKey, CodeNodeKind.Member, "«method»", "Run()", CheckoutKey, CheckoutKey, flow: flow),
      new CodeNode(StoreKey, CodeNodeKind.Type, "«class»", "Store", ShopKey, null),
      new CodeNode(LoadKey, CodeNodeKind.Member, "«method»", "Load()", StoreKey, StoreKey),
    };
    Integration[] links =
    {
      RunCallsLoad() with { IsFromCode = true },
      Calls(Run, Read) with { IsFromCode = true },
    };
    system.SetBuildUnitCode(OrdersId, ApiId, new BuildUnitCode(GeneratedAt, null, nodes, links, true));
    return system;
  }

  internal static Integration RunCallsLoad() => Calls(Run, Load);

  internal static Integration Calls(LinkEnd source, LinkEnd target)
  {
    return new Integration(source, IntegrationCatalog.ReferenceId, target, IntegrationCatalog.TargetId, IntegrationCatalog.CallsId);
  }

  internal static Integration PackageReference(LinkEnd source, LinkEnd target)
  {
    return new Integration(source, IntegrationCatalog.PackageManagerId, target, IntegrationCatalog.PackageId, IntegrationCatalog.PackageReferenceId);
  }
}
