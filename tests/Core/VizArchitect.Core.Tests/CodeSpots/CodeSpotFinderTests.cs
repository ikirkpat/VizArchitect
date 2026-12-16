using VizArchitect.Core.Api;
using VizArchitect.Core.CodeMaps;
using VizArchitect.Core.CodeSpots;
using VizArchitect.Core.Systems;
using VizArchitect.Core.Systems.Integrations;
using VizArchitect.Core.Tests.Fakes;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Tests.CodeSpots;

public class CodeSpotFinderTests
{
  private static readonly ItemId OrdersId = ItemId.Parse("orders");
  private static readonly ItemId ApiId = ItemId.Parse("api");
  private static readonly ItemId CoreId = ItemId.Parse("core");
  private static readonly string CodeLocation = Path.GetFullPath("/code/shop");
  private static readonly CodePath ApiProject = CodePath.Parse("src/Orders.Api/Orders.Api.csproj");
  private static readonly CodePath OrderFile = CodePath.Parse("src/Orders.Api/Orders/Order.cs");
  private static readonly CodeOwnerRef Api = CodeOwnerRef.ForBuildUnit(OrdersId, ApiId);
  private static readonly CodeOwnerRef Core = CodeOwnerRef.ForBuildUnit(OrdersId, CoreId);
  private static readonly DateTimeOffset GeneratedAt = new DateTimeOffset(2026, 12, 1, 9, 0, 0, TimeSpan.Zero);

  [Fact]
  public void WithSpots_ComponentPackageNamespaceAndFolderBoxes_GetNoSpot()
  {
    // Given
    FakeDiskProbe disk = DiskWithOrderFile();
    CodeSpotFinder finder = Finder(SystemWithApiCode(ApiProject), disk);
    CodeBoxDto component = Box(CodeBoxRef.ForOwner(CodeOwnerRef.ForComponent(OrdersId)), null);
    CodeBoxDto package = Box(CodeBoxRef.ForOwner(CodeOwnerRef.ForPackage("newtonsoft.json@13.0.3")), null);
    CodeBoxDto space = NodeBox(Api, "N:Orders", CodeNodeKind.Namespace);
    CodeBoxDto folder = NodeBox(Api, "folder:Orders", CodeNodeKind.Folder);

    // When
    CodeMapDto map = finder.WithSpots(MapOf(component, package, space, folder));

    // Then
    Assert.All(map.Boxes, box => Assert.Null(box.Spot));
  }

  [Fact]
  public void WithSpots_BuildUnitWhoseCodePathIsAFile_GivesItsFullPathAndNoLine()
  {
    // Given
    FakeDiskProbe disk = new FakeDiskProbe();
    string projectPath = FullPathOf(ApiProject);
    disk.AddFile(projectPath);
    CodeSpotFinder finder = Finder(SystemWithApiCode(ApiProject), disk);

    // When
    CodeMapDto map = finder.WithSpots(MapOf(Box(CodeBoxRef.ForOwner(Api), null)));

    // Then
    Assert.Equal(new CodeSpotDto(projectPath, ApiProject, null, null), Assert.Single(map.Boxes).Spot);
  }

  [Fact]
  public void WithSpots_BuildUnitWithNoCodePathOrAFolderCodePath_GetsNoSpot()
  {
    // Given
    CodePath folderPath = CodePath.Parse("src/Orders.Api");
    FakeDiskProbe disk = new FakeDiskProbe();
    disk.AddFolder(FullPathOf(folderPath));
    SoftwareSystem system = SystemWithApiCode(folderPath);
    system.AddBuildUnit(OrdersId, ItemId.Parse("web"), "Orders Web", null, null);
    CodeSpotFinder finder = Finder(system, disk);
    CodeBoxDto folderBuildUnit = Box(CodeBoxRef.ForOwner(Api), null);
    CodeBoxDto noPathBuildUnit = Box(CodeBoxRef.ForOwner(CodeOwnerRef.ForBuildUnit(OrdersId, ItemId.Parse("web"))), null);

    // When
    CodeMapDto map = finder.WithSpots(MapOf(folderBuildUnit, noPathBuildUnit));

    // Then
    Assert.All(map.Boxes, box => Assert.Null(box.Spot));
  }

  [Fact]
  public void WithSpots_BuildUnitWhoseCodePathIsMissing_GivesCodeNotFound()
  {
    // Given
    CodeSpotFinder finder = Finder(SystemWithApiCode(ApiProject), new FakeDiskProbe());

    // When
    CodeMapDto map = finder.WithSpots(MapOf(Box(CodeBoxRef.ForOwner(Api), null)));

    // Then
    CodeSpotDto spot = Assert.Single(map.Boxes).Spot!;
    Assert.Null(spot.FilePath);
    Assert.Equal(ApiProject, spot.Path);
    Assert.Equal(string.Format(CodeSpotFinder.CodeNotFoundProblemFormat, ApiProject.Value), spot.Problem);
  }

  [Fact]
  public void WithSpots_CodeFile_GivesItsPathFromItsFoldersUnderTheProjectFolderAndNoLine()
  {
    // Given
    FakeDiskProbe disk = DiskWithOrderFile();
    CodeSpotFinder finder = Finder(SystemWithApiCode(ApiProject), disk);

    // When
    CodeMapDto map = finder.WithSpots(MapOf(NodeBox(Api, "file:Orders/Order.cs", CodeNodeKind.File)));

    // Then
    Assert.Equal(new CodeSpotDto(FullPathOf(OrderFile), OrderFile, null, null), Assert.Single(map.Boxes).Spot);
  }

  [Fact]
  public void WithSpots_CodeFileOfABuildUnitWhoseCodePathIsAFolder_GivesItsPathUnderThatFolder()
  {
    // Given
    CodePath folderPath = CodePath.Parse("src/Orders.Api");
    FakeDiskProbe disk = DiskWithOrderFile();
    disk.AddFolder(FullPathOf(folderPath));
    CodeSpotFinder finder = Finder(SystemWithApiCode(folderPath), disk);

    // When
    CodeMapDto map = finder.WithSpots(MapOf(NodeBox(Api, "file:Orders/Order.cs", CodeNodeKind.File)));

    // Then
    Assert.Equal(new CodeSpotDto(FullPathOf(OrderFile), OrderFile, null, null), Assert.Single(map.Boxes).Spot);
  }

  [Fact]
  public void WithSpots_TypeAndMemberWithNotedPlaces_GiveFullPathPathAndLine()
  {
    // Given
    FakeDiskProbe disk = DiskWithOrderFile();
    CodeSpotFinder finder = Finder(SystemWithApiCode(ApiProject), disk);
    CodeBoxDto order = NodeBox(Api, "T:Orders.Order", CodeNodeKind.Type);
    CodeBoxDto save = NodeBox(Api, "M:Orders.Order.Save", CodeNodeKind.Member);

    // When
    CodeMapDto map = finder.WithSpots(MapOf(order, save));

    // Then
    Assert.Equal(new CodeSpotDto(FullPathOf(OrderFile), OrderFile, 5, null), map.Boxes[0].Spot);
    Assert.Equal(new CodeSpotDto(FullPathOf(OrderFile), OrderFile, 9, null), map.Boxes[1].Spot);
  }

  [Fact]
  public void WithSpots_TypeWithNoNotedPlace_GivesRefreshNeeded()
  {
    // Given
    CodeSpotFinder finder = Finder(SystemWithApiCode(ApiProject), DiskWithOrderFile());

    // When
    CodeMapDto map = finder.WithSpots(MapOf(NodeBox(Api, "T:Orders.Old", CodeNodeKind.Type)));

    // Then
    Assert.Equal(new CodeSpotDto(null, null, null, CodeSpotFinder.RefreshNeededProblem), Assert.Single(map.Boxes).Spot);
  }

  [Fact]
  public void WithSpots_WhenThisMachineHasNoCodeLocation_GivesNoCodeLocationSetOnOfferedBoxes()
  {
    // Given
    CodeSpotFinder finder = new CodeSpotFinder(SystemWithApiCode(ApiProject), null, DiskWithOrderFile());
    CodeBoxDto buildUnit = Box(CodeBoxRef.ForOwner(Api), null);
    CodeBoxDto order = NodeBox(Api, "T:Orders.Order", CodeNodeKind.Type);
    CodeBoxDto space = NodeBox(Api, "N:Orders", CodeNodeKind.Namespace);

    // When
    CodeMapDto map = finder.WithSpots(MapOf(buildUnit, order, space));

    // Then
    Assert.Equal(new CodeSpotDto(null, ApiProject, null, CodeSpotFinder.NoCodeLocationProblem), map.Boxes[0].Spot);
    Assert.Equal(new CodeSpotDto(null, OrderFile, 5, CodeSpotFinder.NoCodeLocationProblem), map.Boxes[1].Spot);
    Assert.Null(map.Boxes[2].Spot);
  }

  [Fact]
  public void WithSpots_WhenAFileIsMissing_GivesCodeNotFound()
  {
    // Given
    CodeSpotFinder finder = Finder(SystemWithApiCode(ApiProject), new FakeDiskProbe());

    // When
    CodeMapDto map = finder.WithSpots(MapOf(NodeBox(Api, "T:Orders.Order", CodeNodeKind.Type)));

    // Then
    string problem = string.Format(CodeSpotFinder.CodeNotFoundProblemFormat, OrderFile.Value);
    Assert.Equal(new CodeSpotDto(null, OrderFile, 5, problem), Assert.Single(map.Boxes).Spot);
  }

  [Fact]
  public void WithSpots_BoxesInsideExpandedAndContextBoxes_GetSpotsToo()
  {
    // Given
    FakeDiskProbe disk = DiskWithOrderFile();
    SoftwareSystem system = SystemWithApiCode(ApiProject);
    CodePath coreProject = CodePath.Parse("src/Orders.Core/Orders.Core.csproj");
    CodePath storeFile = CodePath.Parse("src/Orders.Core/Store.cs");
    system.AddBuildUnit(OrdersId, CoreId, "Orders Core", null, coreProject);
    CodeNode store = new CodeNode(CodeKey.Parse("T:Core.Store"), CodeNodeKind.Type, "«class»", "Store", null, null, new CodeSpot(storeFile, 3));
    system.SetBuildUnitCode(OrdersId, CoreId, new BuildUnitCode(GeneratedAt, null, new[] { store }, Array.Empty<Integration>()));
    disk.AddFile(FullPathOf(storeFile));
    CodeSpotFinder finder = Finder(system, disk);
    CodeBoxDto save = NodeBox(Api, "M:Orders.Order.Save", CodeNodeKind.Member);
    CodeBoxDto order = NodeBox(Api, "T:Orders.Order", CodeNodeKind.Type, save);
    CodeBoxDto storeBox = NodeBox(Core, "T:Core.Store", CodeNodeKind.Type);
    CodeBoxDto coreBuildUnit = Box(CodeBoxRef.ForOwner(Core), null, storeBox);

    // When
    CodeMapDto map = finder.WithSpots(MapOf(order, coreBuildUnit));

    // Then
    Assert.Equal(9, Assert.Single(map.Boxes[0].Children).Spot!.Line);
    Assert.Equal(new CodeSpotDto(FullPathOf(storeFile), storeFile, 3, null), Assert.Single(map.Boxes[1].Children).Spot);
  }

  private static CodeSpotFinder Finder(SoftwareSystem system, FakeDiskProbe disk)
  {
    return new CodeSpotFinder(system, CodeLocation, disk);
  }

  private static FakeDiskProbe DiskWithOrderFile()
  {
    FakeDiskProbe disk = new FakeDiskProbe();
    disk.AddFile(FullPathOf(ApiProject));
    disk.AddFile(FullPathOf(OrderFile));
    return disk;
  }

  private static string FullPathOf(CodePath codePath)
  {
    return Path.GetFullPath(Path.Combine(CodeLocation, codePath.Value));
  }

  // Orders API's code: namespace Orders, folder Orders holding Order.cs, type Order (line 5) with
  // Save (line 9), and type Old, generated before places were noted.
  private static SoftwareSystem SystemWithApiCode(CodePath codePath)
  {
    SoftwareSystem system = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);
    system.AddComponent(OrdersId, "Orders", null);
    system.AddBuildUnit(OrdersId, ApiId, "Orders API", null, codePath);

    CodeKey folderKey = CodeKey.Parse("folder:Orders");
    CodeKey fileKey = CodeKey.Parse("file:Orders/Order.cs");
    CodeKey orderKey = CodeKey.Parse("T:Orders.Order");
    CodeNode[] nodes =
    {
      new CodeNode(CodeKey.Parse("N:Orders"), CodeNodeKind.Namespace, "«namespace»", "Orders", null, null),
      new CodeNode(folderKey, CodeNodeKind.Folder, "«folder»", "Orders", null, null),
      new CodeNode(fileKey, CodeNodeKind.File, "«file»", "Order.cs", null, folderKey),
      new CodeNode(orderKey, CodeNodeKind.Type, "«class»", "Order", null, fileKey, new CodeSpot(OrderFile, 5)),
      new CodeNode(CodeKey.Parse("M:Orders.Order.Save"), CodeNodeKind.Member, "«method»", "Save()", orderKey, orderKey, new CodeSpot(OrderFile, 9)),
      new CodeNode(CodeKey.Parse("T:Orders.Old"), CodeNodeKind.Type, "«class»", "Old", null, fileKey),
    };

    system.SetBuildUnitCode(OrdersId, ApiId, new BuildUnitCode(GeneratedAt, null, nodes, Array.Empty<Integration>()));
    return system;
  }

  private static CodeMapDto MapOf(params CodeBoxDto[] boxes)
  {
    return new CodeMapDto(boxes, Array.Empty<CodeLineDto>(), Array.Empty<CodeCrumbDto>());
  }

  private static CodeBoxDto NodeBox(CodeOwnerRef owner, string key, CodeNodeKind kind, params CodeBoxDto[] children)
  {
    CodeBoxRef boxRef = new CodeBoxRef(owner, CodeKey.Parse(key));
    return Box(boxRef, kind, children);
  }

  private static CodeBoxDto Box(CodeBoxRef boxRef, CodeNodeKind? kind, params CodeBoxDto[] children)
  {
    return new CodeBoxDto(
      boxRef,
      "name",
      "«label»",
      kind,
      CodeOwnership.Viewed,
      children.Length > 0,
      children.Length > 0,
      false,
      children,
      null,
      null,
      false);
  }
}
