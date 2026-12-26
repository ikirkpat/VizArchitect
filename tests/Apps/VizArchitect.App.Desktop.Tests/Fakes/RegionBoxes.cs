using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.App.Fakes;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.Tests.Fakes;

/// <summary>
/// Makes the region boxes Core gives a map level, for tests.
/// </summary>
public static class RegionBoxes
{
  /// <summary>The color of every region made here.</summary>
  public static readonly RegionColor Color = RegionColor.Parse("#F8BBD0");

  /// <summary>
  /// A solid circle with no arrangement, holding the given boxes.
  /// </summary>
  public static CodeBoxDto Circle(string id, params CodeBoxDto[] children)
  {
    RegionLookDto look = new RegionLookDto(RegionShape.Circle, false, Color, new RegionArrangementDto(), null, null);
    return WithLook(id, look, children);
  }

  /// <summary>
  /// A region drawn as <paramref name="look"/> says, holding the given boxes.
  /// </summary>
  public static CodeBoxDto WithLook(string id, RegionLookDto look, params CodeBoxDto[] children)
  {
    CodeOwnerRef owner = CodeOwnerRef.ForRegion(ItemId.Parse(id));
    return Box(owner, id, children) with { CanExpand = true, IsExpanded = true, Region = look };
  }

  /// <summary>
  /// A closed box for a component, external system or other owner.
  /// </summary>
  public static CodeBoxDto Box(CodeOwnerRef owner, string name, params CodeBoxDto[] children)
  {
    CodeBoxRef box = CodeBoxRef.ForOwner(owner);
    return new CodeBoxDto(box, name, string.Empty, null, CodeOwnership.Viewed, false, false, false, children, null, null, false);
  }

  /// <summary>
  /// A map level with these boxes and no lines.
  /// </summary>
  public static CodeMapDto Map(params CodeBoxDto[] boxes)
  {
    return new CodeMapDto(boxes, Array.Empty<CodeLineDto>(), Array.Empty<CodeCrumbDto>());
  }

  /// <summary>
  /// A map level with these boxes, and a line for every connection the system has between regions.
  /// </summary>
  public static CodeMapDto ConnectedMap(FakeOpenSystem openSystem, params CodeBoxDto[] boxes)
  {
    List<CodeLineDto> lines = openSystem.Current.Integrations
      .Where(integration => integration.Link.Source.Kind == ItemKind.Region)
      .Select(LineFor)
      .ToList();
    return Map(boxes) with { Lines = lines };
  }

  private static CodeLineDto LineFor(IntegrationDto integration)
  {
    CodeBoxRef from = CodeBoxRef.ForOwner(CodeOwnerRef.ForRegion(integration.Link.Source.Id!));
    CodeBoxRef to = CodeBoxRef.ForOwner(CodeOwnerRef.ForRegion(integration.Link.Target.Id!));
    return new CodeLineDto(from, to, integration.PatternName, 1, null, Link: integration.Link);
  }

  /// <summary>
  /// The key the map lays a region out under.
  /// </summary>
  public static string KeyOf(string id)
  {
    CodeOwnerRef owner = CodeOwnerRef.ForRegion(ItemId.Parse(id));
    return MapBoxViewModel.KeyOf(CodeBoxRef.ForOwner(owner));
  }
}
