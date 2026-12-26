using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;
using static VizArchitect.App.Desktop.Tests.ViewModels.ChangeTrees;

namespace VizArchitect.App.Desktop.Tests.ViewModels;

public class PlanChangeLayoutTests
{
  [Fact]
  public void Structured_KeepsTreeAsIs()
  {
    // Given
    IReadOnlyList<PlanChangeDto> tree = ChangeTrees.RequestExample();

    // When
    IReadOnlyList<PlanChangeLine> lines = PlanChangeLayout.Lay(tree, ChangeListViewMode.Structured);

    // Then
    Assert.Equal(Shape(tree), Shape(lines));
    Assert.All(Flattened(lines), line => Assert.Null(line.Path));
  }

  [Fact]
  public void Compact_FoldsRequestExample()
  {
    // Given
    IReadOnlyList<PlanChangeDto> tree = RequestExample();

    // When
    IReadOnlyList<PlanChangeLine> lines = PlanChangeLayout.Lay(tree, ChangeListViewMode.Compact);

    // Then
    string[] expected =
    {
      "MiRead",
      " MiRead.Core",
      "  Core (API#MiRead/Api/)",
      "   SomeClass",
      "   ClassroomsController (Endpoints/Classrooms/)",
      " MiRead.Tests",
      "  Authentication (MiRead.Api.Common#MiRead/Api/Common/)",
      "   AuthenticationConfiguration",
      "   MiCredentialsSignIn",
    };
    Assert.Equal(expected, Shape(lines));
  }

  [Fact]
  public void Compact_FoldsRegionsIntoTheNodeInThem()
  {
    // Given
    CodeBoxRef billing = CodeBoxRef.ForOwner(CodeOwnerRef.ForComponent(ItemId.Parse("billing")));
    PlanChangeDto placement = ChangeTrees.Entry(PlanItemRef.ForRegionPlacement(billing), "Billing", "«component»", true);
    PlanChangeDto inner = ChangeTrees.Entry(PlanItemRef.ForRegion(ItemId.Parse("inner")), "Inner", "«region»", false, placement);
    PlanChangeDto outer = ChangeTrees.Entry(PlanItemRef.ForRegion(ItemId.Parse("outer")), "Outer", "«region»", false, inner);

    // When
    IReadOnlyList<PlanChangeLine> lines = PlanChangeLayout.Lay(new[] { outer }, ChangeListViewMode.Compact);

    // Then
    PlanChangeLine line = Assert.Single(lines);
    Assert.Equal(placement, line.Change);
    Assert.Equal("Outer/Inner/", line.Path);
  }

  [Fact]
  public void Compact_DoesNotFoldIntoOwnChange()
  {
    // Given
    PlanChangeDto type = Code(ItemKind.Type, ApiOwner, "T:Renamed.Inner.Type", "Type", "«class»", true);
    PlanChangeDto inner = Namespace(ApiOwner, "Renamed.Inner", "Inner", type);
    PlanChangeDto renamed = Namespace(ApiOwner, "Renamed", "Renamed", inner) with { IsOwnChange = true };
    PlanChangeDto unit = BuildUnit(CoreComponentId, "api", "API", renamed);
    IReadOnlyList<PlanChangeDto> tree = new[] { ChangeTrees.System(Component(CoreComponentId, "MiRead.Core", unit)) };

    // When
    IReadOnlyList<PlanChangeLine> lines = PlanChangeLayout.Lay(tree, ChangeListViewMode.Compact);

    // Then
    string[] expected =
    {
      "MiRead",
      " MiRead.Core",
      "  Renamed (API#)",
      "   Type (Inner/)",
    };
    Assert.Equal(expected, Shape(lines));
  }

  [Fact]
  public void Compact_KeepsSystemComponentsMethodsStepsLinksExternalSystems()
  {
    // Given
    PlanChangeDto ownUnit = BuildUnit(CoreComponentId, "api", "API") with { IsOwnChange = true };
    PlanChangeDto step = Entry(PlanItemRef.ForFlowStep(RunBox, "p1"), "Load()", "«member use»", true);
    PlanChangeDto run = Code(ItemKind.Member, CommonOwner, RunKey, "Run", "«method»", false, step);
    PlanChangeDto checkout = Code(ItemKind.Type, CommonOwner, "T:Shop.Checkout", "Checkout", "«class»", false, run);
    PlanChangeDto shop = Namespace(CommonOwner, "Shop", "Shop", checkout);
    PlanChangeDto link = Entry(PlanItemRef.ForLink(CheckoutCallsStore()), "Checkout → Store", "«link»", true);
    PlanChangeDto web = Namespace(CommonOwner, "Web", "Web", link);
    PlanChangeDto commonUnit = BuildUnit(TestsComponentId, "common", "Common", shop, web);
    PlanChangeDto ownType = Code(ItemKind.Type, CodeOwnerRef.ForPackage(JsonKey), "T:Json.Reader", "Reader", "«class»", true);
    PlanChangeDto packageNamespace = Code(ItemKind.Namespace, CodeOwnerRef.ForPackage(JsonKey), "N:Json", "Json", "«namespace»", false, ownType);
    PlanChangeDto package = PlanChangePathTests.Package(JsonKey, "Newtonsoft.Json", packageNamespace);
    PlanChangeDto group = Entry(PlanItemRef.ForPackageGroup(ItemId.Parse("serializers")), "Serializers", "«package group»", false, package);
    PlanChangeDto bank = Entry(PlanItemRef.ForExternalSystem(ItemId.Parse("bank")), "Bank", "«external system»", true);

    PlanChangeDto system = ChangeTrees.System(
      Component(CoreComponentId, "MiRead.Core", ownUnit),
      Component(TestsComponentId, "MiRead.Tests", commonUnit),
      group,
      bank);

    // When
    IReadOnlyList<PlanChangeLine> lines = PlanChangeLayout.Lay(new[] { system }, ChangeListViewMode.Compact);

    // Then
    string[] expected =
    {
      "MiRead",
      " MiRead.Core",
      "  API",
      " MiRead.Tests",
      "  Common",
      "   Checkout (Shop/)",
      "    Run",
      "     Load()",
      "   Web",
      "    Checkout → Store",
      " Reader (Serializers/Newtonsoft.Json#Json/)",
      " Bank",
    };
    Assert.Equal(expected, Shape(lines));
  }

  [Fact]
  public void Compact_KeepsTreeOrderAndLastEntrysNote()
  {
    // Given
    PlanStatusDto flagged = new PlanStatusDto(new[] { PlanStatus.Renamed }, "Its namespace is gone.");
    PlanChangeDto renamedType = Code(ItemKind.Type, ApiOwner, "T:Orders.Order", "Order", "«class»", true) with { What = "renamed from Sale", Status = flagged };
    PlanChangeDto orders = Namespace(ApiOwner, "Orders", "Orders", renamedType);
    PlanChangeDto first = BuildUnit(CoreComponentId, "a", "A") with { IsOwnChange = true };
    PlanChangeDto middle = BuildUnit(CoreComponentId, "api", "API", orders);
    PlanChangeDto last = BuildUnit(CoreComponentId, "z", "Z") with { IsOwnChange = true };
    PlanChangeDto component = Component(CoreComponentId, "MiRead.Core", first, middle, last);

    // When
    IReadOnlyList<PlanChangeLine> lines = PlanChangeLayout.Lay(new[] { ChangeTrees.System(component) }, ChangeListViewMode.Compact);

    // Then
    IReadOnlyList<PlanChangeLine> units = lines[0].Children[0].Children;
    Assert.Equal(new[] { "A", "Order", "Z" }, units.Select(line => line.Change.Name));
    PlanChangeLine folded = units[1];
    Assert.Equal("API#Orders/", folded.Path);
    Assert.Equal("renamed from Sale", folded.Change.What);
    Assert.Equal("Its namespace is gone.", folded.Change.Status.Problem);
  }

  [Fact]
  public void Minimal_ListsOwnChangesFlatInTreeOrder()
  {
    // Given
    IReadOnlyList<PlanChangeDto> tree = RequestExample();

    // When
    IReadOnlyList<PlanChangeLine> lines = PlanChangeLayout.Lay(tree, ChangeListViewMode.Minimal);

    // Then
    string[] expected =
    {
      "SomeClass (MiRead.Core/API#MiRead/Api/Core/)",
      "ClassroomsController (MiRead.Core/API#MiRead/Api/Core/Endpoints/Classrooms/)",
      "AuthenticationConfiguration (MiRead.Tests/MiRead.Api.Common#MiRead/Api/Common/Authentication/)",
      "MiCredentialsSignIn (MiRead.Tests/MiRead.Api.Common#MiRead/Api/Common/Authentication/)",
    };
    Assert.Equal(expected, Shape(lines));
  }

  [Fact]
  public void Minimal_PathsForStepsLinksAndTopItems()
  {
    // Given
    PlanChangeDto step = Entry(PlanItemRef.ForFlowStep(RunBox, "p1"), "Load()", "«member use»", true);
    PlanChangeDto run = Code(ItemKind.Member, CommonOwner, RunKey, "Run", "«method»", false, step);
    PlanChangeDto checkout = Code(ItemKind.Type, CommonOwner, "T:Shop.Checkout", "Checkout", "«class»", false, run);
    PlanChangeDto shop = Namespace(CommonOwner, "Shop", "Shop", checkout);
    PlanChangeDto link = Entry(PlanItemRef.ForLink(CheckoutCallsStore()), "Checkout → Store", "«link»", true);
    PlanChangeDto web = Namespace(CommonOwner, "Web", "Web", link);
    PlanChangeDto commonUnit = BuildUnit(TestsComponentId, "common", "Common", shop, web);
    PlanChangeDto renamedComponent = Component(TestsComponentId, "MiRead.Tests", commonUnit) with { IsOwnChange = true };
    PlanChangeDto bank = Entry(PlanItemRef.ForExternalSystem(ItemId.Parse("bank")), "Bank", "«external system»", true);

    // When
    IReadOnlyList<PlanChangeLine> lines = PlanChangeLayout.Lay(new[] { ChangeTrees.System(renamedComponent, bank) }, ChangeListViewMode.Minimal);

    // Then
    string[] expected =
    {
      "MiRead.Tests",
      "Load() (MiRead.Tests/Common#Shop/Checkout.Run)",
      "Checkout → Store (MiRead.Tests/Common#Web/)",
      "Bank",
    };
    Assert.Equal(expected, Shape(lines));
  }

  private const string RunKey = "M:Shop.Checkout.Run";
  private const string JsonKey = "json@1";

  private static readonly CodeBoxRef RunBox = CodeBoxRef.ForNode(CommonOwner, CodeKey.Parse(RunKey));

  private static IntegrationRef CheckoutCallsStore()
  {
    LinkEndRef checkout = LinkEndRef.ForCode(ItemKind.Type, CommonOwner, CodeKey.Parse("T:Web.Checkout"));
    LinkEndRef store = LinkEndRef.ForCode(ItemKind.Type, CommonOwner, CodeKey.Parse("T:Web.Store"));
    return new IntegrationRef(checkout, ItemId.Parse("reference"), store, ItemId.Parse("target"), ItemId.Parse("calls"));
  }

  // Each entry's name, indented by its depth, in order.
  private static List<string> Shape(IEnumerable<PlanChangeDto> entries, int depth = 0)
  {
    return entries.SelectMany(entry => Shape(entry.Children, depth + 1).Prepend(new string(' ', depth) + entry.Name)).ToList();
  }

  // Each line's name and path, indented by its depth, in order.
  private static List<string> Shape(IEnumerable<PlanChangeLine> lines, int depth = 0)
  {
    return lines.SelectMany(line => Shape(line.Children, depth + 1).Prepend(new string(' ', depth) + TextOf(line))).ToList();
  }

  private static string TextOf(PlanChangeLine line)
  {
    if (line.Path is null)
    {
      return line.Change.Name;
    }

    return line.Change.Name + " (" + line.Path + ")";
  }

  private static List<PlanChangeLine> Flattened(IEnumerable<PlanChangeLine> lines)
  {
    return lines.SelectMany(line => Flattened(line.Children).Prepend(line)).ToList();
  }
}
