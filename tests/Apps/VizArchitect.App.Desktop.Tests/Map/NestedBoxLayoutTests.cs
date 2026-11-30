using Avalonia;
using VizArchitect.App.Desktop.Map;
using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.Tests.Map;

public class NestedBoxLayoutTests
{
  private static readonly CodeOwnerRef Api = CodeOwnerRef.ForBuildUnit(ItemId.Parse("orders"), ItemId.Parse("api"));

  [Fact]
  public void Layout_ExpandedBox_HoldsItsChildrenWithoutOverlap()
  {
    // Given
    MapBoxViewModel order = Expanded("T:Order", Leaf("M:Order.Save"), Leaf("M:Order.Load"), Leaf("M:Order.Total"));
    MapBoxViewModel root = Leaf("T:Root");
    NestedBoxLayout layout = new NestedBoxLayout();

    // When
    IReadOnlyDictionary<string, Rect> spots = layout.Layout(new[] { order, root }, Array.Empty<LayoutEdge>());

    // Then
    Rect orderSpot = spots[order.Key];
    Assert.True(orderSpot.Width > BoxPlacements.BoxSize.Width);
    List<Rect> children = order.Children.Select(child => spots[child.Key]).ToList();
    Assert.All(children, child => Assert.True(orderSpot.Contains(child)));
    Assert.All(children, child => Assert.Equal(BoxPlacements.BoxSize, child.Size));
    for (int first = 0; first < children.Count; first++)
    {
      for (int second = first + 1; second < children.Count; second++)
      {
        Assert.False(children[first].Intersects(children[second]));
      }
    }

    Assert.False(orderSpot.Intersects(spots[root.Key]));
  }

  [Fact]
  public void Layout_NestedTwice_GrowsBothBoxes()
  {
    // Given
    MapBoxViewModel order = Expanded("T:Order", Leaf("M:Order.Save"), Leaf("M:Order.Load"));
    MapBoxViewModel space = Expanded("N:Shop", order);
    NestedBoxLayout layout = new NestedBoxLayout();

    // When
    IReadOnlyDictionary<string, Rect> spots = layout.Layout(new[] { space }, Array.Empty<LayoutEdge>());

    // Then
    Assert.True(spots[space.Key].Contains(spots[order.Key]));
    Assert.True(spots[space.Key].Width > spots[order.Key].Width);
    Assert.True(spots[space.Key].Height > spots[order.Key].Height);
    Assert.True(spots[order.Key].Contains(spots[order.Children[0].Key]));
  }

  [Fact]
  public void SizeOf_ClosedBox_IsTheSizeItsTextNeeds()
  {
    // Given
    MapBoxViewModel order = Leaf("T:Order");
    Size textSize = new Size(320, 70);
    NestedBoxLayout layout = new NestedBoxLayout(box => textSize);

    // When
    Size size = layout.SizeOf(order);

    // Then
    Assert.Equal(textSize, size);
  }

  [Fact]
  public void SizeOf_ExpandedBox_IsAtLeastAsWideAsItsOwnText()
  {
    // Given
    MapBoxViewModel save = Leaf("M:Order.Save");
    MapBoxViewModel order = Expanded("T:Order", save);
    Size wideText = new Size(500, 64);
    NestedBoxLayout layout = new NestedBoxLayout(box => box == order ? wideText : BoxPlacements.BoxSize);

    // When
    Size size = layout.SizeOf(order);

    // Then
    Assert.Equal(wideText.Width, size.Width);
  }

  [Fact]
  public void SizeOf_ClosedBox_IsTheUsualBoxSize()
  {
    // Given
    NestedBoxLayout layout = new NestedBoxLayout();

    // When
    Size size = layout.SizeOf(Leaf("T:Root"));

    // Then
    Assert.Equal(BoxPlacements.BoxSize, size);
  }

  [Fact]
  public void Layout_ExpandedBoxWithBaseTypes_HasATallerHeader()
  {
    // Given
    MapBoxViewModel plain = Expanded("T:Order", Leaf("M:Order.Save"));
    MapBoxViewModel withBaseTypes = Expanded("T:Order", new BaseTypesDto(new[] { "Entity" }, Array.Empty<string>()), Leaf("M:Order.Save"));
    NestedBoxLayout layout = new NestedBoxLayout();

    // When
    IReadOnlyDictionary<string, Rect> plainSpots = layout.Layout(new[] { plain }, Array.Empty<LayoutEdge>());
    IReadOnlyDictionary<string, Rect> baseTypeSpots = layout.Layout(new[] { withBaseTypes }, Array.Empty<LayoutEdge>());

    // Then
    string saveKey = plain.Children[0].Key;
    double plainHeader = plainSpots[saveKey].Top - plainSpots[plain.Key].Top;
    double baseTypeHeader = baseTypeSpots[saveKey].Top - baseTypeSpots[withBaseTypes.Key].Top;
    Assert.Equal(NestedBoxLayout.BaseTypesLineHeight, baseTypeHeader - plainHeader);
  }

  internal static MapBoxViewModel Leaf(string key)
  {
    CodeNodeKind kind = key.StartsWith("M:", StringComparison.Ordinal) ? CodeNodeKind.Member : CodeNodeKind.Type;
    CodeBoxDto box = new CodeBoxDto(CodeBoxRef.ForNode(Api, CodeKey.Parse(key)), key, "«x»", kind, CodeOwnership.Viewed, kind != CodeNodeKind.Member, false, false, Array.Empty<CodeBoxDto>(), null, null, false);
    return MapBoxViewModel.ForCode(box);
  }

  internal static MapBoxViewModel Expanded(string key, params MapBoxViewModel[] children)
  {
    return Expanded(key, null, children);
  }

  internal static MapBoxViewModel Expanded(string key, BaseTypesDto? baseTypes, params MapBoxViewModel[] children)
  {
    CodeBoxDto[] childDtos = children.Select(DtoOf).ToArray();
    CodeBoxDto box = new CodeBoxDto(CodeBoxRef.ForNode(Api, CodeKey.Parse(key)), key, "«x»", CodeNodeKind.Type, CodeOwnership.Viewed, true, true, false, childDtos, null, null, false, baseTypes);
    return MapBoxViewModel.ForCode(box);
  }

  private static CodeBoxDto DtoOf(MapBoxViewModel box)
  {
    CodeBoxDto[] children = box.Children.Select(DtoOf).ToArray();
    CodeNodeKind kind = box.Shape == BoxShape.Member ? CodeNodeKind.Member : CodeNodeKind.Type;
    return new CodeBoxDto(box.Node!.Value, box.Name, "«x»", kind, CodeOwnership.Viewed, box.CanExpand, box.IsExpanded, false, children, null, null, false);
  }
}
