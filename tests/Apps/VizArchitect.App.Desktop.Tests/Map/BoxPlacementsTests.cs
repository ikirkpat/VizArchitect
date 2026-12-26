using VizArchitect.App.Desktop.Tests.Fakes;
using Avalonia;
using VizArchitect.App.Desktop.Map;
using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.Tests.Map;

public class BoxPlacementsTests
{
  [Fact]
  public void SyncFlow_ClassBox_IsFramedAroundItsMembers()
  {
    // Given
    List<MapBoxViewModel> boxes = FlowBoxes();
    BoxPlacements placements = new BoxPlacements();

    // When
    placements.SyncFlow(boxes);

    // Then
    Rect frame = FlowTreeLayout.FrameAround(new[] { placements.All["0.0.0"], placements.All["0.0.1"] });
    Assert.Equal(frame, placements.All["box-0"]);
    Assert.False(placements.All["box-0"].Intersects(placements.All["0"]));
  }

  [Fact]
  public void ForgetFreeSpots_OnAFlow_KeepsItsClassBoxesFramed()
  {
    // Given
    List<MapBoxViewModel> boxes = FlowBoxes();
    BoxPlacements placements = new BoxPlacements();
    placements.SyncFlow(boxes);
    Rect frame = placements.All["box-0"];

    // When
    placements.ForgetFreeSpots();

    // Then
    Assert.Equal(frame, placements.All["box-0"]);
  }

  [Fact]
  public void Move_ClassBoxOnAFlow_TakesItsMembersWithIt()
  {
    // Given
    List<MapBoxViewModel> boxes = FlowBoxes();
    BoxPlacements placements = new BoxPlacements();
    placements.SyncFlow(boxes);
    Rect save = placements.All["0.0.0"];
    Rect frame = placements.All["box-0"];

    // When
    placements.Move("box-0", frame.TopLeft + new Vector(50, 30));

    // Then
    Assert.Equal(save.Translate(new Vector(50, 30)), placements.All["0.0.0"]);
    Assert.Equal(frame.Translate(new Vector(50, 30)), placements.All["box-0"]);
  }

  [Fact]
  public void Move_FlowNode_TakesEveryNodeBelowItWithIt()
  {
    // Given
    List<MapBoxViewModel> boxes = FlowBoxesWithSteps();
    BoxPlacements placements = new BoxPlacements();
    placements.SyncFlow(boxes);
    Rect root = placements.All["0"];
    Rect save = placements.All["0.0.0"];
    Rect saveStep = placements.All["0.0.0.0.0"];
    Rect saveStepChild = placements.All["0.0.0.0.0.0.0"];
    Rect load = placements.All["0.0.1"];
    Vector moved = new Vector(50, 30);

    // When
    placements.Move("0.0.0", save.TopLeft + moved);

    // Then
    Assert.Equal(save.Translate(moved), placements.All["0.0.0"]);
    Assert.Equal(saveStep.Translate(moved), placements.All["0.0.0.0.0"]);
    Assert.Equal(saveStepChild.Translate(moved), placements.All["0.0.0.0.0.0.0"]);
    Assert.Equal(load, placements.All["0.0.1"]);
    Assert.Equal(root, placements.All["0"]);
  }

  [Fact]
  public void Move_ClassBoxOnAFlow_TakesItsMembersStepsWithIt()
  {
    // Given
    List<MapBoxViewModel> boxes = FlowBoxesWithSteps();
    BoxPlacements placements = new BoxPlacements();
    placements.SyncFlow(boxes);
    Rect saveStep = placements.All["0.0.0.0.0"];
    Rect frame = placements.All["box-0"];
    Vector moved = new Vector(-40, 20);

    // When
    placements.Move("box-0", frame.TopLeft + moved);

    // Then
    Assert.Equal(saveStep.Translate(moved), placements.All["0.0.0.0.0"]);
  }

  [Fact]
  public void Sync_WithNoSpotsYet_LaysOutEveryBoxWithGroupLayout()
  {
    // Given
    List<MapBoxViewModel> boxes = Boxes("orders", "billing", "shipping");
    BoxPlacements placements = new BoxPlacements();
    List<LayoutBox> layoutBoxes = boxes
      .Select(box => new LayoutBox(box.Key, BoxPlacements.BoxSize))
      .ToList();

    IReadOnlyDictionary<string, Rect> layout = new GroupLayout().Layout(new[] { new LayoutGroup(layoutBoxes, 0) }, placements.Orientation);

    // When
    placements.Sync(boxes);

    // Then
    Vector margin = new Vector(BoxPlacements.MapMargin, BoxPlacements.MapMargin);
    foreach (MapBoxViewModel box in boxes)
    {
      Assert.Equal(layout[box.Key].Translate(margin), placements.All[box.Key]);
    }
  }

  [Fact]
  public void Sync_BoxesTakeTheSizeTheirTextNeeds()
  {
    // Given
    List<MapBoxViewModel> boxes = Boxes("orders");
    Size textSize = new Size(260, 64);
    BoxPlacements placements = new BoxPlacements(box => textSize);

    // When
    placements.Sync(boxes);

    // Then
    Assert.Equal(textSize, placements.All["orders"].Size);
  }

  [Fact]
  public void Sync_KeepsKnownBoxesWhereTheyAre()
  {
    // Given
    List<MapBoxViewModel> boxes = Boxes("orders", "billing");
    BoxPlacements placements = new BoxPlacements();
    placements.Sync(boxes);
    Point movedTo = new Point(500, 300);
    placements.Move("orders", movedTo);
    Rect billingBefore = placements.All["billing"];

    // When
    placements.Sync(Boxes("orders", "billing", "shipping"));

    // Then
    Assert.Equal(movedTo, placements.All["orders"].TopLeft);
    Assert.Equal(billingBefore, placements.All["billing"]);
  }

  [Fact]
  public void CopyFrom_KeepsEachBoxPosition()
  {
    // Given
    BoxPlacements source = new BoxPlacements();
    source.Sync(Boxes("orders", "billing"));
    source.Move("orders", new Point(500, 300));
    BoxPlacements copy = new BoxPlacements();

    // When
    copy.CopyFrom(source);
    copy.Sync(Boxes("orders", "billing"));
    source.Move("billing", new Point(900, 900));

    // Then
    Assert.Equal(new Point(500, 300), copy.All["orders"].TopLeft);
    Assert.NotEqual(new Point(900, 900), copy.All["billing"].TopLeft);
  }

  [Fact]
  public void CopyFrom_KeepsABoxMovedInsideAnExpandedBox()
  {
    // Given
    MapBoxViewModel save = NestedBoxLayoutTests.Leaf("M:Order.Save");
    MapBoxViewModel load = NestedBoxLayoutTests.Leaf("M:Order.Load");
    MapBoxViewModel order = NestedBoxLayoutTests.Expanded("T:Order", save, load);
    string saveKey = order.Children[0].Key;
    BoxPlacements source = new BoxPlacements();
    source.Sync(new[] { order });
    Rect orderSpot = source.All[order.Key];
    Point belowRightOfOrder = new Point(orderSpot.Right + 200, orderSpot.Bottom + 100);
    source.Move(saveKey, belowRightOfOrder);
    MapBoxViewModel sameSave = NestedBoxLayoutTests.Leaf("M:Order.Save");
    MapBoxViewModel sameLoad = NestedBoxLayoutTests.Leaf("M:Order.Load");
    MapBoxViewModel sameOrder = NestedBoxLayoutTests.Expanded("T:Order", sameSave, sameLoad);
    BoxPlacements copy = new BoxPlacements();

    // When
    copy.CopyFrom(source);
    copy.Sync(new[] { sameOrder });

    // Then
    Assert.Equal(source.All[saveKey], copy.All[saveKey]);
    Assert.Equal(source.All[order.Key], copy.All[order.Key]);
  }

  [Fact]
  public void Sync_ForgetsBoxesThatAreGone()
  {
    // Given
    BoxPlacements placements = new BoxPlacements();
    placements.Sync(Boxes("orders", "billing"));

    // When
    placements.Sync(Boxes("orders"));

    // Then
    Assert.Equal(new[] { "orders" }, placements.All.Keys);
  }

  [Fact]
  public void Sync_BoxThatComesBack_GetsItsOldSpot()
  {
    // Given
    BoxPlacements placements = new BoxPlacements();
    placements.Sync(Boxes("orders", "billing"));
    Point movedTo = new Point(500, 300);
    placements.Move("billing", movedTo);
    placements.Sync(Boxes("orders"));

    // When
    placements.Sync(Boxes("orders", "billing"));

    // Then
    Assert.Equal(movedTo, placements.All["billing"].TopLeft);
  }

  [Fact]
  public void Move_BoxInsideAnExpandedBox_MovesItThereAndGrowsTheBoxToFit()
  {
    // Given
    MapBoxViewModel order = NestedBoxLayoutTests.Expanded("T:Order", NestedBoxLayoutTests.Leaf("M:Order.Save"), NestedBoxLayoutTests.Leaf("M:Order.Load"));
    string saveKey = order.Children[0].Key;
    string loadKey = order.Children[1].Key;
    BoxPlacements placements = new BoxPlacements();
    placements.Sync(new[] { order });
    Rect orderBefore = placements.All[order.Key];
    Rect loadBefore = placements.All[loadKey];
    Point movedTo = new Point(orderBefore.Right + 200, orderBefore.Bottom + 100);

    // When
    placements.Move(saveKey, movedTo);

    // Then
    Rect orderAfter = placements.All[order.Key];
    Assert.Equal(movedTo, placements.All[saveKey].TopLeft);
    Assert.Equal(loadBefore, placements.All[loadKey]);
    Assert.Equal(orderBefore.TopLeft, orderAfter.TopLeft);
    Assert.True(orderAfter.Contains(placements.All[saveKey]));
  }

  [Fact]
  public void Sync_WithFoldedKeys_LaysOutTheChainAsOneBox()
  {
    // Given
    MapBoxViewModel context = NestedBoxLayoutTests.Leaf("T:MiReadContext");
    MapBoxViewModel user = NestedBoxLayoutTests.Leaf("T:User");
    MapBoxViewModel storage = NestedBoxLayoutTests.Expanded("N:Core.MiRead.Storage", context, user);
    MapBoxViewModel miRead = NestedBoxLayoutTests.Expanded("N:Core.MiRead", storage);
    MapBoxViewModel core = NestedBoxLayoutTests.Expanded("N:Core", miRead);
    BoxPlacements placements = new BoxPlacements();

    // When
    placements.Sync(new[] { core }, new HashSet<string> { core.Key, miRead.Key });

    // Then
    Rect box = placements.All[storage.Key];
    Assert.True(box.Contains(placements.All[core.Key]));
    Assert.True(box.Contains(placements.All[miRead.Key]));
    Assert.True(box.Contains(placements.All[context.Key]));
    Assert.True(box.Contains(placements.All[user.Key]));
  }

  [Fact]
  public void Move_ALabelLine_MovesTheWholeFoldedBox()
  {
    // Given
    MapBoxViewModel storage = NestedBoxLayoutTests.Expanded("N:Core.MiRead.Storage", NestedBoxLayoutTests.Leaf("T:MiReadContext"), NestedBoxLayoutTests.Leaf("T:User"));
    MapBoxViewModel miRead = NestedBoxLayoutTests.Expanded("N:Core.MiRead", storage);
    MapBoxViewModel core = NestedBoxLayoutTests.Expanded("N:Core", miRead);
    BoxPlacements placements = new BoxPlacements();
    placements.Sync(new[] { core }, new HashSet<string> { core.Key, miRead.Key });
    Rect coreBefore = placements.All[core.Key];
    Rect miReadBefore = placements.All[miRead.Key];
    Rect storageBefore = placements.All[storage.Key];
    Vector distance = new Vector(100, 50);

    // When
    placements.Move(miRead.Key, miReadBefore.TopLeft + distance);

    // Then
    Assert.Equal(coreBefore.Translate(distance), placements.All[core.Key]);
    Assert.Equal(miReadBefore.Translate(distance), placements.All[miRead.Key]);
    Assert.Equal(storageBefore.Translate(distance), placements.All[storage.Key]);
  }

  [Fact]
  public void MoveAll_TwoLevelsOfOneChain_MovesTheBoxOnce()
  {
    // Given
    MapBoxViewModel storage = NestedBoxLayoutTests.Expanded("N:Core.MiRead.Storage", NestedBoxLayoutTests.Leaf("T:MiReadContext"), NestedBoxLayoutTests.Leaf("T:User"));
    MapBoxViewModel miRead = NestedBoxLayoutTests.Expanded("N:Core.MiRead", storage);
    MapBoxViewModel core = NestedBoxLayoutTests.Expanded("N:Core", miRead);
    BoxPlacements placements = new BoxPlacements();
    placements.Sync(new[] { core }, new HashSet<string> { core.Key, miRead.Key });
    Rect storageBefore = placements.All[storage.Key];
    Vector distance = new Vector(100, 50);

    // When
    placements.MoveAll(new[] { core.Key, storage.Key }, distance);

    // Then
    Assert.Equal(storageBefore.Translate(distance), placements.All[storage.Key]);
  }

  [Fact]
  public void BoxAt_FoldedChain_GivesTheLevelUnderThePoint()
  {
    // Given
    MapBoxViewModel storage = NestedBoxLayoutTests.Expanded("N:Core.MiRead.Storage", NestedBoxLayoutTests.Leaf("T:MiReadContext"), NestedBoxLayoutTests.Leaf("T:User"));
    MapBoxViewModel miRead = NestedBoxLayoutTests.Expanded("N:Core.MiRead", storage);
    MapBoxViewModel core = NestedBoxLayoutTests.Expanded("N:Core", miRead);
    BoxPlacements placements = new BoxPlacements();
    placements.Sync(new[] { core }, new HashSet<string> { core.Key, miRead.Key });
    Rect box = placements.All[storage.Key];
    Point onMiReadLine = placements.All[miRead.Key].Center;
    Point belowTheHeader = new Point(box.Left + 2, box.Bottom - 2);

    // When
    string? atMiReadLine = placements.BoxAt(onMiReadLine);
    string? atTheInside = placements.BoxAt(belowTheHeader);

    // Then
    Assert.Equal(miRead.Key, atMiReadLine);
    Assert.Equal(storage.Key, atTheInside);
  }

  [Fact]
  public void IsLabelLine_FoldedLevelsAboveTheLast_AreLabelLines()
  {
    // Given
    MapBoxViewModel context = NestedBoxLayoutTests.Leaf("T:MiReadContext");
    MapBoxViewModel storage = NestedBoxLayoutTests.Expanded("N:Core.MiRead.Storage", context, NestedBoxLayoutTests.Leaf("T:User"));
    MapBoxViewModel miRead = NestedBoxLayoutTests.Expanded("N:Core.MiRead", storage);
    MapBoxViewModel core = NestedBoxLayoutTests.Expanded("N:Core", miRead);
    BoxPlacements placements = new BoxPlacements();

    // When
    placements.Sync(new[] { core }, new HashSet<string> { core.Key, miRead.Key });

    // Then
    Assert.True(placements.IsLabelLine(core.Key));
    Assert.True(placements.IsLabelLine(miRead.Key));
    Assert.False(placements.IsLabelLine(storage.Key));
    Assert.False(placements.IsLabelLine(context.Key));
    Assert.Equal(new[] { core.Key, miRead.Key, storage.Key }, placements.FoldedChainOf(miRead.Key)!.Keys);
  }

  [Fact]
  public void Move_BoxInsideAnExpandedBox_StaysBelowTheHeaderAndInsideTheLeftEdge()
  {
    // Given
    MapBoxViewModel order = NestedBoxLayoutTests.Expanded("T:Order", NestedBoxLayoutTests.Leaf("M:Order.Save"));
    string saveKey = order.Children[0].Key;
    BoxPlacements placements = new BoxPlacements();
    placements.Sync(new[] { order });
    Rect orderSpot = placements.All[order.Key];

    // When
    placements.Move(saveKey, orderSpot.TopLeft - new Vector(300, 300));

    // Then
    Point contentTopLeft = orderSpot.TopLeft + new Vector(NestedBoxLayout.Padding, NestedBoxLayout.HeaderHeight + NestedBoxLayout.Padding);
    Assert.Equal(contentTopLeft, placements.All[saveKey].TopLeft);
  }

  [Fact]
  public void Move_ExpandedBox_CarriesTheBoxesMovedInsideItAlong()
  {
    // Given
    MapBoxViewModel order = NestedBoxLayoutTests.Expanded("T:Order", NestedBoxLayoutTests.Leaf("M:Order.Save"));
    string saveKey = order.Children[0].Key;
    BoxPlacements placements = new BoxPlacements();
    placements.Sync(new[] { order });
    placements.Move(saveKey, placements.All[saveKey].TopLeft + new Vector(50, 30));
    Vector saveInsideOrder = placements.All[saveKey].TopLeft - placements.All[order.Key].TopLeft;

    // When
    placements.Move(order.Key, new Point(800, 600));

    // Then
    Assert.Equal(new Point(800, 600) + saveInsideOrder, placements.All[saveKey].TopLeft);
  }

  [Fact]
  public void Sync_BoxMovedInsideAnExpandedBox_KeepsItsSpotWhenItsBoxIsCollapsedAndExpandedAgain()
  {
    // Given
    MapBoxViewModel order = NestedBoxLayoutTests.Expanded("T:Order", NestedBoxLayoutTests.Leaf("M:Order.Save"));
    string saveKey = order.Children[0].Key;
    BoxPlacements placements = new BoxPlacements();
    placements.Sync(new[] { order });
    placements.Move(saveKey, placements.All[saveKey].TopLeft + new Vector(50, 30));
    Rect movedSpot = placements.All[saveKey];
    placements.Sync(new[] { NestedBoxLayoutTests.Leaf("T:Order") });

    // When
    placements.Sync(new[] { order });

    // Then
    Assert.Equal(movedSpot, placements.All[saveKey]);
  }

  [Fact]
  public void Sync_BoxesInsideAnExpandedBox_KeepTheirSpotsWhenASiblingIsAdded()
  {
    // Given
    MapBoxViewModel order = NestedBoxLayoutTests.Expanded("T:Order", NestedBoxLayoutTests.Leaf("M:Order.Save"), NestedBoxLayoutTests.Leaf("M:Order.Load"));
    BoxPlacements placements = new BoxPlacements();
    placements.Sync(new[] { order });
    Rect saveBefore = placements.All[order.Children[0].Key];
    Rect loadBefore = placements.All[order.Children[1].Key];
    MapBoxViewModel withTotal = NestedBoxLayoutTests.Expanded("T:Order", NestedBoxLayoutTests.Leaf("M:Order.Save"), NestedBoxLayoutTests.Leaf("M:Order.Load"), NestedBoxLayoutTests.Leaf("M:Order.Total"));

    // When
    placements.Sync(new[] { withTotal });

    // Then
    Rect total = placements.All[withTotal.Children[2].Key];
    Assert.Equal(saveBefore, placements.All[order.Children[0].Key]);
    Assert.Equal(loadBefore, placements.All[order.Children[1].Key]);
    Assert.False(total.Intersects(saveBefore) || total.Intersects(loadBefore));
    Assert.True(placements.All[withTotal.Key].Contains(total));
  }

  [Fact]
  public void Clear_ForgetsWhereBoxesInsideExpandedBoxesWereMoved()
  {
    // Given
    MapBoxViewModel order = NestedBoxLayoutTests.Expanded("T:Order", NestedBoxLayoutTests.Leaf("M:Order.Save"));
    string saveKey = order.Children[0].Key;
    BoxPlacements placements = new BoxPlacements();
    placements.Sync(new[] { order });
    Rect laidOut = placements.All[saveKey];
    placements.Move(saveKey, laidOut.TopLeft + new Vector(50, 30));

    // When
    placements.Clear();
    placements.Sync(new[] { order });

    // Then
    Rect orderSpot = placements.All[order.Key];
    Vector laidOutInsideOrder = laidOut.TopLeft - new Point(BoxPlacements.MapMargin, BoxPlacements.MapMargin);
    Assert.Equal(orderSpot.TopLeft + laidOutInsideOrder, placements.All[saveKey].TopLeft);
  }

  [Fact]
  public void BoxAt_FindsTheBoxUnderAMapPoint()
  {
    // Given
    BoxPlacements placements = new BoxPlacements();
    placements.Sync(Boxes("orders", "billing"));
    Point insideBilling = placements.All["billing"].Center;
    Point farAway = new Point(-1000, -1000);

    // When
    string? hitKey = placements.BoxAt(insideBilling);
    string? missedKey = placements.BoxAt(farAway);

    // Then
    Assert.Equal("billing", hitKey);
    Assert.Null(missedKey);
  }

  [Fact]
  public void Sync_PlacesBoxesWithoutASpotBelowTheOthers()
  {
    // Given
    BoxPlacements placements = new BoxPlacements();
    placements.Sync(Boxes("orders", "billing"));
    double bottomOfPlacedBoxes = placements.All.Values.Max(bounds => bounds.Bottom);

    // When
    placements.Sync(Boxes("orders", "billing", "shipping"));

    // Then
    Rect shipping = placements.All["shipping"];
    Assert.True(shipping.Top > bottomOfPlacedBoxes);
    Assert.False(shipping.Intersects(placements.All["orders"]));
    Assert.False(shipping.Intersects(placements.All["billing"]));
  }

  [Fact]
  public void Clear_ForgetsEverySpot()
  {
    // Given
    BoxPlacements placements = new BoxPlacements();
    placements.Sync(Boxes("orders"));

    // When
    placements.Clear();

    // Then
    Assert.Empty(placements.All);
  }

  [Fact]
  public void Sync_PutsTheFirstNewBoxAtTheRightClickSpot()
  {
    // Given
    BoxPlacements placements = new BoxPlacements();
    placements.Sync(Boxes("orders"));
    Point rightClickSpot = new Point(400, 250);
    placements.PlaceNextNewAt(rightClickSpot);

    // When
    placements.Sync(Boxes("orders", "billing"));
    placements.Sync(Boxes("orders", "billing", "shipping"));

    // Then
    Assert.Equal(rightClickSpot, placements.All["billing"].TopLeft);
    Assert.NotEqual(rightClickSpot, placements.All["shipping"].TopLeft);
  }

  [Fact]
  public void ForgetRightClickSpot_StopsTheNextNewBoxUsingIt()
  {
    // Given
    BoxPlacements placements = new BoxPlacements();
    placements.Sync(Boxes("orders"));
    Point rightClickSpot = new Point(400, 250);
    placements.PlaceNextNewAt(rightClickSpot);

    // When
    placements.ForgetRightClickSpot();
    placements.Sync(Boxes("orders", "billing"));

    // Then
    Assert.NotEqual(rightClickSpot, placements.All["billing"].TopLeft);
  }

  [Fact]
  public void Sync_GivesABoxWithAPreviousKeyThatKeysSpot()
  {
    // Given
    BoxPlacements placements = new BoxPlacements();
    placements.Sync(Boxes("orders", "billing"));
    Point movedTo = new Point(500, 300);
    placements.Move("orders", movedTo);
    placements.PlaceNextNewAt(new Point(900, 900));
    ItemId newId = ItemId.Parse("orders-api");
    List<MapBoxViewModel> boxes = Boxes("billing");
    boxes.Add(new MapBoxViewModel(newId, "Orders API", "orders"));

    // When
    placements.Sync(boxes);

    // Then
    Assert.Equal(movedTo, placements.All[newId.Value].TopLeft);
    Assert.False(placements.All.ContainsKey("orders"));
  }

  [Fact]
  public void Sync_LeftToRight_PutsTheScopeOnTheLeft_ThenOneGroupPerBuildUnitRightOfIt_NearestFirst()
  {
    // Given
    BoxPlacements placements = new BoxPlacements();
    placements.Orientation = LayoutOrientation.LeftToRight;
    List<MapBoxViewModel> boxes = ScopeAndOthers();

    // When
    placements.Sync(boxes);

    // Then
    Rect Spot(string name) => placements.All[boxes.Single(box => box.Name == name).Key];
    Rect scope = Spot("Scope A").Union(Spot("Scope B"));
    Assert.Equal(scope.Right + BoxPlacements.ScopeGap, Spot("Elsewhere").Left);
    Assert.Equal(Spot("Elsewhere").Right + BoxPlacements.GroupGap, Spot("core").Left);
    Assert.Equal(Spot("core").Right + BoxPlacements.GroupGap, Spot("jobs").Left);
    Assert.Equal(Spot("jobs").Right + BoxPlacements.GroupGap, Spot("shared").Left);
    Assert.Equal(Spot("shared").Right + BoxPlacements.GroupGap, Spot("json").Left);
    Assert.All(new[] { "Elsewhere", "core", "jobs", "shared", "json" }, name => Assert.Equal(scope.Top, Spot(name).Top));
    Assert.Equal(3 * BoxPlacements.GroupGap, BoxPlacements.ScopeGap);
  }

  [Fact]
  public void Sync_TopToBottom_PutsTheScopeAtTheTop_ThenOneGroupPerBuildUnitBelowIt_NearestFirst()
  {
    // Given
    BoxPlacements placements = new BoxPlacements();
    List<MapBoxViewModel> boxes = ScopeAndOthers();

    // When
    placements.Sync(boxes);

    // Then
    Rect Spot(string name) => placements.All[boxes.Single(box => box.Name == name).Key];
    Rect scope = Spot("Scope A").Union(Spot("Scope B"));
    Assert.Equal(LayoutOrientation.TopToBottom, placements.Orientation);
    Assert.Equal(scope.Bottom + BoxPlacements.ScopeGap, Spot("Elsewhere").Top);
    Assert.Equal(Spot("Elsewhere").Bottom + BoxPlacements.GroupGap, Spot("core").Top);
    Assert.Equal(Spot("shared").Bottom + BoxPlacements.GroupGap, Spot("json").Top);
  }

  [Fact]
  public void Orientation_Changed_LaysEveryBoxOutAgainAtTheNextSync()
  {
    // Given
    BoxPlacements placements = new BoxPlacements();
    List<MapBoxViewModel> boxes = Boxes("orders", "billing");
    placements.Sync(boxes);
    Point movedTo = new Point(900, 900);
    placements.Move("orders", movedTo);

    // When
    placements.Orientation = LayoutOrientation.LeftToRight;
    placements.Sync(boxes);

    // Then
    Assert.NotEqual(movedTo, placements.All["orders"].TopLeft);
  }

  [Fact]
  public void Orientation_SetToTheSameOne_KeepsEverySpot()
  {
    // Given
    BoxPlacements placements = new BoxPlacements();
    List<MapBoxViewModel> boxes = Boxes("orders", "billing");
    placements.Sync(boxes);
    Point movedTo = new Point(900, 900);
    placements.Move("orders", movedTo);

    // When
    placements.Orientation = LayoutOrientation.TopToBottom;
    placements.Sync(boxes);

    // Then
    Assert.Equal(movedTo, placements.All["orders"].TopLeft);
  }

  // Two boxes in the scope (Api's T:Scope), and one box from each place farther out, out of order.
  private static List<MapBoxViewModel> ScopeAndOthers()
  {
    ItemId ordersId = ItemId.Parse("orders");
    CodeOwnerRef api = CodeOwnerRef.ForBuildUnit(ordersId, ItemId.Parse("api"));
    return new List<MapBoxViewModel>
    {
      CodeBox(CodeBoxRef.ForOwner(CodeOwnerRef.ForPackage("json")), "json", ScopeDistance.OutsideSystem),
      CodeBox(CodeBoxRef.ForOwner(CodeOwnerRef.ForBuildUnit(ItemId.Parse("billing"), ItemId.Parse("shared"))), "shared", ScopeDistance.OtherComponent),
      CodeBox(CodeBoxRef.ForNode(api, CodeKey.Parse("T:Scope.A")), "Scope A", ScopeDistance.InScope),
      CodeBox(CodeBoxRef.ForOwner(CodeOwnerRef.ForBuildUnit(ordersId, ItemId.Parse("jobs"))), "jobs", ScopeDistance.OtherBuildUnit),
      CodeBox(CodeBoxRef.ForNode(api, CodeKey.Parse("T:Api.Elsewhere")), "Elsewhere", ScopeDistance.ElsewhereInBuildUnit),
      CodeBox(CodeBoxRef.ForOwner(CodeOwnerRef.ForBuildUnit(ordersId, ItemId.Parse("core"))), "core", ScopeDistance.OtherBuildUnit),
      CodeBox(CodeBoxRef.ForNode(api, CodeKey.Parse("T:Scope.B")), "Scope B", ScopeDistance.InScope),
    };
  }

  private static MapBoxViewModel CodeBox(CodeBoxRef box, string name, ScopeDistance distance)
  {
    CodeBoxDto dto = new CodeBoxDto(box, name, "«x»", null, CodeOwnership.Viewed, true, false, false, Array.Empty<CodeBoxDto>(), null, null, false, null, distance);
    return MapBoxViewModel.ForCode(dto);
  }

  private static List<MapBoxViewModel> Boxes(params string[] itemIds)
  {
    List<MapBoxViewModel> boxes = new List<MapBoxViewModel>();
    foreach (string itemId in itemIds)
    {
      ItemId id = ItemId.Parse(itemId);
      boxes.Add(new MapBoxViewModel(id, itemId));
    }

    return boxes;
  }

  [Fact]
  public void Sync_NestedKeys_KeepDraggedSpots()
  {
    // Given
    MapBoxViewModel closedOrder = NestedBoxLayoutTests.Leaf("T:Order");
    MapBoxViewModel root = NestedBoxLayoutTests.Leaf("T:Root");
    BoxPlacements placements = new BoxPlacements();
    placements.Sync(new[] { closedOrder, root });
    Point movedTo = new Point(600, 400);
    placements.Move(root.Key, movedTo);
    MapBoxViewModel expandedOrder = NestedBoxLayoutTests.Expanded("T:Order", NestedBoxLayoutTests.Leaf("M:Order.Save"));
    Point orderTopLeft = placements.All[closedOrder.Key].TopLeft;

    // When
    placements.Sync(new[] { expandedOrder, root });

    // Then
    Assert.Equal(movedTo, placements.All[root.Key].TopLeft);
    Assert.Equal(orderTopLeft, placements.All[expandedOrder.Key].TopLeft);
    Rect save = placements.All[expandedOrder.Children[0].Key];
    Assert.True(placements.All[expandedOrder.Key].Contains(save));
    Assert.Equal(expandedOrder.Children[0].Key, placements.BoxAt(save.Center));
  }

  [Fact]
  public void BoxesInside_GivesOnlyFullyEnclosedShownBoxesAtEveryOpenDepth()
  {
    // Given
    MapBoxViewModel order = NestedBoxLayoutTests.Expanded("T:Order", NestedBoxLayoutTests.Leaf("M:Order.Save"));
    MapBoxViewModel root = NestedBoxLayoutTests.Leaf("T:Root");
    BoxPlacements placements = new BoxPlacements();
    placements.Sync(new[] { order, root });
    placements.Move(root.Key, new Point(2000, 2000));
    Rect orderSpot = placements.All[order.Key];
    Rect aroundOrder = orderSpot.Inflate(1);
    Rect rootSpot = placements.All[root.Key];
    Rect overHalfOfRoot = new Rect(rootSpot.TopLeft, new Size(rootSpot.Width / 2, rootSpot.Height));

    // When
    IReadOnlyList<string> aroundOrderKeys = placements.BoxesInside(aroundOrder);
    IReadOnlyList<string> overHalfOfRootKeys = placements.BoxesInside(overHalfOfRoot);

    // Then
    Assert.Equal(new[] { order.Key, order.Children[0].Key }.Order(), aroundOrderKeys.Order());
    Assert.Empty(overHalfOfRootKeys);
  }

  [Fact]
  public void BoxesInside_LeavesOutChildrenOfAClosedBox()
  {
    // Given
    MapBoxViewModel closedOrder = NestedBoxLayoutTests.Leaf("T:Order");
    BoxPlacements placements = new BoxPlacements();
    placements.Sync(new[] { closedOrder });
    Rect aroundOrder = placements.All[closedOrder.Key].Inflate(1);

    // When
    IReadOnlyList<string> keys = placements.BoxesInside(aroundOrder);

    // Then
    Assert.Equal(new[] { closedOrder.Key }, keys);
  }

  [Fact]
  public void MoveAll_MovesEverySelectedBox()
  {
    // Given
    List<MapBoxViewModel> boxes = Boxes("orders", "billing", "shipping");
    BoxPlacements placements = new BoxPlacements();
    placements.Sync(boxes);
    Rect ordersBefore = placements.All[boxes[0].Key];
    Rect billingBefore = placements.All[boxes[1].Key];
    Rect shippingBefore = placements.All[boxes[2].Key];
    Vector delta = new Vector(120, 40);

    // When
    placements.MoveAll(new[] { boxes[0].Key, boxes[1].Key }, delta);

    // Then
    Assert.Equal(ordersBefore.TopLeft + delta, placements.All[boxes[0].Key].TopLeft);
    Assert.Equal(billingBefore.TopLeft + delta, placements.All[boxes[1].Key].TopLeft);
    Assert.Equal(shippingBefore, placements.All[boxes[2].Key]);
  }

  [Fact]
  public void DragFree_LetsAPackageLeaveItsGroupsBox()
  {
    // Given
    MapBoxViewModel group = NestedBoxLayoutTests.Expanded("T:Order", NestedBoxLayoutTests.Leaf("M:Order.Save"));
    string childKey = group.Children[0].Key;
    BoxPlacements placements = new BoxPlacements();
    placements.Sync(new[] { group });
    Rect groupBefore = placements.All[group.Key];
    Rect childBefore = placements.All[childKey];
    Vector delta = new Vector(-400, -300);

    // When
    placements.DragFree(new[] { childKey }, delta);

    // Then
    Assert.Equal(childBefore.TopLeft + delta, placements.All[childKey].TopLeft);
    Assert.False(groupBefore.Intersects(placements.All[childKey]));
    Assert.Equal(groupBefore, placements.All[group.Key]);
  }

  // A flow's root using Save() and Load(), both framed in one class box.
  private static List<MapBoxViewModel> FlowBoxes()
  {
    CodeOwnerRef api = CodeOwnerRef.ForBuildUnit(ItemId.Parse("orders"), ItemId.Parse("api"));
    CodeBoxRef store = CodeBoxRef.ForNode(api, CodeKey.Parse("T:Shop.Store"));
    FlowNodeDto save = FlowNode("0.0.0", "Save()") with { ClassBoxId = "box-0" };
    FlowNodeDto load = FlowNode("0.0.1", "Load()") with { ClassBoxId = "box-0" };
    FlowClassBoxDto frame = new FlowClassBoxDto("box-0", "Orders API › Shop.Store", store, "type:store", null);
    return new List<MapBoxViewModel>
    {
      MapBoxViewModel.ForClassBox(frame),
      MapBoxViewModel.ForFlowNode(FlowNode("0", "Place()")),
      MapBoxViewModel.ForFlowNode(save),
      MapBoxViewModel.ForFlowNode(load),
    };
  }

  // FlowBoxes, with a step under Save() and a step under that one.
  private static List<MapBoxViewModel> FlowBoxesWithSteps()
  {
    List<MapBoxViewModel> boxes = FlowBoxes();
    boxes.Add(MapBoxViewModel.ForFlowNode(FlowNode("0.0.0.0.0", "if saved")));
    boxes.Add(MapBoxViewModel.ForFlowNode(FlowNode("0.0.0.0.0.0.0", "return")));
    return boxes;
  }

  private static FlowNodeDto FlowNode(string path, string name)
  {
    return new FlowNodeDto(path, "step:" + path, FlowNodeKind.MemberUse, name, null, null, null, Array.Empty<FlowBranchDto>(), null, false, false, null, null, null);
  }

  [Fact]
  public void Sync_KeepsASavedRegionAtItsSpotAndLaysTheRestAroundIt()
  {
    // Given
    RegionArrangementDto arrangement = new RegionArrangementDto(X: 500, Y: 300, Width: 400, Height: 400);
    RegionLookDto look = new RegionLookDto(RegionShape.Circle, false, RegionBoxes.Color, arrangement, null, null);
    CodeBoxDto orders = RegionBoxes.Box(CodeOwnerRef.ForComponent(ItemId.Parse("orders")), "Orders");
    MapBoxViewModel region = MapBoxViewModel.ForCode(RegionBoxes.WithLook("domain", look, orders));
    MapBoxViewModel billing = new MapBoxViewModel(ItemId.Parse("billing"), "Billing");
    BoxPlacements placements = new BoxPlacements();

    // When
    placements.Sync(new[] { region, billing });

    // Then
    Rect domain = placements.All[region.Key];
    Assert.Equal(500, domain.Center.X, 3);
    Assert.Equal(300, domain.Center.Y, 3);
    Assert.True(domain.Width >= 400);
    Assert.True(domain.Contains(placements.All[region.Children[0].Key]));
    Assert.False(domain.Intersects(placements.All["billing"]));
  }

  [Fact]
  public void Sync_ARegionWithNoSavedSpot_StaysWhereItWasLaidOut()
  {
    // Given
    MapBoxViewModel region = MapBoxViewModel.ForCode(RegionBoxes.Circle("domain"));
    BoxPlacements placements = new BoxPlacements();
    placements.Sync(new[] { region });
    Rect before = placements.All[region.Key];

    // When
    placements.Sync(new[] { new MapBoxViewModel(ItemId.Parse("billing"), "Billing"), region });

    // Then
    Assert.Equal(before, placements.All[region.Key]);
  }

  [Theory]
  [InlineData("core")]
  [InlineData("ring")]
  [InlineData("outer")]
  public void Sync_WithAHiddenLayer_LeavesAGap(string hiddenId)
  {
    // Given
    CodeBoxDto orders = RegionBoxes.Box(CodeOwnerRef.ForComponent(ItemId.Parse("orders")), "Orders");
    MapBoxViewModel core = MapBoxViewModel.ForCode(RegionBoxes.Circle("core"));
    MapBoxViewModel ring = MapBoxViewModel.ForCode(RegionBoxes.WithLook("ring", RingAround("core"), orders));
    MapBoxViewModel outer = MapBoxViewModel.ForCode(RegionBoxes.WithLook("outer", RingAround("ring")));
    MapBoxViewModel[] layers = new[] { core, ring, outer };
    BoxPlacements placements = new BoxPlacements();
    placements.Sync(layers);
    Dictionary<string, Rect> before = new Dictionary<string, Rect>(placements.All);
    MapBoxViewModel hidden = layers.Single(layer => layer.Key == RegionBoxes.KeyOf(hiddenId));

    // When
    placements.Sync(layers.Except(new[] { hidden }).ToList(), new HashSet<string>(), new[] { hidden });

    // Then
    string[] hiddenKeys = hidden.WithDescendants().Select(box => box.Key).ToArray();
    Assert.Equal(before.Where(spot => !hiddenKeys.Contains(spot.Key)).OrderBy(spot => spot.Key), placements.All.OrderBy(spot => spot.Key));
    Assert.DoesNotContain(hidden.Key, placements.Regions.Outlines.Keys);
  }

  [Theory]
  [InlineData(10, 200)]
  [InlineData(0, 45)]
  [InlineData(45, 0)]
  public void TryRegions_TurningARegionFurther_PlacesEverythingAsTurningItAtOnce(double first, double then)
  {
    // Given
    MapBoxViewModel[] layers = OnionWithOrdersAndBilling();
    BoxPlacements turnedFurther = new BoxPlacements();
    turnedFurther.Sync(layers);
    turnedFurther.TryRegions(TurnRing(first));
    BoxPlacements turnedAtOnce = new BoxPlacements();
    turnedAtOnce.Sync(layers);

    // When
    turnedFurther.TryRegions(TurnRing(then));
    turnedAtOnce.TryRegions(TurnRing(then));

    // Then
    AssertSameSpots(turnedAtOnce, turnedFurther);
  }

  [Fact]
  public void TryRegions_TurningARegionOnceItsResized_KeepsTheNewSize()
  {
    // Given
    BoxPlacements placements = new BoxPlacements();
    placements.Sync(OnionWithOrdersAndBilling());
    placements.TryRegions(TurnRing(30));
    string ring = RegionBoxes.KeyOf("ring");
    RegionArrangementDto wide = new RegionArrangementDto(Rotation: 60, Width: 3000, Height: 3000);

    // When
    placements.TryRegions(new RegionTrial(new Dictionary<string, RegionArrangementDto> { [ring] = wide }));

    // Then
    Assert.Equal(3000, placements.Regions.Outlines[ring].Size.Width, 3);
    Assert.Equal(60, placements.Regions.Outlines[ring].Pose.Rotation, 3);
  }

  // A ring that holds two nodes, around a core that's turned itself and holds one.
  private static MapBoxViewModel[] OnionWithOrdersAndBilling()
  {
    CodeBoxDto orders = RegionBoxes.Box(CodeOwnerRef.ForComponent(ItemId.Parse("orders")), "Orders");
    CodeBoxDto billing = RegionBoxes.Box(CodeOwnerRef.ForComponent(ItemId.Parse("billing")), "Billing");
    CodeBoxDto stock = RegionBoxes.Box(CodeOwnerRef.ForComponent(ItemId.Parse("stock")), "Stock");
    RegionLookDto coreLook = new RegionLookDto(RegionShape.Hexagon, false, RegionBoxes.Color, new RegionArrangementDto(Rotation: -45), null, null);
    MapBoxViewModel core = MapBoxViewModel.ForCode(RegionBoxes.WithLook("core", coreLook, stock));
    MapBoxViewModel ring = MapBoxViewModel.ForCode(RegionBoxes.WithLook("ring", RingAround("core"), orders, billing));

    return new[] { core, ring };
  }

  private static RegionTrial TurnRing(double degrees)
  {
    RegionArrangementDto turned = new RegionArrangementDto(Rotation: degrees);

    return new RegionTrial(new Dictionary<string, RegionArrangementDto> { [RegionBoxes.KeyOf("ring")] = turned });
  }

  private static void AssertSameSpots(BoxPlacements expected, BoxPlacements actual)
  {
    foreach ((string key, Rect spot) in expected.All)
    {
      Assert.Equal(spot.X, actual.All[key].X, 6);
      Assert.Equal(spot.Y, actual.All[key].Y, 6);
      Assert.Equal(spot.Width, actual.All[key].Width, 6);
      Assert.Equal(spot.Height, actual.All[key].Height, 6);
    }

    foreach ((string key, Rect name) in expected.Regions.Names)
    {
      Assert.Equal(name.X, actual.Regions.Names[key].X, 6);
      Assert.Equal(name.Y, actual.Regions.Names[key].Y, 6);
    }
  }

  private static RegionLookDto RingAround(string middleId)
  {
    return new RegionLookDto(RegionShape.Circle, true, RegionBoxes.Color, new RegionArrangementDto(), null, ItemId.Parse(middleId));
  }

  [Fact]
  public void Sync_ABoxOpenInARegion_KeepsItsContentsInside()
  {
    // Given
    CodeOwnerRef api = CodeOwnerRef.ForBuildUnit(ItemId.Parse("orders"), ItemId.Parse("api"));
    CodeBoxDto type = RegionBoxes.Box(api, "Order") with { Ref = CodeBoxRef.ForNode(api, CodeKey.Parse("T:Shop.Order")) };
    CodeBoxDto open = RegionBoxes.Box(api, "Api", type) with { CanExpand = true, IsExpanded = true };
    MapBoxViewModel region = MapBoxViewModel.ForCode(RegionBoxes.Circle("domain", open));
    BoxPlacements placements = new BoxPlacements();

    // When
    placements.Sync(new[] { region });

    // Then
    MapBoxViewModel unit = region.Children[0];
    Assert.True(placements.All[region.Key].Contains(placements.All[unit.Key]));
    Assert.True(placements.All[unit.Key].Contains(placements.All[unit.Children[0].Key]));
  }

  [Fact]
  public void BoxAt_InAnOnionsMiddle_IsTheInnerLayer()
  {
    // Given
    RegionLookDto ringLook = new RegionLookDto(RegionShape.Circle, true, RegionBoxes.Color, new RegionArrangementDto(), null, ItemId.Parse("core"));
    MapBoxViewModel ring = MapBoxViewModel.ForCode(RegionBoxes.WithLook("ring", ringLook));
    MapBoxViewModel core = MapBoxViewModel.ForCode(RegionBoxes.Circle("core"));
    BoxPlacements placements = new BoxPlacements();

    // When
    placements.Sync(new[] { ring, core });

    // Then
    Rect outer = placements.All[ring.Key];
    Assert.Equal(core.Key, placements.BoxAt(outer.Center));
    Assert.Equal(ring.Key, placements.BoxAt(new Point(outer.Center.X, outer.Top + 5)));
    Assert.Null(placements.BoxAt(outer.TopLeft + new Vector(2, 2)));
  }

  [Fact]
  public void Sync_AClosedRegionInAMiddle_LeavesTheOuterEdgeWhereItWas()
  {
    // Given
    BoxPlacements placements = new BoxPlacements();
    RegionLookDto ringLook = new RegionLookDto(RegionShape.Circle, true, RegionBoxes.Color, new RegionArrangementDto(), null, ItemId.Parse("core"));
    MapBoxViewModel ring = MapBoxViewModel.ForCode(RegionBoxes.WithLook("ring", ringLook));
    CodeBoxDto[] nodes = Enumerable.Range(0, 6)
      .Select(number => RegionBoxes.Box(CodeOwnerRef.ForComponent(ItemId.Parse($"c-{number}")), "Component"))
      .ToArray();
    MapBoxViewModel open = MapBoxViewModel.ForCode(RegionBoxes.Circle("core", nodes));
    MapBoxViewModel closed = MapBoxViewModel.ForCode(RegionBoxes.Circle("core") with { IsExpanded = false });
    placements.Sync(new[] { ring, open });
    RegionOutline before = placements.Regions.Outlines[ring.Key];

    // When
    placements.Sync(new[] { ring, closed });

    // Then
    RegionOutline after = placements.Regions.Outlines[ring.Key];
    Assert.Equal(before.Size.Width, after.Size.Width, 0);
    Assert.True(after.MiddleOutline!.Size.Width < before.MiddleOutline!.Size.Width);
  }

  [Fact]
  public void BoxAt_InADividedRegion_IsTheSubRegion()
  {
    // Given
    RegionLookDto firstLook = new RegionLookDto(null, false, RegionBoxes.Color, new RegionArrangementDto(Share: 0.5), 1, null);
    RegionLookDto secondLook = firstLook with { SubRegionOrder = 2 };
    RegionLookDto ringLook = new RegionLookDto(RegionShape.Circle, true, RegionBoxes.Color, new RegionArrangementDto(), null, null);
    CodeBoxDto divided = RegionBoxes.WithLook("ring", ringLook, RegionBoxes.WithLook("first", firstLook), RegionBoxes.WithLook("second", secondLook));
    MapBoxViewModel ring = MapBoxViewModel.ForCode(divided);
    BoxPlacements placements = new BoxPlacements();

    // When
    placements.Sync(new[] { ring });

    // Then
    RegionOutline first = placements.Regions.Outlines[RegionBoxes.KeyOf("first")];
    RegionOutline second = placements.Regions.Outlines[RegionBoxes.KeyOf("second")];
    Assert.Equal(RegionBoxes.KeyOf("first"), placements.BoxAt(first.NameSpot));
    Assert.Equal(RegionBoxes.KeyOf("second"), placements.BoxAt(second.NameSpot));
  }

  [Fact]
  public void BoxesInside_ATurnedRegion_GoesByItsOutline()
  {
    // Given
    RegionArrangementDto arrangement = new RegionArrangementDto(X: 0, Y: 0, Rotation: 45, Width: 400, Height: 400);
    RegionLookDto look = new RegionLookDto(RegionShape.Rectangle, false, RegionBoxes.Color, arrangement, null, null);
    MapBoxViewModel region = MapBoxViewModel.ForCode(RegionBoxes.WithLook("layer", look));
    BoxPlacements placements = new BoxPlacements();

    // When
    placements.Sync(new[] { region });

    // Then
    Assert.Empty(placements.BoxesInside(new Rect(-210, -210, 420, 420)));
    Assert.Equal(new[] { region.Key }, placements.BoxesInside(new Rect(-300, -300, 600, 600)));
  }
}
