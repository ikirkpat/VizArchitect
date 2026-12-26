using VizArchitect.App.Desktop.Tests.Fakes;
using VizArchitect.App.Desktop.Map;
using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.Tests.Map;

public class BoxFoldingTests
{
  private static readonly IReadOnlySet<string> NoLineEnds = new HashSet<string>();

  [Fact]
  public void FoldedKeys_OpenBoxWhoseOnlyChildIsOpen_FoldsIt()
  {
    // Given
    MapBoxViewModel storage = NestedBoxLayoutTests.Expanded("N:Core.MiRead.Storage", NestedBoxLayoutTests.Leaf("T:MiReadContext"), NestedBoxLayoutTests.Leaf("T:User"));
    MapBoxViewModel miRead = NestedBoxLayoutTests.Expanded("N:Core.MiRead", storage);
    MapBoxViewModel core = NestedBoxLayoutTests.Expanded("N:Core", miRead);

    // When
    IReadOnlySet<string> folded = BoxFolding.FoldedKeys(new[] { core }, NoLineEnds);

    // Then
    Assert.Equal(new HashSet<string> { core.Key, miRead.Key }, folded);
  }

  [Fact]
  public void FoldedKeys_OnlyChildIsClosed_FoldsNothing()
  {
    // Given
    MapBoxViewModel core = NestedBoxLayoutTests.Expanded("N:Core", NestedBoxLayoutTests.Leaf("T:Order"));

    // When
    IReadOnlySet<string> folded = BoxFolding.FoldedKeys(new[] { core }, NoLineEnds);

    // Then
    Assert.Empty(folded);
  }

  [Fact]
  public void FoldedKeys_OnlyChildIsOpenWithNothingInside_FoldsNothing()
  {
    // Given
    MapBoxViewModel order = NestedBoxLayoutTests.Expanded("T:Order");
    MapBoxViewModel core = NestedBoxLayoutTests.Expanded("N:Core", order);

    // When
    IReadOnlySet<string> folded = BoxFolding.FoldedKeys(new[] { core }, NoLineEnds);

    // Then
    Assert.Empty(folded);
  }

  [Fact]
  public void FoldedKeys_TwoShownChildren_FoldsNothing()
  {
    // Given
    MapBoxViewModel orders = NestedBoxLayoutTests.Expanded("N:Core.Orders", NestedBoxLayoutTests.Leaf("T:Order"));
    MapBoxViewModel users = NestedBoxLayoutTests.Expanded("N:Core.Users", NestedBoxLayoutTests.Leaf("T:User"));
    MapBoxViewModel core = NestedBoxLayoutTests.Expanded("N:Core", orders, users);

    // When
    IReadOnlySet<string> folded = BoxFolding.FoldedKeys(new[] { core }, NoLineEnds);

    // Then
    Assert.Empty(folded);
  }

  [Fact]
  public void FoldedKeys_LineEndsAtAMiddleLevel_KeepsItApartAndFoldsBelow()
  {
    // Given
    MapBoxViewModel data = NestedBoxLayoutTests.Expanded("N:Core.MiRead.Storage.Data", NestedBoxLayoutTests.Leaf("T:MiReadContext"), NestedBoxLayoutTests.Leaf("T:User"));
    MapBoxViewModel storage = NestedBoxLayoutTests.Expanded("N:Core.MiRead.Storage", data);
    MapBoxViewModel miRead = NestedBoxLayoutTests.Expanded("N:Core.MiRead", storage);
    MapBoxViewModel core = NestedBoxLayoutTests.Expanded("N:Core", miRead);
    HashSet<string> lineEnds = new HashSet<string> { miRead.Key };

    // When
    IReadOnlySet<string> folded = BoxFolding.FoldedKeys(new[] { core }, lineEnds);

    // Then
    Assert.Equal(new HashSet<string> { storage.Key }, folded);
  }

  [Fact]
  public void FoldedKeys_PackageGroup_NeverFoldsOrIsFoldedInto()
  {
    // Given
    CodeBoxDto package = OpenPackageBox("serilog", NestedBoxLayoutTests.Leaf("T:Log"));
    CodeBoxDto group = OpenGroupBox("logging", package);
    MapBoxViewModel groupBox = MapBoxViewModel.ForCode(group);
    MapBoxViewModel holder = NestedBoxLayoutTests.Expanded("N:Holder", groupBox);

    // When
    IReadOnlySet<string> folded = BoxFolding.FoldedKeys(new[] { holder }, NoLineEnds);

    // Then
    Assert.Empty(folded);
  }

  [Fact]
  public void FoldedKeys_ChainInsideABoxWithTwoChildren_FoldsTheInnerChain()
  {
    // Given
    MapBoxViewModel storage = NestedBoxLayoutTests.Expanded("N:Core.MiRead.Storage", NestedBoxLayoutTests.Leaf("T:MiReadContext"), NestedBoxLayoutTests.Leaf("T:User"));
    MapBoxViewModel miRead = NestedBoxLayoutTests.Expanded("N:Core.MiRead", storage);
    MapBoxViewModel core = NestedBoxLayoutTests.Expanded("N:Core", miRead);
    MapBoxViewModel buildUnit = NestedBoxLayoutTests.Expanded("N:Api", core, NestedBoxLayoutTests.Leaf("N:Other"));

    // When
    IReadOnlySet<string> folded = BoxFolding.FoldedKeys(new[] { buildUnit }, NoLineEnds);

    // Then
    Assert.Equal(new HashSet<string> { core.Key, miRead.Key }, folded);
  }

  private static CodeBoxDto OpenPackageBox(string key, MapBoxViewModel child)
  {
    CodeBoxRef box = CodeBoxRef.ForOwner(CodeOwnerRef.ForPackage(key));
    CodeBoxDto childDto = new CodeBoxDto(child.Node!.Value, child.Name, "«class»", CodeNodeKind.Type, CodeOwnership.External, true, false, false, Array.Empty<CodeBoxDto>(), null, null, false);
    return new CodeBoxDto(box, key, "«package»", null, CodeOwnership.External, true, true, true, new[] { childDto }, null, null, false);
  }

  private static CodeBoxDto OpenGroupBox(string id, CodeBoxDto package)
  {
    CodeBoxRef box = CodeBoxRef.ForOwner(CodeOwnerRef.ForPackageGroup(ItemId.Parse(id)));
    return new CodeBoxDto(box, id, "«package group»", null, CodeOwnership.External, true, true, true, new[] { package }, null, null, false);
  }

  [Fact]
  public void FoldedKeys_ARegionWithOneOpenBox_DoesNotFold()
  {
    // Given
    CodeOwnerRef api = CodeOwnerRef.ForBuildUnit(ItemId.Parse("orders"), ItemId.Parse("api"));
    CodeBoxDto type = RegionBoxes.Box(api, "Order") with { Ref = CodeBoxRef.ForNode(api, CodeKey.Parse("T:Shop.Order")) };
    CodeBoxDto open = RegionBoxes.Box(api, "Api", type) with { CanExpand = true, IsExpanded = true };
    MapBoxViewModel region = MapBoxViewModel.ForCode(RegionBoxes.Circle("domain", open));

    // When
    IReadOnlySet<string> folded = BoxFolding.FoldedKeys(new[] { region }, new HashSet<string>());

    // Then
    Assert.Empty(folded);
  }
}
