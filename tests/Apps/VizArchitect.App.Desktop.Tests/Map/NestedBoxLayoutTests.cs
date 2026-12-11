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
    IReadOnlyDictionary<string, Rect> spots = layout.Layout(new[] { order, root });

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
    IReadOnlyDictionary<string, Rect> spots = layout.Layout(new[] { space });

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
    IReadOnlyDictionary<string, Rect> plainSpots = layout.Layout(new[] { plain });
    IReadOnlyDictionary<string, Rect> baseTypeSpots = layout.Layout(new[] { withBaseTypes });

    // Then
    string saveKey = plain.Children[0].Key;
    double plainHeader = plainSpots[saveKey].Top - plainSpots[plain.Key].Top;
    double baseTypeHeader = baseTypeSpots[saveKey].Top - baseTypeSpots[withBaseTypes.Key].Top;
    Assert.Equal(NestedBoxLayout.BaseTypesLineHeight, baseTypeHeader - plainHeader);
  }

  [Fact]
  public void Layout_ExpandedBox_LeavesPaddingBetweenHeaderAndChildren()
  {
    // Given
    MapBoxViewModel save = Leaf("M:Order.Save");
    MapBoxViewModel order = Expanded("T:Order", save);
    NestedBoxLayout layout = new NestedBoxLayout();

    // When
    IReadOnlyDictionary<string, Rect> spots = layout.Layout(new[] { order });

    // Then
    double expectedTop = spots[order.Key].Top + layout.HeaderHeightOf(order) + NestedBoxLayout.Padding;
    Assert.Equal(expectedTop, spots[save.Key].Top);
  }

  [Fact]
  public void SizeOf_ExpandedBox_HasPaddingAboveAndBelowItsChildren()
  {
    // Given
    MapBoxViewModel save = Leaf("M:Order.Save");
    MapBoxViewModel order = Expanded("T:Order", save);
    NestedBoxLayout layout = new NestedBoxLayout();

    // When
    Size size = layout.SizeOf(order);

    // Then
    double expectedHeight = layout.HeaderHeightOf(order) + (2 * NestedBoxLayout.Padding) + BoxPlacements.BoxSize.Height;
    Assert.Equal(expectedHeight, size.Height);
  }

  [Fact]
  public void Layout_FoldedChain_GivesTheLastLevelTheWholeBox()
  {
    // Given
    MapBoxViewModel context = Leaf("T:MiReadContext");
    MapBoxViewModel user = Leaf("T:User");
    MapBoxViewModel storage = Expanded("N:Core.MiRead.Storage", context, user);
    MapBoxViewModel miRead = Expanded("N:Core.MiRead", storage);
    MapBoxViewModel core = Expanded("N:Core", miRead);
    NestedBoxLayout layout = new NestedBoxLayout();
    layout.UseFolds(new HashSet<string> { core.Key, miRead.Key });

    // When
    IReadOnlyDictionary<string, Rect> spots = layout.Layout(new[] { core });

    // Then
    Rect storageSpot = spots[storage.Key];
    Assert.Equal(spots[core.Key].TopLeft, storageSpot.TopLeft);
    Assert.True(storageSpot.Contains(spots[context.Key]));
    Assert.True(storageSpot.Contains(spots[user.Key]));
  }

  [Fact]
  public void Layout_FoldedChain_GivesEachLevelAboveItsIndentedLabelLine()
  {
    // Given
    MapBoxViewModel storage = Expanded("N:Core.MiRead.Storage", Leaf("T:MiReadContext"), Leaf("T:User"));
    MapBoxViewModel miRead = Expanded("N:Core.MiRead", storage);
    MapBoxViewModel core = Expanded("N:Core", miRead);
    NestedBoxLayout layout = new NestedBoxLayout();
    layout.UseFolds(new HashSet<string> { core.Key, miRead.Key });

    // When
    IReadOnlyDictionary<string, Rect> spots = layout.Layout(new[] { core });

    // Then
    Rect box = spots[storage.Key];
    Rect coreLine = spots[core.Key];
    Rect miReadLine = spots[miRead.Key];
    Assert.Equal(new Rect(box.Left, box.Top, box.Width, NestedBoxLayout.LabelLineHeight), coreLine);
    Assert.Equal(coreLine.Bottom, miReadLine.Top);
    Assert.Equal(NestedBoxLayout.LabelLineHeight, miReadLine.Height);
    Assert.Equal(box.Left + NestedBoxLayout.LabelIndent, miReadLine.Left);
    Assert.Equal(box.Right, miReadLine.Right);
  }

  [Fact]
  public void Layout_FoldedChainWithABuildUnit_GivesTheBuildUnitATallerLineForItsStatus()
  {
    // Given
    MapBoxViewModel shop = Expanded("N:Shop", Leaf("T:Order"), Leaf("T:Cart"));
    MapBoxViewModel api = BuildUnitShowing(shop);
    NestedBoxLayout layout = new NestedBoxLayout();
    layout.UseFolds(new HashSet<string> { api.Key });

    // When
    IReadOnlyDictionary<string, Rect> spots = layout.Layout(new[] { api });

    // Then
    Rect apiLine = spots[api.Key];
    double apiLineHeight = NestedBoxLayout.LabelLineHeight + NestedBoxLayout.StatusLineHeight;
    Assert.Equal(apiLineHeight, apiLine.Height);
    Assert.Equal(apiLineHeight + NestedBoxLayout.LabelLineHeight, layout.HeaderHeightOf(shop));
    Assert.Equal(apiLine.Bottom, NestedBoxLayout.LabelLineIn(spots[shop.Key], layout.FoldedChainOf(shop.Key)!, 1).Top);
  }

  [Fact]
  public void HeaderHeightOf_FoldedChainLastLevel_HasOneLabelLinePerLevel()
  {
    // Given
    MapBoxViewModel context = Leaf("T:MiReadContext");
    MapBoxViewModel storage = Expanded("N:Core.MiRead.Storage", context, Leaf("T:User"));
    MapBoxViewModel miRead = Expanded("N:Core.MiRead", storage);
    MapBoxViewModel core = Expanded("N:Core", miRead);
    NestedBoxLayout layout = new NestedBoxLayout();
    layout.UseFolds(new HashSet<string> { core.Key, miRead.Key });

    // When
    IReadOnlyDictionary<string, Rect> spots = layout.Layout(new[] { core });

    // Then
    double header = layout.HeaderHeightOf(storage);
    Assert.Equal(3 * NestedBoxLayout.LabelLineHeight, header);
    Assert.True(spots[context.Key].Top >= spots[storage.Key].Top + header + NestedBoxLayout.Padding);
  }

  [Fact]
  public void FoldedChainOf_KeyInAChain_GivesItsLevelsTopToLast()
  {
    // Given
    MapBoxViewModel context = Leaf("T:MiReadContext");
    MapBoxViewModel storage = Expanded("N:Core.MiRead.Storage", context, Leaf("T:User"));
    MapBoxViewModel miRead = Expanded("N:Core.MiRead", storage);
    MapBoxViewModel core = Expanded("N:Core", miRead);
    NestedBoxLayout layout = new NestedBoxLayout();
    layout.UseFolds(new HashSet<string> { core.Key, miRead.Key });
    layout.Layout(new[] { core });

    // When
    FoldedChain? fromMiddle = layout.FoldedChainOf(miRead.Key);

    // Then
    string[] expected = new[] { core.Key, miRead.Key, storage.Key };
    Assert.Equal(expected, fromMiddle!.Keys);
    Assert.Equal(expected, layout.FoldedChainOf(core.Key)!.Keys);
    Assert.Equal(expected, layout.FoldedChainOf(storage.Key)!.Keys);
    Assert.Null(layout.FoldedChainOf(context.Key));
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

  // An open build unit's box, as a component's level draws it: with its status, holding a box.
  private static MapBoxViewModel BuildUnitShowing(MapBoxViewModel child)
  {
    BoxStatus status = new BoxStatus("Never generated", null, false);
    MapBoxViewModel buildUnit = new MapBoxViewModel(ItemId.Parse("api"), "Orders API", status: status);
    CodeBoxDto childCode = DtoOf(child);
    CodeBoxDto code = new CodeBoxDto(CodeBoxRef.ForOwner(Api), "Orders API", "«build unit»", null, CodeOwnership.Viewed, true, true, false, new[] { childCode }, null, null, false);
    return buildUnit.WithCode(code);
  }

  private static CodeBoxDto DtoOf(MapBoxViewModel box)
  {
    CodeBoxDto[] children = box.Children.Select(DtoOf).ToArray();
    CodeNodeKind kind = box.Shape == BoxShape.Member ? CodeNodeKind.Member : CodeNodeKind.Type;
    return new CodeBoxDto(box.Node!.Value, box.Name, "«x»", kind, CodeOwnership.Viewed, box.CanExpand, box.IsExpanded, false, children, null, null, false);
  }
}
