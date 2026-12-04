using Avalonia;
using VizArchitect.App.Desktop.Map;
using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.Tests.Map;

public class PackageDropTests
{
  private const string PackageKindLabel = "«external package»";
  private const string GroupKindLabel = "«package group»";

  [Fact]
  public void TargetOf_OnlyPackagesDroppedOnAGroup_GivesThatGroup()
  {
    // Given
    MapBoxViewModel serilog = MapBoxViewModel.ForCode(PackageBox("serilog@3.1.0", "Serilog"));
    MapBoxViewModel logging = MapBoxViewModel.ForCode(GroupBox("logging", "Logging", isExpanded: false));
    List<MapBoxViewModel> boxes = new List<MapBoxViewModel> { serilog, logging };
    BoxPlacements placements = new BoxPlacements();
    placements.Sync(boxes);
    placements.Move(logging.Key, new Point(400, 0));
    Point releasePoint = placements.All[logging.Key].Center;

    // When
    PackageDropTarget? target = PackageDrop.TargetOf(new[] { serilog }, releasePoint, placements, boxes);

    // Then
    Assert.Equal(new PackageDropTarget(logging.Key), target);
  }

  [Fact]
  public void TargetOf_PackagesDroppedOutsideTheirGroup_GivesNoGroup()
  {
    // Given
    CodeBoxDto serilogBox = PackageBox("serilog@3.1.0", "Serilog");
    MapBoxViewModel logging = MapBoxViewModel.ForCode(GroupBox("logging", "Logging", isExpanded: true, serilogBox));
    MapBoxViewModel serilog = logging.Children[0];
    List<MapBoxViewModel> boxes = new List<MapBoxViewModel> { logging };
    BoxPlacements placements = new BoxPlacements();
    placements.Sync(boxes);
    Point releasePoint = placements.All[logging.Key].BottomRight + new Vector(300, 300);

    // When
    PackageDropTarget? target = PackageDrop.TargetOf(new[] { serilog }, releasePoint, placements, boxes);

    // Then
    Assert.Equal(new PackageDropTarget(null), target);
  }

  [Fact]
  public void TargetOf_AMixedDrag_GivesNothingToChange()
  {
    // Given
    MapBoxViewModel serilog = MapBoxViewModel.ForCode(PackageBox("serilog@3.1.0", "Serilog"));
    MapBoxViewModel api = MapBoxViewModel.ForCode(BuildUnitBox());
    MapBoxViewModel logging = MapBoxViewModel.ForCode(GroupBox("logging", "Logging", isExpanded: false));
    List<MapBoxViewModel> boxes = new List<MapBoxViewModel> { serilog, api, logging };
    BoxPlacements placements = new BoxPlacements();
    placements.Sync(boxes);
    Point releasePoint = placements.All[logging.Key].Center;

    // When
    PackageDropTarget? target = PackageDrop.TargetOf(new[] { serilog, api }, releasePoint, placements, boxes);

    // Then
    Assert.Null(target);
  }

  private static CodeBoxDto PackageBox(string key, string name)
  {
    CodeBoxRef box = CodeBoxRef.ForOwner(CodeOwnerRef.ForPackage(key));
    return new CodeBoxDto(box, name, PackageKindLabel, null, CodeOwnership.External, true, false, true, Array.Empty<CodeBoxDto>(), null, null, false);
  }

  private static CodeBoxDto GroupBox(string id, string name, bool isExpanded, params CodeBoxDto[] children)
  {
    CodeBoxRef box = CodeBoxRef.ForOwner(CodeOwnerRef.ForPackageGroup(ItemId.Parse(id)));
    return new CodeBoxDto(box, name, GroupKindLabel, null, CodeOwnership.External, true, isExpanded, true, children, null, null, false);
  }

  private static CodeBoxDto BuildUnitBox()
  {
    CodeBoxRef box = CodeBoxRef.ForOwner(CodeOwnerRef.ForBuildUnit(ItemId.Parse("orders"), ItemId.Parse("api")));
    return new CodeBoxDto(box, "Orders API", "«build unit»", null, CodeOwnership.Viewed, true, false, false, Array.Empty<CodeBoxDto>(), null, null, false);
  }
}
