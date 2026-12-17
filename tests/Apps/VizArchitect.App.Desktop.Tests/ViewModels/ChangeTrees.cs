using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.Tests.ViewModels;

/// <summary>
/// Change list entries for layout tests, and the change tree from request 029's example: MiRead
/// holds MiRead.Core (API › MiRead › Api › Core, with the new SomeClass and Endpoints › Classrooms ›
/// ClassroomsController) and MiRead.Tests (MiRead.Api.Common › MiRead › Api › Common ›
/// Authentication, with AuthenticationConfiguration and MiCredentialsSignIn).
/// </summary>
internal static class ChangeTrees
{
  internal static readonly ItemId SystemId = ItemId.Parse("miread");
  internal static readonly ItemId CoreComponentId = ItemId.Parse("miread-core");
  internal static readonly ItemId TestsComponentId = ItemId.Parse("miread-tests");
  internal static readonly CodeOwnerRef ApiOwner = CodeOwnerRef.ForBuildUnit(CoreComponentId, ItemId.Parse("api"));
  internal static readonly CodeOwnerRef CommonOwner = CodeOwnerRef.ForBuildUnit(TestsComponentId, ItemId.Parse("common"));

  private static readonly PlanStatusDto Modified = new PlanStatusDto(new[] { PlanStatus.Modified }, null);
  private static readonly PlanStatusDto New = new PlanStatusDto(new[] { PlanStatus.New }, null);

  /// <summary>The request's example tree, as Core gives it: one system entry.</summary>
  internal static IReadOnlyList<PlanChangeDto> RequestExample()
  {
    PlanChangeDto someClass = Code(ItemKind.Type, ApiOwner, "T:MiRead.Api.Core.SomeClass", "SomeClass", "«class»", isOwnChange: true) with { Status = New };
    PlanChangeDto controller = Code(ItemKind.Type, ApiOwner, "T:MiRead.Api.Core.Endpoints.Classrooms.ClassroomsController", "ClassroomsController", "«class»", isOwnChange: true);
    PlanChangeDto classrooms = Namespace(ApiOwner, "MiRead.Api.Core.Endpoints.Classrooms", "Classrooms", controller);
    PlanChangeDto endpoints = Namespace(ApiOwner, "MiRead.Api.Core.Endpoints", "Endpoints", classrooms);
    PlanChangeDto core = Namespace(ApiOwner, "MiRead.Api.Core", "Core", someClass, endpoints);
    PlanChangeDto coreApi = Namespace(ApiOwner, "MiRead.Api", "Api", core);
    PlanChangeDto coreMiRead = Namespace(ApiOwner, "MiRead", "MiRead", coreApi);
    PlanChangeDto api = BuildUnit(CoreComponentId, "api", "API", coreMiRead);
    PlanChangeDto coreComponent = Component(CoreComponentId, "MiRead.Core", api);

    PlanChangeDto configuration = Code(ItemKind.Type, CommonOwner, "T:MiRead.Api.Common.Authentication.AuthenticationConfiguration", "AuthenticationConfiguration", "«class»", isOwnChange: true);
    PlanChangeDto signIn = Code(ItemKind.Type, CommonOwner, "T:MiRead.Api.Common.Authentication.MiCredentialsSignIn", "MiCredentialsSignIn", "«static class»", isOwnChange: true);
    PlanChangeDto authentication = Namespace(CommonOwner, "MiRead.Api.Common.Authentication", "Authentication", configuration, signIn);
    PlanChangeDto common = Namespace(CommonOwner, "MiRead.Api.Common", "Common", authentication);
    PlanChangeDto commonApi = Namespace(CommonOwner, "MiRead.Api", "Api", common);
    PlanChangeDto commonMiRead = Namespace(CommonOwner, "MiRead", "MiRead", commonApi);
    PlanChangeDto commonUnit = BuildUnit(TestsComponentId, "common", "MiRead.Api.Common", commonMiRead);
    PlanChangeDto testsComponent = Component(TestsComponentId, "MiRead.Tests", commonUnit);

    return new[] { System(coreComponent, testsComponent) };
  }

  internal static PlanChangeDto System(params PlanChangeDto[] children)
  {
    return Entry(PlanItemRef.ForSystem(SystemId), "MiRead", "«system»", false, children);
  }

  internal static PlanChangeDto Component(ItemId id, string name, params PlanChangeDto[] children)
  {
    return Entry(PlanItemRef.ForComponent(id), name, "«component»", false, children);
  }

  internal static PlanChangeDto BuildUnit(ItemId componentId, string id, string name, params PlanChangeDto[] children)
  {
    PlanItemRef item = PlanItemRef.ForBuildUnit(componentId, ItemId.Parse(id));
    return Entry(item, name, "«build unit»", false, children);
  }

  internal static PlanChangeDto Namespace(CodeOwnerRef owner, string name, string shownName, params PlanChangeDto[] children)
  {
    return Code(ItemKind.Namespace, owner, "N:" + name, shownName, "«namespace»", false, children);
  }

  internal static PlanChangeDto Code(ItemKind kind, CodeOwnerRef owner, string key, string name, string kindLabel, bool isOwnChange, params PlanChangeDto[] children)
  {
    CodeBoxRef box = CodeBoxRef.ForNode(owner, CodeKey.Parse(key));
    PlanItemRef item = PlanItemRef.ForBox(kind, box);
    return Entry(item, name, kindLabel, isOwnChange, children);
  }

  internal static PlanChangeDto Entry(PlanItemRef item, string name, string kindLabel, bool isOwnChange, params PlanChangeDto[] children)
  {
    return new PlanChangeDto(item, name, kindLabel, Modified, null, null, null, children, null, isOwnChange);
  }
}
