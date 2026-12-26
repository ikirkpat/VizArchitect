using VizArchitect.Core.CodeMaps;
using VizArchitect.Core.Systems;
using VizArchitect.Core.Systems.Integrations;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Tests.CodeMaps;

public class CodeMapBuilderTests
{
  private static readonly ItemId OrdersId = ItemId.Parse("orders");
  private static readonly ItemId ApiId = ItemId.Parse("api");
  private static readonly ItemId CoreId = ItemId.Parse("core");
  private static readonly CodeOwner Api = CodeOwner.ForBuildUnit(OrdersId, ApiId);
  private static readonly CodeOwner Core = CodeOwner.ForBuildUnit(OrdersId, CoreId);
  private static readonly DateTimeOffset GeneratedAt = new DateTimeOffset(2026, 11, 29, 9, 0, 0, TimeSpan.Zero);

  [Fact]
  public void Build_BuildUnit_NamespaceGrouping_ShowsTopNamespaces()
  {
    // Given
    SoftwareSystem system = SystemWithApiCode();

    // When
    CodeMap map = Build(system, CodeScope.ForBox(new CodeBoxKey(Api, null)));

    // Then
    Assert.Equal(new[] { "N:Shop" }, KeysOf(map.Boxes));
  }

  [Fact]
  public void Build_Namespace_ShowsInnerNamespacesAndTypes_NoFiles()
  {
    // Given
    SoftwareSystem system = SystemWithApiCode();

    // When
    CodeMap map = Build(system, NodeScope(Api, "N:Shop"));

    // Then
    Assert.Equal(new[] { "N:Shop.Orders", "T:Shop.Root" }, KeysOf(map.Boxes));
  }

  [Fact]
  public void Build_Type_ShowsNestedTypesAndMembers()
  {
    // Given
    SoftwareSystem system = SystemWithApiCode();

    // When
    CodeMap map = Build(system, NodeScope(Api, "T:Shop.Orders.Order"));

    // Then
    Assert.Equal(new[] { "T:Shop.Orders.Order.Line", "M:Shop.Orders.Order.Save" }, KeysOf(map.Boxes));
  }

  [Fact]
  public void Build_BuildUnit_FolderGrouping_ShowsTopFoldersAndFiles()
  {
    // Given
    SoftwareSystem system = SystemWithApiCode();

    // When
    CodeMap map = Build(system, CodeScope.ForBox(new CodeBoxKey(Api, null)), CodeGrouping.Folder);

    // Then
    Assert.Equal(new[] { "folder:Orders", "file:Root.cs" }, KeysOf(map.Boxes));
  }

  [Fact]
  public void Build_File_ShowsItsTypes()
  {
    // Given
    SoftwareSystem system = SystemWithApiCode();

    // When
    CodeMap map = Build(system, NodeScope(Api, "file:Orders/Order.cs"), CodeGrouping.Folder);

    // Then
    Assert.Equal(new[] { "T:Shop.Orders.Order" }, KeysOf(map.Boxes));
  }

  [Fact]
  public void Build_Boxes_CarryKindLabelAndKind()
  {
    // Given
    SoftwareSystem system = SystemWithApiCode();

    // When
    CodeMap map = Build(system, NodeScope(Api, "T:Shop.Orders.Order"));

    // Then
    CodeMapBox save = map.Boxes.Single(box => box.Key.Key!.Value == "M:Shop.Orders.Order.Save");
    Assert.Equal("Save()", save.Name);
    Assert.Equal("«method»", save.KindLabel);
    Assert.Equal(CodeNodeKind.Member, save.Kind);
    Assert.Equal(Api, save.Key.Owner);
    CodeMapBox line = map.Boxes.Single(box => box.Key.Key!.Value == "T:Shop.Orders.Order.Line");
    Assert.True(line.CanExpand);
  }

  [Fact]
  public void Build_Member_CannotExpand()
  {
    // Given
    SoftwareSystem system = SystemWithApiCode();

    // When
    CodeMap map = Build(system, NodeScope(Api, "T:Shop.Orders.Order"));

    // Then
    Assert.False(map.Boxes.Single(box => box.Kind == CodeNodeKind.Member).CanExpand);
  }

  [Fact]
  public void Build_NeverGenerated_IsEmpty()
  {
    // Given
    SoftwareSystem system = SystemWithApiCode();

    // When
    CodeMap map = Build(system, CodeScope.ForBox(new CodeBoxKey(Core, null)));

    // Then
    Assert.Empty(map.Boxes);
    Assert.Empty(map.Lines);
  }

  [Fact]
  public void Build_UnknownScope_Throws()
  {
    // Given
    SoftwareSystem system = SystemWithApiCode();

    // When / Then
    Assert.Throws<DomainRuleException>(() => Build(system, NodeScope(Api, "T:Nowhere")));
    Assert.Throws<DomainRuleException>(() => Build(system, CodeScope.ForBox(new CodeBoxKey(CodeOwner.ForBuildUnit(OrdersId, ItemId.Parse("nope")), null))));
  }

  [Fact]
  public void Build_Path_FollowsTheGrouping()
  {
    // Given
    SoftwareSystem system = SystemWithApiCode();

    // When
    CodeMap byNamespace = Build(system, NodeScope(Api, "T:Shop.Orders.Order"));
    CodeMap byFolder = Build(system, NodeScope(Api, "T:Shop.Orders.Order"), CodeGrouping.Folder);

    // Then
    Assert.Equal(new[] { "Orders API", "Shop", "Orders", "Order" }, byNamespace.Path.Select(crumb => crumb.Name));
    Assert.Equal(CodeScope.ForBox(new CodeBoxKey(Api, null)), byNamespace.Path[0].Scope);
    Assert.Equal(NodeScope(Api, "N:Shop"), byNamespace.Path[1].Scope);
    Assert.Equal(new[] { "Orders API", "Orders", "Order.cs", "Order" }, byFolder.Path.Select(crumb => crumb.Name));
  }

  [Fact]
  public void Build_PackageScope_ShowsTouchedNamespaces()
  {
    // Given
    SoftwareSystem system = SystemWithApiCode();
    CodeNode space = Node("N:Json", CodeNodeKind.Namespace, "«namespace»", "Json", null, null);
    CodeNode convert = Node("T:Json.Convert", CodeNodeKind.Type, "«class»", "Convert", "N:Json", null);
    ExternalPackage package = new ExternalPackage("Json", "1.0.0", false, new[] { space, convert });
    system.SetExternalPackages(new[] { package });
    CodeOwner owner = CodeOwner.ForPackage(package.Key);

    // When
    CodeMap map = Build(system, CodeScope.ForBox(new CodeBoxKey(owner, null)), CodeGrouping.Folder);

    // Then
    Assert.Equal(new[] { "N:Json" }, KeysOf(map.Boxes));
    Assert.Equal(new[] { "Json" }, map.Path.Select(crumb => crumb.Name));
    Assert.Equal(CodeOwnership.External, map.Boxes[0].Ownership);
  }

  [Fact]
  public void Lines_BetweenTheLinkedNodesThemselves_KeepTheirPattern()
  {
    // Given
    SoftwareSystem system = SystemWithApiCode(Calls(Api, "M:Shop.Orders.Order.Save", Api, "T:Shop.Orders.Order.Line", ItemKind.Type));

    // When
    CodeMap map = Build(system, NodeScope(Api, "T:Shop.Orders.Order"));

    // Then
    CodeMapLine line = Assert.Single(map.Lines);
    Assert.Equal(new CodeBoxKey(Api, CodeKey.Parse("M:Shop.Orders.Order.Save")), line.From);
    Assert.Equal(new CodeBoxKey(Api, CodeKey.Parse("T:Shop.Orders.Order.Line")), line.To);
    Assert.Equal(IntegrationCatalog.CallsId, line.PatternId);
    Assert.Equal(1, line.Count);
    Assert.Equal(new[] { new CodePatternCount(IntegrationCatalog.CallsId, 1) }, line.Breakdown);
  }

  [Fact]
  public void Lines_EndsInsideClosedTypes_OfEveryPattern_RollUpIntoOneReferencesLine()
  {
    // Given
    SoftwareSystem system = SystemWithApiCode(
      Calls(Api, "M:Shop.Root.Run", Api, "M:Shop.Orders.Order.Save", ItemKind.Member),
      Calls(Api, "M:Shop.Root.Run", Api, "M:Shop.Orders.Order.Line.Total", ItemKind.Member),
      Inherits(Api, "T:Shop.Root", Api, "T:Shop.Orders.Order"));

    // When
    CodeMap map = Build(system, NodeScope(Api, "N:Shop"));

    // Then
    CodeMapLine line = Assert.Single(map.Lines);
    Assert.Equal(new CodeBoxKey(Api, CodeKey.Parse("T:Shop.Root")), line.From);
    Assert.Equal(new CodeBoxKey(Api, CodeKey.Parse("N:Shop.Orders")), line.To);
    Assert.Equal(IntegrationCatalog.ReferencesId, line.PatternId);
    Assert.True(line.IsRollUp);
    Assert.Equal(3, line.Count);
    CodePatternCount[] breakdown = { new CodePatternCount(IntegrationCatalog.CallsId, 2), new CodePatternCount(IntegrationCatalog.InheritsId, 1) };
    Assert.Equal(breakdown, line.Breakdown);
  }

  [Fact]
  public void Lines_DirectLineBetweenOwnNodes_IsNotARollUp()
  {
    // Given
    SoftwareSystem system = SystemWithApiCode(Calls(Api, "M:Shop.Orders.Order.Save", Api, "T:Shop.Orders.Order.Line", ItemKind.Type));

    // When
    CodeMap map = Build(system, NodeScope(Api, "T:Shop.Orders.Order"));

    // Then
    CodeMapLine line = Assert.Single(map.Lines);
    Assert.Equal(IntegrationCatalog.CallsId, line.PatternId);
    Assert.False(line.IsRollUp);
  }

  [Fact]
  public void Lines_DirectAndRolledUpBetweenTheSameBoxes_StayApart()
  {
    // Given
    SoftwareSystem system = SystemWithApiCode(
      Inherits(Api, "T:Shop.Orders.Order", Api, "T:Shop.Root"),
      Calls(Api, "M:Shop.Orders.Order.Save", Api, "M:Shop.Root.Run", ItemKind.Member));

    // When
    CodeMap map = Build(system, NodeScope(Api, "N:Shop.Orders"));

    // Then
    CodeBoxKey order = new CodeBoxKey(Api, CodeKey.Parse("T:Shop.Orders.Order"));
    CodeBoxKey root = new CodeBoxKey(Api, CodeKey.Parse("T:Shop.Root"));
    Assert.All(map.Lines, line => Assert.Equal((order, root), (line.From, line.To)));
    Assert.Equal(new ItemId?[] { IntegrationCatalog.InheritsId, IntegrationCatalog.ReferencesId }, map.Lines.Select(line => line.PatternId));
    Assert.Equal(new[] { false, true }, map.Lines.Select(line => line.IsRollUp));
  }

  [Fact]
  public void Lines_InsideOneClosedBox_AreNotShown()
  {
    // Given
    SoftwareSystem system = SystemWithApiCode(Calls(Api, "M:Shop.Orders.Order.Save", Api, "M:Shop.Orders.Order.Line.Total", ItemKind.Member));

    // When
    CodeMap map = Build(system, NodeScope(Api, "N:Shop"));

    // Then
    Assert.Empty(map.Lines);
  }

  [Fact]
  public void Lines_SelfCall_FromEqualsTo()
  {
    // Given
    SoftwareSystem system = SystemWithApiCode(Calls(Api, "M:Shop.Root.Run", Api, "M:Shop.Root.Run", ItemKind.Member));

    // When
    CodeMap map = Build(system, NodeScope(Api, "T:Shop.Root"));

    // Then
    CodeMapLine line = Assert.Single(map.Lines);
    Assert.Equal(line.From, line.To);
    Assert.Equal(new CodeBoxKey(Api, CodeKey.Parse("M:Shop.Root.Run")), line.From);
  }

  [Fact]
  public void Lines_EndOffThisLevel_GoesToAnEdgeBox()
  {
    // Given
    SoftwareSystem system = SystemWithApiCode(Calls(Api, "M:Shop.Orders.Order.Save", Api, "T:Shop.Root", ItemKind.Type));

    // When
    CodeMap map = Build(system, NodeScope(Api, "T:Shop.Orders.Order"));

    // Then
    CodeBoxKey root = new CodeBoxKey(Api, CodeKey.Parse("T:Shop.Root"));
    CodeMapBox edge = Assert.Single(AllBoxesOf(map), box => box.IsAtEdge);
    Assert.Equal(root, edge.Key);
    Assert.Equal("Root", edge.Name);
    Assert.Equal(root, Assert.Single(map.Lines).To);
  }

  [Fact]
  public void Lines_EndOffThisLevel_AtAMember_GoToItsClosedParentAtTheEdge()
  {
    // Given
    SoftwareSystem system = SystemWithApiCode(Calls(Api, "M:Shop.Orders.Order.Save", Api, "M:Shop.Root.Run", ItemKind.Member));

    // When
    CodeMap map = Build(system, NodeScope(Api, "T:Shop.Orders.Order"));

    // Then
    CodeBoxKey root = new CodeBoxKey(Api, CodeKey.Parse("T:Shop.Root"));
    CodeMapBox edge = Assert.Single(AllBoxesOf(map), box => box.IsAtEdge);
    Assert.Equal(root, edge.Key);
    Assert.False(edge.IsExpanded);
    Assert.Empty(edge.Children);
    Assert.Equal(root, Assert.Single(map.Lines).To);
  }

  [Fact]
  public void Lines_EndOffThisLevel_AtAMember_ShowItInsideItsParent_WhenExpanded()
  {
    // Given
    SoftwareSystem system = SystemWithApiCode(Calls(Api, "M:Shop.Orders.Order.Save", Api, "M:Shop.Root.Run", ItemKind.Member));
    CodeBoxKey root = new CodeBoxKey(Api, CodeKey.Parse("T:Shop.Root"));

    // When
    CodeMap map = Build(system, NodeScope(Api, "T:Shop.Orders.Order"), expanded: new[] { root });

    // Then
    CodeBoxKey run = new CodeBoxKey(Api, CodeKey.Parse("M:Shop.Root.Run"));
    CodeMapBox edge = Assert.Single(AllBoxesOf(map), box => box.IsAtEdge);
    Assert.Equal(root, edge.Key);
    Assert.True(edge.IsExpanded);
    CodeMapBox member = Assert.Single(edge.Children);
    Assert.Equal(run, member.Key);
    Assert.Equal("Run()", member.Name);
    Assert.Equal(run, Assert.Single(map.Lines).To);
  }

  [Fact]
  public void Lines_EndOffThisLevel_AtANestedType_ShowItInsideItsParentAtTheEdge_WhenExpanded()
  {
    // Given
    SoftwareSystem system = SystemWithApiCode(
      Calls(Api, "M:Shop.Root.Run", Api, "M:Shop.Orders.Order.Save", ItemKind.Member),
      Calls(Api, "M:Shop.Root.Run", Api, "T:Shop.Orders.Order.Line", ItemKind.Type));
    CodeBoxKey order = new CodeBoxKey(Api, CodeKey.Parse("T:Shop.Orders.Order"));

    // When
    CodeMap map = Build(system, NodeScope(Api, "T:Shop.Root"), expanded: new[] { order });

    // Then
    CodeBoxKey line = new CodeBoxKey(Api, CodeKey.Parse("T:Shop.Orders.Order.Line"));
    CodeMapBox edge = Assert.Single(AllBoxesOf(map), box => box.Key == order);
    Assert.True(edge.IsAtEdge);
    Assert.True(edge.IsExpanded);
    Assert.Contains(line, edge.Children.Select(child => child.Key));
    Assert.Contains(map.Lines, mapLine => mapLine.To == line);
  }

  [Fact]
  public void Lines_EndOffThisLevel_AtANestedType_GoToItsClosedParentAtTheEdge()
  {
    // Given
    SoftwareSystem system = SystemWithApiCode(
      Calls(Api, "M:Shop.Root.Run", Api, "M:Shop.Orders.Order.Save", ItemKind.Member),
      Calls(Api, "M:Shop.Root.Run", Api, "T:Shop.Orders.Order.Line", ItemKind.Type));

    // When
    CodeMap map = Build(system, NodeScope(Api, "T:Shop.Root"));

    // Then
    CodeBoxKey order = new CodeBoxKey(Api, CodeKey.Parse("T:Shop.Orders.Order"));
    CodeMapBox edge = Assert.Single(AllBoxesOf(map), box => box.IsAtEdge);
    Assert.Equal(order, edge.Key);
    Assert.False(edge.IsExpanded);
    Assert.All(map.Lines, mapLine => Assert.Equal(order, mapLine.To));
  }

  [Fact]
  public void OtherBuildUnit_ClosedByDefault_LinesEndAtItsBox()
  {
    // Given
    SoftwareSystem system = SystemWithApiCode(Calls(Api, "M:Shop.Orders.Order.Save", Core, "M:Core.Store.Write", ItemKind.Member));
    GiveCoreCode(system);

    // When
    CodeMap map = Build(system, NodeScope(Api, "T:Shop.Orders.Order"));

    // Then
    CodeMapBox core = Assert.Single(AllBoxesOf(map), box => box.Key == new CodeBoxKey(Core, null));
    Assert.False(core.IsExpanded);
    Assert.Empty(core.Children);
    Assert.Equal(core.Key, Assert.Single(map.Lines).To);
  }

  [Fact]
  public void Package_ClosedByDefault_LinesEndAtItsBox()
  {
    // Given
    CodeOwner json = CodeOwner.ForPackage("json@1.0.0");
    SoftwareSystem system = SystemWithApiCode(Calls(Api, "M:Shop.Root.Run", json, "M:Json.Convert.Write", ItemKind.Member));
    GiveJsonPackage(system);

    // When
    CodeMap map = Build(system, NodeScope(Api, "T:Shop.Root"));

    // Then
    CodeMapBox package = Assert.Single(map.Boxes, box => box.Key == new CodeBoxKey(json, null));
    Assert.False(package.IsExpanded);
    Assert.Empty(package.Children);
    Assert.Equal(package.Key, Assert.Single(map.Lines).To);
  }

  [Fact]
  public void OtherBuildUnit_Expanded_InnerBoxesStartClosed()
  {
    // Given
    SoftwareSystem system = SystemWithApiCode(Calls(Api, "M:Shop.Orders.Order.Save", Core, "M:Core.Store.Write", ItemKind.Member));
    GiveCoreCode(system);

    // When
    CodeMap map = Build(system, NodeScope(Api, "T:Shop.Orders.Order"), expanded: new[] { new CodeBoxKey(Core, null) });

    // Then
    CodeMapBox core = Assert.Single(AllBoxesOf(map), box => box.Key == new CodeBoxKey(Core, null));
    CodeMapBox space = Assert.Single(core.Children);
    Assert.Equal("N:Core", space.Key.Key!.Value);
    Assert.False(space.IsExpanded);
    Assert.Empty(space.Children);
    Assert.Equal(space.Key, Assert.Single(map.Lines).To);
  }

  [Fact]
  public void OtherBuildUnit_Expanded_ShowsOnlyLinkedNodes_InTheirHoldingBoxes()
  {
    // Given
    SoftwareSystem system = SystemWithApiCode(Calls(Api, "M:Shop.Orders.Order.Save", Core, "M:Core.Store.Write", ItemKind.Member));
    GiveCoreCode(system);
    CodeBoxKey[] expanded =
    {
      new CodeBoxKey(Core, null),
      new CodeBoxKey(Core, CodeKey.Parse("N:Core")),
      new CodeBoxKey(Core, CodeKey.Parse("T:Core.Store")),
    };

    // When
    CodeMap map = Build(system, NodeScope(Api, "T:Shop.Orders.Order"), expanded: expanded);

    // Then
    CodeMapBox core = Assert.Single(AllBoxesOf(map), box => box.Key == new CodeBoxKey(Core, null));
    Assert.Equal("Orders Core", core.Name);
    Assert.Equal(CodeOwnership.OtherOwned, core.Ownership);
    Assert.True(core.IsExpanded);
    CodeMapBox space = Assert.Single(core.Children);
    Assert.Equal("N:Core", space.Key.Key!.Value);
    CodeMapBox store = Assert.Single(space.Children);
    CodeMapBox write = Assert.Single(store.Children);
    Assert.Equal("M:Core.Store.Write", write.Key.Key!.Value);
    Assert.Equal(CodeOwnership.OtherOwned, write.Ownership);
    Assert.Equal(write.Key, Assert.Single(map.Lines).To);
  }

  [Fact]
  public void Lines_IntoTheViewedBuildUnit_FromAnotherOne_Show()
  {
    // Given
    SoftwareSystem system = SystemWithApiCode();
    GiveCoreCode(system, Calls(Core, "M:Core.Store.Write", Api, "M:Shop.Orders.Order.Save", ItemKind.Member));

    // When
    CodeMap map = Build(system, CodeScope.ForBox(new CodeBoxKey(Api, null)));

    // Then
    CodeMapLine line = Assert.Single(map.Lines);
    Assert.Equal(new CodeBoxKey(Core, null), line.From);
    Assert.Equal(new CodeBoxKey(Api, CodeKey.Parse("N:Shop")), line.To);
  }

  [Fact]
  public void Package_Expanded_ShowsOnlyTouchedNodes()
  {
    // Given
    CodeOwner json = CodeOwner.ForPackage("json@1.0.0");
    SoftwareSystem system = SystemWithApiCode(Calls(Api, "M:Shop.Root.Run", json, "M:Json.Convert.Write", ItemKind.Member));
    GiveJsonPackage(system);
    CodeBoxKey[] expanded =
    {
      new CodeBoxKey(json, null),
      new CodeBoxKey(json, CodeKey.Parse("N:Json")),
      new CodeBoxKey(json, CodeKey.Parse("T:Json.Convert")),
    };

    // When
    CodeMap map = Build(system, NodeScope(Api, "T:Shop.Root"), expanded: expanded);

    // Then
    CodeMapBox package = Assert.Single(map.Boxes, box => box.Key == new CodeBoxKey(json, null));
    Assert.Equal(CodeOwnership.External, package.Ownership);
    Assert.Equal("«external package»", package.KindLabel);
    CodeMapBox space = Assert.Single(package.Children);
    CodeMapBox convert = Assert.Single(space.Children);
    Assert.Equal("M:Json.Convert.Write", Assert.Single(convert.Children).Key.Key!.Value);
  }

  [Fact]
  public void ComponentScope_ShowsBuildUnitsPackagesAndRolledUpLines()
  {
    // Given
    CodeOwner json = CodeOwner.ForPackage("json@1.0.0");
    SoftwareSystem system = SystemWithApiCode(
      Calls(Api, "M:Shop.Root.Run", json, "M:Json.Convert.Write", ItemKind.Member),
      Calls(Api, "M:Shop.Orders.Order.Save", Core, "M:Core.Store.Write", ItemKind.Member),
      Calls(Api, "M:Shop.Root.Run", Core, "M:Core.Store.Write", ItemKind.Member));
    GiveCoreCode(system);
    GiveJsonPackage(system);

    // When
    CodeMap map = Build(system, CodeScope.ForComponent(OrdersId));

    // Then
    Assert.Equal(
      new[] { new CodeBoxKey(Api, null), new CodeBoxKey(Core, null), new CodeBoxKey(json, null) },
      map.Boxes.Select(box => box.Key));
    Assert.False(map.Boxes.Single(box => box.Key.Owner == json).IsExpanded);
    Assert.False(map.Boxes.Single(box => box.Key.Owner == json).IsAtEdge);
    Assert.Equal(CodeOwnership.External, map.Boxes.Single(box => box.Key.Owner == json).Ownership);
    CodeMapLine toCore = Assert.Single(map.Lines, line => line.To == new CodeBoxKey(Core, null));
    Assert.Equal(new CodeBoxKey(Api, null), toCore.From);
    Assert.Equal(IntegrationCatalog.PackageReferenceId, toCore.PatternId);
    Assert.True(toCore.IsRollUp);
    Assert.Equal(2, toCore.Count);
    CodeMapLine toJson = Assert.Single(map.Lines, line => line.To == new CodeBoxKey(json, null));
    Assert.Equal(IntegrationCatalog.PackageReferenceId, toJson.PatternId);
    Assert.Empty(map.Path);
  }

  [Fact]
  public void ComponentScope_OtherComponentsEnd_IsAnEdgeBox()
  {
    // Given
    ItemId billingId = ItemId.Parse("billing");
    CodeOwner shared = CodeOwner.ForBuildUnit(billingId, ItemId.Parse("shared"));
    SoftwareSystem system = SystemWithApiCode(Calls(Api, "M:Shop.Root.Run", shared, "M:Shared.Money.Add", ItemKind.Member));
    system.AddComponent(billingId, "Billing", null);
    system.AddBuildUnit(billingId, ItemId.Parse("shared"), "Shared", null, null);
    CodeNode money = Node("T:Shared.Money", CodeNodeKind.Type, "«struct»", "Money", null, null);
    CodeNode add = Node("M:Shared.Money.Add", CodeNodeKind.Member, "«method»", "Add()", "T:Shared.Money", "T:Shared.Money");
    system.SetBuildUnitCode(billingId, ItemId.Parse("shared"), new BuildUnitCode(GeneratedAt, null, new[] { money, add }, Array.Empty<Integration>()));

    // When
    CodeMap map = Build(system, CodeScope.ForComponent(OrdersId));

    // Then
    CodeMapBox edge = Assert.Single(AllBoxesOf(map), box => box.IsAtEdge);
    Assert.Equal(new CodeBoxKey(shared, null), edge.Key);
    Assert.Equal("Shared", edge.Name);
    Assert.Equal(CodeOwnership.OtherOwned, edge.Ownership);
    Assert.Equal(edge.Key, Assert.Single(map.Lines).To);
  }

  [Fact]
  public void Expanded_BoxHoldsItsChildren()
  {
    // Given
    SoftwareSystem system = SystemWithApiCode();
    CodeBoxKey orders = new CodeBoxKey(Api, CodeKey.Parse("N:Shop.Orders"));

    // When
    CodeMap map = Build(system, NodeScope(Api, "N:Shop"), expanded: new[] { orders });

    // Then
    CodeMapBox box = map.Boxes.Single(candidate => candidate.Key == orders);
    Assert.True(box.IsExpanded);
    Assert.Equal(new[] { "T:Shop.Orders.Order" }, KeysOf(box.Children));
    Assert.False(map.Boxes.Single(candidate => candidate.Key.Key!.Value == "T:Shop.Root").IsExpanded);
  }

  [Fact]
  public void Expanded_InsideExpanded_Nests()
  {
    // Given
    SoftwareSystem system = SystemWithApiCode();
    CodeBoxKey orders = new CodeBoxKey(Api, CodeKey.Parse("N:Shop.Orders"));
    CodeBoxKey order = new CodeBoxKey(Api, CodeKey.Parse("T:Shop.Orders.Order"));

    // When
    CodeMap map = Build(system, NodeScope(Api, "N:Shop"), expanded: new[] { orders, order });

    // Then
    CodeMapBox orderBox = Assert.Single(map.Boxes.Single(box => box.Key == orders).Children);
    Assert.True(orderBox.IsExpanded);
    Assert.Equal(new[] { "T:Shop.Orders.Order.Line", "M:Shop.Orders.Order.Save" }, KeysOf(orderBox.Children));
  }

  [Fact]
  public void Expanded_LinesStartAtInnerBoxes()
  {
    // Given
    SoftwareSystem system = SystemWithApiCode(Calls(Api, "M:Shop.Orders.Order.Save", Api, "M:Shop.Root.Run", ItemKind.Member));
    CodeBoxKey orders = new CodeBoxKey(Api, CodeKey.Parse("N:Shop.Orders"));

    // When
    CodeMap map = Build(system, NodeScope(Api, "N:Shop"), expanded: new[] { orders });

    // Then
    CodeMapLine line = Assert.Single(map.Lines);
    Assert.Equal(new CodeBoxKey(Api, CodeKey.Parse("T:Shop.Orders.Order")), line.From);
    Assert.Equal(new CodeBoxKey(Api, CodeKey.Parse("T:Shop.Root")), line.To);
  }

  [Fact]
  public void Expanded_MemberIsIgnored()
  {
    // Given
    SoftwareSystem system = SystemWithApiCode();
    CodeBoxKey save = new CodeBoxKey(Api, CodeKey.Parse("M:Shop.Orders.Order.Save"));

    // When
    CodeMap map = Build(system, NodeScope(Api, "T:Shop.Orders.Order"), expanded: new[] { save });

    // Then
    CodeMapBox box = map.Boxes.Single(candidate => candidate.Key == save);
    Assert.False(box.IsExpanded);
    Assert.Empty(box.Children);
  }

  [Fact]
  public void ComponentScope_ExpandedBuildUnit_ShowsItsTopGroups()
  {
    // Given
    SoftwareSystem system = SystemWithApiCode(Calls(Api, "M:Shop.Root.Run", Core, "M:Core.Store.Write", ItemKind.Member));
    GiveCoreCode(system);
    CodeBoxKey api = new CodeBoxKey(Api, null);

    // When
    CodeMap map = Build(system, CodeScope.ForComponent(OrdersId), expanded: new[] { api });

    // Then
    CodeMapBox box = map.Boxes.Single(candidate => candidate.Key == api);
    Assert.True(box.IsExpanded);
    Assert.Equal(new[] { "N:Shop" }, KeysOf(box.Children));
    Assert.Equal(new CodeBoxKey(Api, CodeKey.Parse("N:Shop")), Assert.Single(map.Lines).From);
  }

  [Fact]
  public void ComponentScope_ExpandedBuildUnitNamespaceToClosedBuildUnit_IsAReferencesLine()
  {
    // Given
    SoftwareSystem system = SystemWithApiCode(Calls(Api, "M:Shop.Root.Run", Core, "M:Core.Store.Write", ItemKind.Member));
    GiveCoreCode(system);
    CodeBoxKey api = new CodeBoxKey(Api, null);

    // When
    CodeMap map = Build(system, CodeScope.ForComponent(OrdersId), expanded: new[] { api });

    // Then
    CodeMapLine line = Assert.Single(map.Lines);
    Assert.Equal(new CodeBoxKey(Api, CodeKey.Parse("N:Shop")), line.From);
    Assert.Equal(new CodeBoxKey(Core, null), line.To);
    Assert.Equal(IntegrationCatalog.ReferencesId, line.PatternId);
    Assert.True(line.IsRollUp);
  }

  [Fact]
  public void BoxScope_ClosedNamespaceToEdgeBuildUnit_IsAReferencesLine()
  {
    // Given
    SoftwareSystem system = SystemWithApiCode(Calls(Api, "M:Shop.Root.Run", Core, "M:Core.Store.Write", ItemKind.Member));
    GiveCoreCode(system);

    // When
    CodeMap map = Build(system, CodeScope.ForBox(new CodeBoxKey(Api, null)));

    // Then
    CodeMapLine line = Assert.Single(map.Lines);
    Assert.Equal(new CodeBoxKey(Api, CodeKey.Parse("N:Shop")), line.From);
    Assert.Equal(new CodeBoxKey(Core, null), line.To);
    Assert.Equal(IntegrationCatalog.ReferencesId, line.PatternId);
  }

  [Fact]
  public void ComponentScope_ExpandedPackage_ShowsTouchedNodes()
  {
    // Given
    CodeOwner json = CodeOwner.ForPackage("json@1.0.0");
    SoftwareSystem system = SystemWithApiCode(Calls(Api, "M:Shop.Root.Run", json, "M:Json.Convert.Write", ItemKind.Member));
    GiveJsonPackage(system);
    CodeBoxKey package = new CodeBoxKey(json, null);

    // When
    CodeMap map = Build(system, CodeScope.ForComponent(OrdersId), expanded: new[] { package });

    // Then
    CodeMapBox box = map.Boxes.Single(candidate => candidate.Key == package);
    Assert.True(box.IsExpanded);
    Assert.Equal(new[] { "N:Json" }, KeysOf(box.Children));
    Assert.Equal(new CodeBoxKey(json, CodeKey.Parse("N:Json")), Assert.Single(map.Lines).To);
  }

  [Fact]
  public void Ownership_NodesInTheScopeAreViewed_AndEdgeNodesElsewhereInTheBuildUnitAreOtherOwned()
  {
    // Given
    SoftwareSystem system = SystemWithApiCode(Calls(Api, "M:Shop.Orders.Order.Save", Api, "M:Shop.Root.Run", ItemKind.Member));

    // When
    CodeMap map = Build(system, NodeScope(Api, "T:Shop.Orders.Order"));

    // Then
    IEnumerable<CodeMapBox> inScope = map.Boxes.Where(box => !box.Key.Owner.IsComponent).SelectMany(Flatten);
    Assert.All(inScope, box => Assert.Equal(CodeOwnership.Viewed, box.Ownership));
    IEnumerable<CodeMapBox> outside = map.Boxes.Where(box => box.Key.Owner.IsComponent).SelectMany(Flatten);
    Assert.All(outside, box => Assert.Equal(CodeOwnership.OtherOwned, box.Ownership));
    CodeMapBox root = Assert.Single(AllBoxesOf(map), box => box.IsAtEdge);
    Assert.Equal("T:Shop.Root", root.Key.Key!.Value);
  }

  [Fact]
  public void Ownership_OtherBuildUnits_AreOtherOwned()
  {
    // Given
    SoftwareSystem system = SystemWithApiCode(Calls(Api, "M:Shop.Root.Run", Core, "M:Core.Store.Write", ItemKind.Member));
    GiveCoreCode(system);

    // When
    CodeMap map = Build(system, NodeScope(Api, "T:Shop.Root"), expanded: new[] { new CodeBoxKey(Core, null) });

    // Then
    CodeMapBox core = AllBoxesOf(map).Single(box => box.Key == new CodeBoxKey(Core, null));
    Assert.All(core.Children.SelectMany(Flatten).Append(core), box => Assert.Equal(CodeOwnership.OtherOwned, box.Ownership));
  }

  [Fact]
  public void Ownership_Packages_AreExternal()
  {
    // Given
    CodeOwner json = CodeOwner.ForPackage("json@1.0.0");
    SoftwareSystem system = SystemWithApiCode(Calls(Api, "M:Shop.Root.Run", json, "M:Json.Convert.Write", ItemKind.Member));
    GiveJsonPackage(system);

    // When
    CodeMap map = Build(system, NodeScope(Api, "T:Shop.Root"), expanded: new[] { new CodeBoxKey(json, null) });

    // Then
    CodeMapBox package = map.Boxes.Single(box => box.Key.Owner == json);
    Assert.All(package.Children.SelectMany(Flatten).Append(package), box => Assert.Equal(CodeOwnership.External, box.Ownership));
  }

  [Fact]
  public void BuildUnitBox_CarriesLastGeneratedProblemAndNewMark()
  {
    // Given
    SoftwareSystem system = SystemWithApiCode(Calls(Api, "M:Shop.Root.Run", Core, "M:Core.Store.Write", ItemKind.Member));
    GiveCoreCode(system);
    system.SetBuildUnitCodeProblem(OrdersId, CoreId, "Not restored.");
    BuildUnitKey[] markedNew = { new BuildUnitKey(OrdersId, CoreId) };

    // When
    CodeMap componentLevel = Build(system, CodeScope.ForComponent(OrdersId), markedNew: markedNew);
    CodeBoxKey[] expanded = { new CodeBoxKey(Core, null) };
    CodeMap apiLevel = Build(system, NodeScope(Api, "T:Shop.Root"), expanded: expanded, markedNew: markedNew);

    // Then
    BuildUnitStatus api = AllBoxesOf(componentLevel).Single(box => box.Key == new CodeBoxKey(Api, null)).Status!;
    Assert.Equal(GeneratedAt, api.LastGeneratedAt);
    Assert.Null(api.CodeProblem);
    Assert.False(api.IsMarkedNew);
    BuildUnitStatus core = AllBoxesOf(componentLevel).Single(box => box.Key == new CodeBoxKey(Core, null)).Status!;
    Assert.Equal("Not restored.", core.CodeProblem);
    Assert.True(core.IsMarkedNew);
    CodeMapBox coreOnApiLevel = AllBoxesOf(apiLevel).Single(box => box.Key == new CodeBoxKey(Core, null));
    Assert.Equal(core, coreOnApiLevel.Status);
    Assert.Null(coreOnApiLevel.Children[0].Status);
  }

  [Fact]
  public void Mismatch_FarEndNotFound_LineHasMismatchAndStandInBox()
  {
    // Given
    SoftwareSystem system = SystemWithApiCode(Calls(Api, "M:Shop.Root.Run", Core, "M:Core.Store.Gone", ItemKind.Member));
    GiveCoreCode(system);

    // When
    CodeMap map = Build(system, NodeScope(Api, "T:Shop.Root"), expanded: new[] { new CodeBoxKey(Core, null) });

    // Then
    CodeMapLine line = Assert.Single(map.Lines);
    Assert.NotNull(line.Mismatch);
    CodeMismatch mismatch = line.Mismatch;
    Assert.Equal(new BuildUnitKey(OrdersId, CoreId), mismatch.BuildUnit);
    Assert.Equal("Orders Core", mismatch.BuildUnitName);
    Assert.Equal(GeneratedAt, mismatch.LastGeneratedAt);
    Assert.True(mismatch.CanRefresh);
    CodeMapBox core = AllBoxesOf(map).Single(box => box.Key == new CodeBoxKey(Core, null));
    CodeMapBox standIn = Assert.Single(core.Children);
    Assert.Equal(line.To, standIn.Key);
    Assert.Equal("Core.Store.Gone", standIn.Name);
    Assert.Equal(CodeNodeKind.Member, standIn.Kind);
  }

  [Theory]
  [InlineData(false)]
  [InlineData(true)]
  public void Mismatch_InABuildUnitOfTheComponentsLevel_EndsAtItsOwnBox(bool isExpanded)
  {
    // Given
    CodeBoxKey coreBox = new CodeBoxKey(Core, null);
    SoftwareSystem system = SystemWithApiCode(Calls(Api, "M:Shop.Root.Run", Core, "M:Core.Store.Gone", ItemKind.Member));
    GiveCoreCode(system);
    CodeBoxKey[] expanded = isExpanded ? new[] { coreBox } : Array.Empty<CodeBoxKey>();

    // When
    CodeMap map = Build(system, CodeScope.ForComponent(OrdersId), expanded: expanded);

    // Then
    CodeMapBox core = Assert.Single(AllBoxesOf(map), box => box.Key == coreBox);
    Assert.Equal(isExpanded, core.IsExpanded);
    CodeMapLine line = Assert.Single(map.Lines);
    Assert.Equal(coreBox, line.To);
    Assert.NotNull(line.Mismatch);
  }

  [Fact]
  public void Mismatch_NeverGenerated_HasNoTime()
  {
    // Given
    SoftwareSystem system = SystemWithApiCode(Calls(Api, "M:Shop.Root.Run", Core, "M:Core.Store.Write", ItemKind.Member));

    // When
    CodeMap map = Build(system, NodeScope(Api, "T:Shop.Root"));

    // Then
    CodeMismatch? mismatch = Assert.Single(map.Lines).Mismatch;
    Assert.NotNull(mismatch);
    Assert.Null(mismatch.LastGeneratedAt);
    Assert.True(mismatch.CanRefresh);
  }

  [Fact]
  public void Mismatch_BuildUnitGone_CannotRefresh()
  {
    // Given
    CodeOwner gone = CodeOwner.ForBuildUnit(OrdersId, ItemId.Parse("gone"));
    SoftwareSystem system = SystemWithApiCode(Calls(Api, "M:Shop.Root.Run", gone, "M:Gone.Thing.Do", ItemKind.Member));

    // When
    CodeMap map = Build(system, NodeScope(Api, "T:Shop.Root"));
    CodeMap componentLevel = Build(system, CodeScope.ForComponent(OrdersId));

    // Then
    CodeMapLine line = Assert.Single(map.Lines);
    Assert.NotNull(line.Mismatch);
    CodeMismatch mismatch = line.Mismatch;
    Assert.False(mismatch.CanRefresh);
    Assert.Equal("gone", mismatch.BuildUnitName);
    CodeMapBox standIn = AllBoxesOf(map).Single(box => box.Key == line.To);
    Assert.True(standIn.IsAtEdge);
    Assert.NotNull(Assert.Single(componentLevel.Lines).Mismatch);
  }

  [Fact]
  public void Mismatch_FarEndNowFound_IsGone()
  {
    // Given
    SoftwareSystem system = SystemWithApiCode(Calls(Api, "M:Shop.Root.Run", Core, "M:Core.Store.Write", ItemKind.Member));
    GiveCoreCode(system);

    // When
    CodeMap map = Build(system, NodeScope(Api, "T:Shop.Root"));

    // Then
    Assert.Null(Assert.Single(map.Lines).Mismatch);
  }

  [Fact]
  public void PlatformPackage_Hidden_LeavesOutItsBoxAndLines()
  {
    // Given
    CodeOwner json = CodeOwner.ForPackage("json@1.0.0");
    SoftwareSystem system = SystemWithApiCode(Calls(Api, "M:Shop.Root.Run", json, "M:Json.Convert.Write", ItemKind.Member));
    GiveJsonPackage(system, isPlatform: true);

    // When
    CodeMap map = Build(system, NodeScope(Api, "T:Shop.Root"));
    CodeMap componentLevel = Build(system, CodeScope.ForComponent(OrdersId));

    // Then
    Assert.DoesNotContain(map.Boxes, box => box.Key.Owner == json);
    Assert.Empty(map.Lines);
    Assert.DoesNotContain(componentLevel.Boxes, box => box.Key.Owner == json);
  }

  [Fact]
  public void PlatformPackage_Shown_Appears()
  {
    // Given
    CodeOwner json = CodeOwner.ForPackage("json@1.0.0");
    SoftwareSystem system = SystemWithApiCode(Calls(Api, "M:Shop.Root.Run", json, "M:Json.Convert.Write", ItemKind.Member));
    GiveJsonPackage(system, isPlatform: true);

    // When
    CodeMap map = Build(system, NodeScope(Api, "T:Shop.Root"), showsPlatformLibraries: true);

    // Then
    Assert.Contains(map.Boxes, box => box.Key.Owner == json);
    Assert.Single(map.Lines);
  }

  [Fact]
  public void ExternalPackages_Hidden_LeavesOutTheirBoxesAndLines()
  {
    // Given
    CodeOwner json = CodeOwner.ForPackage("json@1.0.0");
    SoftwareSystem system = SystemWithApiCode(
      Calls(Api, "M:Shop.Root.Run", json, "M:Json.Convert.Write", ItemKind.Member),
      Calls(Api, "M:Shop.Root.Run", Core, "M:Core.Store.Write", ItemKind.Member));
    GiveCoreCode(system);
    GiveJsonPackage(system);

    // When
    CodeMap map = Build(system, NodeScope(Api, "T:Shop.Root"), showsExternalPackages: false);
    CodeMap componentLevel = Build(system, CodeScope.ForComponent(OrdersId), showsExternalPackages: false);

    // Then
    Assert.DoesNotContain(AllBoxesOf(map), box => box.Key.Owner == json);
    Assert.Single(map.Lines);
    Assert.Contains(AllBoxesOf(map), box => box.Key.Owner == Core);
    Assert.DoesNotContain(AllBoxesOf(componentLevel), box => box.Key.Owner == json);
  }

  [Fact]
  public void OtherBuildUnits_Hidden_LeavesOutTheirBoxesAndLinesToAndFromThem()
  {
    // Given
    CodeOwner json = CodeOwner.ForPackage("json@1.0.0");
    SoftwareSystem system = SystemWithApiCode(
      Calls(Api, "M:Shop.Root.Run", json, "M:Json.Convert.Write", ItemKind.Member),
      Calls(Api, "M:Shop.Root.Run", Core, "M:Core.Store.Write", ItemKind.Member));
    GiveCoreCode(system, Calls(Core, "M:Core.Store.Read", Api, "M:Shop.Root.Run", ItemKind.Member));
    GiveJsonPackage(system);

    // When
    CodeMap map = Build(system, NodeScope(Api, "N:Shop"), showsOtherBuildUnits: false);

    // Then
    Assert.DoesNotContain(map.Boxes, box => box.Key.Owner == Core);
    CodeMapLine line = Assert.Single(map.Lines);
    Assert.Equal(json, line.To.Owner);
  }

  [Fact]
  public void OtherBuildUnits_Hidden_DoesNotChangeTheComponentLevel()
  {
    // Given
    SoftwareSystem system = SystemWithApiCode(Calls(Api, "M:Shop.Root.Run", Core, "M:Core.Store.Write", ItemKind.Member));
    GiveCoreCode(system);

    // When
    CodeMap map = Build(system, CodeScope.ForComponent(OrdersId), showsOtherBuildUnits: false);

    // Then
    Assert.Contains(map.Boxes, box => box.Key.Owner == Core);
    Assert.Single(map.Lines);
  }

  [Fact]
  public void ExternalPackages_Hidden_HidesPlatformLibrariesToo()
  {
    // Given
    CodeOwner json = CodeOwner.ForPackage("json@1.0.0");
    SoftwareSystem system = SystemWithApiCode(Calls(Api, "M:Shop.Root.Run", json, "M:Json.Convert.Write", ItemKind.Member));
    GiveJsonPackage(system, isPlatform: true);

    // When
    CodeMap map = Build(system, NodeScope(Api, "T:Shop.Root"), showsPlatformLibraries: true, showsExternalPackages: false);

    // Then
    Assert.Empty(map.Lines);
  }

  [Fact]
  public void TypeBox_CarriesWhatItInheritsAndImplements()
  {
    // Given
    CodeOwner json = CodeOwner.ForPackage("json@1.0.0");
    SoftwareSystem system = SystemWithApiCode(
      Inherits(Api, "T:Shop.Orders.Order", Core, "T:Core.Store"),
      Implements(Api, "T:Shop.Orders.Order", json, "T:Json.Convert"),
      Implements(Api, "T:Shop.Orders.Order", Core, "T:Core.IGone"));
    GiveCoreCode(system);
    GiveJsonPackage(system);

    // When
    CodeMap map = Build(system, NodeScope(Api, "N:Shop.Orders"));

    // Then
    CodeBaseTypes baseTypes = map.Boxes.Single(box => box.Key.Key?.Value == "T:Shop.Orders.Order").BaseTypes!;
    Assert.Equal(new[] { "Store" }, baseTypes.Inherits);
    Assert.Equal(new[] { "Convert", "Core.IGone" }, baseTypes.Implements);
  }

  [Fact]
  public void TypeBox_ShowsItsBaseTypes_EvenWhenExternalPackagesAreHidden()
  {
    // Given
    CodeOwner json = CodeOwner.ForPackage("json@1.0.0");
    SoftwareSystem system = SystemWithApiCode(Implements(Api, "T:Shop.Orders.Order", json, "T:Json.Convert"));
    GiveJsonPackage(system, isPlatform: true);

    // When
    CodeMap map = Build(system, NodeScope(Api, "N:Shop.Orders"), showsExternalPackages: false);

    // Then
    CodeMapBox order = map.Boxes.Single(box => box.Key.Key?.Value == "T:Shop.Orders.Order");
    Assert.Equal(new[] { "Convert" }, order.BaseTypes!.Implements);
  }

  [Fact]
  public void TypeBox_WithNoBaseTypes_AndOtherBoxes_HaveNone()
  {
    // Given
    SoftwareSystem system = SystemWithApiCode();

    // When
    CodeMap map = Build(system, NodeScope(Api, "T:Shop.Orders.Order"));

    // Then
    Assert.All(map.Boxes, box => Assert.Null(box.BaseTypes));
  }

  [Fact]
  public void ComponentScope_SavedLinkAndRollUpBetweenTheSameBuildUnits_AreOneLine()
  {
    // Given
    SoftwareSystem system = SystemWithApiCode(
      Calls(Api, "M:Shop.Orders.Order.Save", Core, "M:Core.Store.Write", ItemKind.Member),
      Calls(Api, "M:Shop.Root.Run", Core, "M:Core.Store.Write", ItemKind.Member));
    GiveCoreCode(system);
    Integration saved = SourceReference(ApiId, CoreId);
    system.AddIntegration(saved);

    // When
    CodeMap map = Build(system, CodeScope.ForComponent(OrdersId));

    // Then
    CodeMapLine line = Assert.Single(map.Lines);
    Assert.Equal(new CodeBoxKey(Api, null), line.From);
    Assert.Equal(new CodeBoxKey(Core, null), line.To);
    Assert.Equal(saved, line.SavedLink);
    Assert.Equal(IntegrationCatalog.PackageReferenceId, line.PatternId);
    Assert.True(line.IsRollUp);
    Assert.Equal(2, line.Count);
    Assert.False(line.IsMissingReference);
  }

  [Fact]
  public void ComponentScope_TwoSavedLinksBetweenTheSameBuildUnits_EachGetsTheRollUp()
  {
    // Given
    SoftwareSystem system = SystemWithApiCode(Calls(Api, "M:Shop.Root.Run", Core, "M:Core.Store.Write", ItemKind.Member));
    GiveCoreCode(system);
    Integration sourceReference = SourceReference(ApiId, CoreId);
    Integration packageManager = new Integration(LinkEnd.ForBuildUnit(OrdersId, ApiId), IntegrationCatalog.PackageManagerId, LinkEnd.ForBuildUnit(OrdersId, CoreId), IntegrationCatalog.PackageId, IntegrationCatalog.PackageReferenceId);
    system.AddIntegration(sourceReference);
    system.AddIntegration(packageManager);

    // When
    CodeMap map = Build(system, CodeScope.ForComponent(OrdersId));

    // Then
    Assert.Equal(new[] { packageManager, sourceReference }.OrderBy(link => link.SourcePointId.Value), map.Lines.Select(line => line.SavedLink!).OrderBy(link => link.SourcePointId.Value));
    Assert.All(map.Lines, line => Assert.Equal(1, line.Count));
    Assert.All(map.Lines, line => Assert.True(line.IsRollUp));
  }

  [Fact]
  public void ComponentScope_SavedLinkWithNoCodeLinks_IsItsOwnLine()
  {
    // Given
    SoftwareSystem system = SystemWithApiCode();
    GiveCoreCode(system);
    Integration saved = SourceReference(ApiId, CoreId);
    system.AddIntegration(saved);

    // When
    CodeMap map = Build(system, CodeScope.ForComponent(OrdersId));

    // Then
    CodeMapLine line = Assert.Single(map.Lines);
    Assert.Equal(saved, line.SavedLink);
    Assert.Equal(IntegrationCatalog.PackageReferenceId, line.PatternId);
    Assert.False(line.IsRollUp);
    Assert.Equal(1, line.Count);
  }

  [Fact]
  public void ComponentScope_SavedLinkToAnotherComponentsBuildUnit_EndsAtItsEdgeBox()
  {
    // Given
    ItemId billingId = ItemId.Parse("billing");
    ItemId sharedId = ItemId.Parse("shared");
    SoftwareSystem system = SystemWithApiCode();
    system.AddComponent(billingId, "Billing", null);
    system.AddBuildUnit(billingId, sharedId, "Shared", null, null);
    system.ReplaceCodeSourceReferences(LinkEnd.ForBuildUnit(OrdersId, ApiId), new[] { LinkEnd.ForBuildUnit(billingId, sharedId) });

    // When
    CodeMap map = Build(system, CodeScope.ForComponent(OrdersId));

    // Then
    CodeBoxKey shared = new CodeBoxKey(CodeOwner.ForBuildUnit(billingId, sharedId), null);
    CodeMapBox edge = Assert.Single(AllBoxesOf(map), box => box.IsAtEdge);
    Assert.Equal(shared, edge.Key);
    CodeMapLine line = Assert.Single(map.Lines);
    Assert.Equal(shared, line.To);
    Assert.NotNull(line.SavedLink);
  }

  [Fact]
  public void ComponentScope_RollUpBetweenBuildUnitsWithNoSavedLink_IsMissingReference()
  {
    // Given
    SoftwareSystem system = SystemWithApiCode(Calls(Api, "M:Shop.Root.Run", Core, "M:Core.Store.Write", ItemKind.Member));
    GiveCoreCode(system);

    // When
    CodeMap map = Build(system, CodeScope.ForComponent(OrdersId));

    // Then
    CodeMapLine line = Assert.Single(map.Lines);
    Assert.Null(line.SavedLink);
    Assert.True(line.IsMissingReference);
  }

  [Fact]
  public void ComponentScope_RollUpIntoAPackage_IsNotMissingReference()
  {
    // Given
    CodeOwner json = CodeOwner.ForPackage("json@1.0.0");
    SoftwareSystem system = SystemWithApiCode(Calls(Api, "M:Shop.Root.Run", json, "M:Json.Convert.Write", ItemKind.Member));
    GiveJsonPackage(system);

    // When
    CodeMap map = Build(system, CodeScope.ForComponent(OrdersId));

    // Then
    CodeMapLine line = Assert.Single(map.Lines);
    Assert.Equal(IntegrationCatalog.PackageReferenceId, line.PatternId);
    Assert.False(line.IsMissingReference);
  }

  [Fact]
  public void ComponentScope_PackageReferenceBreakdown_IsReferencesWithItsFoundPatternsUnderIt()
  {
    // Given
    SoftwareSystem system = SystemWithApiCode(
      Calls(Api, "M:Shop.Orders.Order.Save", Core, "M:Core.Store.Write", ItemKind.Member),
      Calls(Api, "M:Shop.Root.Run", Core, "M:Core.Store.Write", ItemKind.Member),
      Inherits(Api, "T:Shop.Orders.Order", Core, "T:Core.Store"));
    GiveCoreCode(system);

    // When
    CodeMap map = Build(system, CodeScope.ForComponent(OrdersId));

    // Then
    CodeMapLine line = Assert.Single(map.Lines);
    CodePatternCount references = Assert.Single(line.Breakdown);
    Assert.Equal(IntegrationCatalog.ReferencesId, references.PatternId);
    Assert.Equal(3, references.Count);
    Assert.Equal(new[] { new CodePatternCount(IntegrationCatalog.CallsId, 2), new CodePatternCount(IntegrationCatalog.InheritsId, 1) }, references.Parts);
  }

  [Fact]
  public void BoxScope_ReferencesBreakdown_IsTheFoundPatternsWithNoParts()
  {
    // Given
    SoftwareSystem system = SystemWithApiCode(
      Calls(Api, "M:Shop.Root.Run", Api, "M:Shop.Orders.Order.Save", ItemKind.Member),
      Inherits(Api, "T:Shop.Root", Api, "T:Shop.Orders.Order"));

    // When
    CodeMap map = Build(system, NodeScope(Api, "N:Shop"));

    // Then
    CodeMapLine line = Assert.Single(map.Lines);
    Assert.Equal(new[] { IntegrationCatalog.CallsId, IntegrationCatalog.InheritsId }, line.Breakdown.Select(count => count.PatternId));
    Assert.All(line.Breakdown, count => Assert.Empty(count.Parts));
  }

  [Fact]
  public void ComponentScope_AfterTheSavedLinkIsRemoved_TheRollUpIsMissingReference()
  {
    // Given
    SoftwareSystem system = SystemWithApiCode(Calls(Api, "M:Shop.Root.Run", Core, "M:Core.Store.Write", ItemKind.Member));
    GiveCoreCode(system);
    Integration saved = SourceReference(ApiId, CoreId);
    system.AddIntegration(saved);

    // When
    system.RemoveIntegration(saved);
    CodeMap map = Build(system, CodeScope.ForComponent(OrdersId));

    // Then
    CodeMapLine line = Assert.Single(map.Lines);
    Assert.Null(line.SavedLink);
    Assert.Equal(IntegrationCatalog.PackageReferenceId, line.PatternId);
    Assert.True(line.IsMissingReference);
  }

  [Fact]
  public void ComponentScope_SelfCallInsideAClosedBuildUnit_IsNotShown()
  {
    // Given
    SoftwareSystem system = SystemWithApiCode(Calls(Api, "M:Shop.Root.Run", Api, "M:Shop.Root.Run", ItemKind.Member));

    // When
    CodeMap map = Build(system, CodeScope.ForComponent(OrdersId));

    // Then
    Assert.Empty(map.Lines);
  }

  [Fact]
  public void Distance_OnACodeLevel_RunsFromTheScopeOutThroughTheSystemTree()
  {
    // Given
    ItemId billingId = ItemId.Parse("billing");
    CodeOwner shared = CodeOwner.ForBuildUnit(billingId, ItemId.Parse("shared"));
    CodeOwner json = CodeOwner.ForPackage("json@1.0.0");
    SoftwareSystem system = SystemWithApiCode(
      Calls(Api, "M:Shop.Orders.Order.Save", Api, "M:Shop.Root.Run", ItemKind.Member),
      Calls(Api, "M:Shop.Orders.Order.Save", Core, "M:Core.Store.Write", ItemKind.Member),
      Calls(Api, "M:Shop.Orders.Order.Save", shared, "M:Shared.Money.Add", ItemKind.Member),
      Calls(Api, "M:Shop.Orders.Order.Save", json, "M:Json.Convert.Write", ItemKind.Member));
    GiveCoreCode(system);
    GiveJsonPackage(system);
    system.AddComponent(billingId, "Billing", null);
    system.AddBuildUnit(billingId, ItemId.Parse("shared"), "Shared", null, null);

    // When
    CodeMap map = Build(system, NodeScope(Api, "T:Shop.Orders.Order"));

    // Then
    Assert.All(map.Boxes.Where(box => box.Key.Owner == Api), box => Assert.Equal(ScopeDistance.InScope, box.Distance));
    Assert.Equal(ScopeDistance.ElsewhereInBuildUnit, map.Boxes.Single(box => box.Key == ComponentBox(OrdersId)).Distance);
    Assert.Equal(ScopeDistance.OtherComponent, map.Boxes.Single(box => box.Key == ComponentBox(billingId)).Distance);
    Assert.Equal(ScopeDistance.OutsideSystem, map.Boxes.Single(box => box.Key.Owner == json).Distance);
  }

  [Fact]
  public void Distance_OnAComponentLevel_ItsBuildUnitsAreInScope_OtherComponentsAndPackagesFarther()
  {
    // Given
    ItemId billingId = ItemId.Parse("billing");
    CodeOwner shared = CodeOwner.ForBuildUnit(billingId, ItemId.Parse("shared"));
    CodeOwner json = CodeOwner.ForPackage("json@1.0.0");
    SoftwareSystem system = SystemWithApiCode(
      Calls(Api, "M:Shop.Root.Run", shared, "M:Shared.Money.Add", ItemKind.Member),
      Calls(Api, "M:Shop.Root.Run", json, "M:Json.Convert.Write", ItemKind.Member));
    GiveJsonPackage(system);
    system.AddComponent(billingId, "Billing", null);
    system.AddBuildUnit(billingId, ItemId.Parse("shared"), "Shared", null, null);

    // When
    CodeMap map = Build(system, CodeScope.ForComponent(OrdersId));

    // Then
    Assert.Equal(ScopeDistance.InScope, map.Boxes.Single(box => box.Key.Owner == Api).Distance);
    Assert.Equal(ScopeDistance.InScope, map.Boxes.Single(box => box.Key.Owner == Core).Distance);
    Assert.Equal(ScopeDistance.OtherComponent, map.Boxes.Single(box => box.Key == ComponentBox(billingId)).Distance);
    Assert.Equal(ScopeDistance.OutsideSystem, map.Boxes.Single(box => box.Key.Owner == json).Distance);
  }

  [Fact]
  public void Context_EdgeNodeElsewhereInItsBuildUnit_SitsInItsNamespace_InItsBuildUnit_InItsComponent()
  {
    // Given
    SoftwareSystem system = SystemWithApiCode(Calls(Api, "M:Shop.Orders.Order.Save", Api, "T:Shop.Root", ItemKind.Type));

    // When
    CodeMap map = Build(system, NodeScope(Api, "T:Shop.Orders.Order"));

    // Then
    CodeMapBox orders = Assert.Single(map.Boxes, box => box.Key == ComponentBox(OrdersId));
    Assert.Equal("Orders", orders.Name);
    Assert.Equal(CodeMapBuilder.ComponentKindLabel, orders.KindLabel);
    Assert.True(orders.IsContext);
    Assert.True(orders.IsExpanded);
    CodeMapBox api = Assert.Single(orders.Children);
    Assert.Equal(new CodeBoxKey(Api, null), api.Key);
    Assert.True(api.IsContext);
    Assert.True(api.IsExpanded);
    CodeMapBox shop = Assert.Single(api.Children);
    Assert.Equal(new CodeBoxKey(Api, CodeKey.Parse("N:Shop")), shop.Key);
    Assert.True(shop.IsContext);
    CodeMapBox root = Assert.Single(shop.Children);
    Assert.Equal(new CodeBoxKey(Api, CodeKey.Parse("T:Shop.Root")), root.Key);
    Assert.False(root.IsContext);
    Assert.True(root.IsAtEdge);
    Assert.Equal(root.Key, Assert.Single(map.Lines).To);
  }

  [Fact]
  public void Context_OtherBuildUnitOfTheSameComponent_SitsClosedInTheSameComponentBox()
  {
    // Given
    SoftwareSystem system = SystemWithApiCode(
      Calls(Api, "M:Shop.Orders.Order.Save", Api, "M:Shop.Root.Run", ItemKind.Member),
      Calls(Api, "M:Shop.Orders.Order.Save", Core, "M:Core.Store.Write", ItemKind.Member));
    GiveCoreCode(system);

    // When
    CodeMap map = Build(system, NodeScope(Api, "T:Shop.Orders.Order"));

    // Then
    CodeMapBox orders = Assert.Single(map.Boxes, box => box.Key == ComponentBox(OrdersId));
    Assert.Equal(new[] { new CodeBoxKey(Api, null), new CodeBoxKey(Core, null) }, orders.Children.Select(box => box.Key));
    CodeMapBox core = orders.Children[1];
    Assert.False(core.IsExpanded);
    Assert.False(core.IsContext);
    Assert.Contains(map.Lines, line => line.To == core.Key);
  }

  [Fact]
  public void Context_OtherComponentsBuildUnit_SitsInItsOwnComponentBox_AndPackagesStayOnTheirOwn()
  {
    // Given
    ItemId billingId = ItemId.Parse("billing");
    CodeOwner shared = CodeOwner.ForBuildUnit(billingId, ItemId.Parse("shared"));
    CodeOwner json = CodeOwner.ForPackage("json@1.0.0");
    SoftwareSystem system = SystemWithApiCode(
      Calls(Api, "M:Shop.Orders.Order.Save", shared, "M:Shared.Money.Add", ItemKind.Member),
      Calls(Api, "M:Shop.Orders.Order.Save", json, "M:Json.Convert.Write", ItemKind.Member));
    GiveJsonPackage(system);
    system.AddComponent(billingId, "Billing", null);
    system.AddBuildUnit(billingId, ItemId.Parse("shared"), "Shared", null, null);

    // When
    CodeMap map = Build(system, NodeScope(Api, "T:Shop.Orders.Order"));

    // Then
    CodeMapBox billing = Assert.Single(map.Boxes, box => box.Key == ComponentBox(billingId));
    Assert.Equal("Billing", billing.Name);
    Assert.Equal(new CodeBoxKey(shared, null), Assert.Single(billing.Children).Key);
    Assert.Contains(map.Boxes, box => box.Key == new CodeBoxKey(json, null));
    Assert.Equal(ScopeDistance.OtherComponent, billing.Distance);
  }

  [Fact]
  public void Context_CollapsedComponentBox_HoldsNothing_AndItsLinesEndAtIt()
  {
    // Given
    SoftwareSystem system = SystemWithApiCode(
      Calls(Api, "M:Shop.Orders.Order.Save", Api, "M:Shop.Root.Run", ItemKind.Member),
      Calls(Api, "M:Shop.Orders.Order.Save", Core, "M:Core.Store.Write", ItemKind.Member));
    GiveCoreCode(system);

    // When
    CodeMap map = Build(system, NodeScope(Api, "T:Shop.Orders.Order"), collapsed: new[] { ComponentBox(OrdersId) });

    // Then
    CodeMapBox orders = Assert.Single(map.Boxes, box => box.Key == ComponentBox(OrdersId));
    Assert.False(orders.IsExpanded);
    Assert.Empty(orders.Children);
    CodeMapLine line = Assert.Single(map.Lines);
    Assert.Equal(orders.Key, line.To);
    Assert.Equal(2, line.Count);
  }

  [Fact]
  public void Context_CollapsedNamespace_HoldsNothing_AndItsLinesEndAtIt()
  {
    // Given
    SoftwareSystem system = SystemWithApiCode(Calls(Api, "M:Shop.Orders.Order.Save", Api, "M:Shop.Root.Run", ItemKind.Member));
    CodeBoxKey shop = new CodeBoxKey(Api, CodeKey.Parse("N:Shop"));

    // When
    CodeMap map = Build(system, NodeScope(Api, "T:Shop.Orders.Order"), collapsed: new[] { shop });

    // Then
    CodeMapBox shopBox = map.Boxes.SelectMany(Flatten).Single(box => box.Key == shop);
    Assert.False(shopBox.IsExpanded);
    Assert.Empty(shopBox.Children);
    Assert.Equal(shop, Assert.Single(map.Lines).To);
  }

  [Fact]
  public void Context_OnAComponentLevel_OtherComponentsBuildUnitSitsInItsComponentBox()
  {
    // Given
    ItemId billingId = ItemId.Parse("billing");
    CodeOwner shared = CodeOwner.ForBuildUnit(billingId, ItemId.Parse("shared"));
    SoftwareSystem system = SystemWithApiCode(Calls(Api, "M:Shop.Root.Run", shared, "M:Shared.Money.Add", ItemKind.Member));
    system.AddComponent(billingId, "Billing", null);
    system.AddBuildUnit(billingId, ItemId.Parse("shared"), "Shared", null, null);

    // When
    CodeMap map = Build(system, CodeScope.ForComponent(OrdersId));
    CodeMap collapsed = Build(system, CodeScope.ForComponent(OrdersId), collapsed: new[] { ComponentBox(billingId) });

    // Then
    CodeMapBox billing = Assert.Single(map.Boxes, box => box.Key == ComponentBox(billingId));
    Assert.Equal(new CodeBoxKey(shared, null), Assert.Single(billing.Children).Key);
    Assert.Equal(new CodeBoxKey(shared, null), Assert.Single(map.Lines).To);
    Assert.Equal(ComponentBox(billingId), Assert.Single(collapsed.Lines).To);
    Assert.DoesNotContain(map.Boxes, box => box.Key == ComponentBox(OrdersId));
  }

  [Fact]
  public void ComponentScope_ExpandedBuildUnitOfAnotherComponent_ShowsTouchedNodes()
  {
    // Given
    ItemId billingId = ItemId.Parse("billing");
    ItemId sharedId = ItemId.Parse("shared");
    CodeOwner shared = CodeOwner.ForBuildUnit(billingId, sharedId);
    SoftwareSystem system = SystemWithApiCode(Calls(Api, "M:Shop.Root.Run", shared, "M:Shared.Money.Add", ItemKind.Member));
    system.AddComponent(billingId, "Billing", null);
    system.AddBuildUnit(billingId, sharedId, "Shared", null, null);
    CodeNode[] sharedNodes =
    {
      Node("N:Shared", CodeNodeKind.Namespace, "«namespace»", "Shared", null, null),
      Node("T:Shared.Money", CodeNodeKind.Type, "«class»", "Money", "N:Shared", null),
      Node("M:Shared.Money.Add", CodeNodeKind.Member, "«method»", "Add()", "T:Shared.Money", "T:Shared.Money"),
    };
    system.SetBuildUnitCode(billingId, sharedId, new BuildUnitCode(GeneratedAt, null, sharedNodes, Array.Empty<Integration>()));
    CodeBoxKey sharedBox = new CodeBoxKey(shared, null);

    // When
    CodeMap map = Build(system, CodeScope.ForComponent(OrdersId), expanded: new[] { sharedBox });

    // Then
    CodeMapBox box = map.Boxes.SelectMany(Flatten).Single(candidate => candidate.Key == sharedBox);
    Assert.True(box.IsExpanded);
    Assert.Equal(new[] { "N:Shared" }, KeysOf(box.Children));
    Assert.Equal(new CodeBoxKey(shared, CodeKey.Parse("N:Shared")), Assert.Single(map.Lines).To);
  }

  [Fact]
  public void SystemScope_CodeLinksBetweenComponents_RollUpIntoReferencesCodeInLines()
  {
    // Given
    ItemId billingId = ItemId.Parse("billing");
    CodeOwner shared = CodeOwner.ForBuildUnit(billingId, ItemId.Parse("shared"));
    CodeOwner json = CodeOwner.ForPackage("json@1.0.0");
    SoftwareSystem system = SystemWithApiCode(
      Calls(Api, "M:Shop.Root.Run", shared, "M:Shared.Money.Add", ItemKind.Member),
      Inherits(Api, "T:Shop.Root", shared, "T:Shared.Money"),
      Calls(Api, "M:Shop.Root.Run", Core, "M:Core.Store.Write", ItemKind.Member),
      Calls(Api, "M:Shop.Root.Run", json, "M:Json.Convert.Write", ItemKind.Member));
    GiveCoreCode(system);
    GiveJsonPackage(system);
    system.AddComponent(billingId, "Billing", null);
    system.AddBuildUnit(billingId, ItemId.Parse("shared"), "Shared", null, null);

    // When
    CodeMap map = Build(system, CodeScope.ForSystem());

    // Then
    Assert.Equal(new[] { ComponentBox(OrdersId), ComponentBox(billingId) }, map.Boxes.Select(box => box.Key));
    CodeMapLine line = Assert.Single(map.Lines);
    Assert.Equal((ComponentBox(OrdersId), ComponentBox(billingId)), (line.From, line.To));
    Assert.Equal(IntegrationCatalog.ReferencesCodeInId, line.PatternId);
    Assert.True(line.IsRollUp);
    Assert.Equal(2, line.Count);
    CodePatternCount packageReference = Assert.Single(line.Breakdown);
    Assert.Equal(IntegrationCatalog.PackageReferenceId, packageReference.PatternId);
    Assert.Equal(new[] { IntegrationCatalog.CallsId, IntegrationCatalog.InheritsId }, packageReference.Parts.Select(part => part.PatternId));
  }

  [Fact]
  public void ComponentScope_SavedLinkComingInFromAnotherComponent_SharesTheRolledUpLine_WithNoWarning()
  {
    // Given
    ItemId billingId = ItemId.Parse("billing");
    ItemId sharedId = ItemId.Parse("shared");
    CodeOwner shared = CodeOwner.ForBuildUnit(billingId, sharedId);
    SoftwareSystem system = SystemWithApiCode();
    system.AddComponent(billingId, "Billing", null);
    system.AddBuildUnit(billingId, sharedId, "Shared", null, null);
    CodeNode money = Node("T:Shared.Money", CodeNodeKind.Type, "«class»", "Money", null, null);
    Integration call = Calls(shared, "T:Shared.Money", Api, "T:Shop.Root", ItemKind.Type);
    system.SetBuildUnitCode(billingId, sharedId, new BuildUnitCode(GeneratedAt, null, new[] { money }, new[] { call }));
    system.ReplaceCodeSourceReferences(LinkEnd.ForBuildUnit(billingId, sharedId), new[] { LinkEnd.ForBuildUnit(OrdersId, ApiId) });

    // When
    CodeMap map = Build(system, CodeScope.ForComponent(OrdersId));

    // Then
    CodeMapLine line = Assert.Single(map.Lines);
    Assert.Equal((new CodeBoxKey(shared, null), new CodeBoxKey(Api, null)), (line.From, line.To));
    Assert.NotNull(line.SavedLink);
    Assert.False(line.IsMissingReference);
    Assert.True(line.IsRollUp);
  }

  [Fact]
  public void ComponentScope_SavedLinkComingInFromAnotherComponent_WithNoCode_IsStillDrawn()
  {
    // Given
    ItemId billingId = ItemId.Parse("billing");
    ItemId sharedId = ItemId.Parse("shared");
    SoftwareSystem system = SystemWithApiCode();
    system.AddComponent(billingId, "Billing", null);
    system.AddBuildUnit(billingId, sharedId, "Shared", null, null);
    system.ReplaceCodeSourceReferences(LinkEnd.ForBuildUnit(billingId, sharedId), new[] { LinkEnd.ForBuildUnit(OrdersId, CoreId) });

    // When
    CodeMap map = Build(system, CodeScope.ForComponent(OrdersId));

    // Then
    CodeMapLine line = Assert.Single(map.Lines);
    Assert.Equal((new CodeBoxKey(CodeOwner.ForBuildUnit(billingId, sharedId), null), new CodeBoxKey(Core, null)), (line.From, line.To));
    Assert.NotNull(line.SavedLink);
    CodeMapBox billing = Assert.Single(map.Boxes, box => box.Key == ComponentBox(billingId));
    Assert.Equal(new CodeBoxKey(CodeOwner.ForBuildUnit(billingId, sharedId), null), Assert.Single(billing.Children).Key);
  }

  private static CodeBoxKey ComponentBox(ItemId componentId) => new CodeBoxKey(CodeOwner.ForComponent(componentId), null);

  private static Integration SourceReference(ItemId sourceId, ItemId targetId)
  {
    LinkEnd source = LinkEnd.ForBuildUnit(OrdersId, sourceId);
    LinkEnd target = LinkEnd.ForBuildUnit(OrdersId, targetId);
    return new Integration(source, IntegrationCatalog.SourceReferenceId, target, IntegrationCatalog.SourceCodeId, IntegrationCatalog.PackageReferenceId);
  }

  // Every box on a level, at any depth: boxes from outside the scope sit inside their context.
  private static List<CodeMapBox> AllBoxesOf(CodeMap map) => map.Boxes.SelectMany(Flatten).ToList();

  private static IEnumerable<CodeMapBox> Flatten(CodeMapBox box)
  {
    return box.Children.SelectMany(Flatten).Prepend(box);
  }

  internal static void GiveCoreCode(SoftwareSystem system, params Integration[] links)
  {
    CodeNode[] nodes =
    {
      Node("N:Core", CodeNodeKind.Namespace, "«namespace»", "Core", null, null),
      Node("T:Core.Store", CodeNodeKind.Type, "«class»", "Store", "N:Core", null),
      Node("M:Core.Store.Write", CodeNodeKind.Member, "«method»", "Write()", "T:Core.Store", "T:Core.Store"),
      Node("M:Core.Store.Read", CodeNodeKind.Member, "«method»", "Read()", "T:Core.Store", "T:Core.Store"),
      Node("T:Core.Other", CodeNodeKind.Type, "«class»", "Other", "N:Core", null),
    };

    system.SetBuildUnitCode(OrdersId, CoreId, new BuildUnitCode(GeneratedAt, null, nodes, links));
  }

  internal static void GiveJsonPackage(SoftwareSystem system, bool isPlatform = false)
  {
    CodeNode[] nodes =
    {
      Node("N:Json", CodeNodeKind.Namespace, "«namespace»", "Json", null, null),
      Node("T:Json.Convert", CodeNodeKind.Type, "«class»", "Convert", "N:Json", null),
      Node("M:Json.Convert.Write", CodeNodeKind.Member, "«method»", "Write()", "T:Json.Convert", "T:Json.Convert"),
    };

    system.SetExternalPackages(new[] { new ExternalPackage("Json", "1.0.0", isPlatform, nodes) });
  }

  internal static SoftwareSystem SystemWithApiCode(params Integration[] links)
  {
    SoftwareSystem system = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);
    system.AddComponent(OrdersId, "Orders", null);
    system.AddBuildUnit(OrdersId, ApiId, "Orders API", null, null);
    system.AddBuildUnit(OrdersId, CoreId, "Orders Core", null, null);

    CodeNode[] nodes =
    {
      Node("N:Shop", CodeNodeKind.Namespace, "«namespace»", "Shop", null, null),
      Node("N:Shop.Orders", CodeNodeKind.Namespace, "«namespace»", "Orders", "N:Shop", null),
      Node("folder:Orders", CodeNodeKind.Folder, "«folder»", "Orders", null, null),
      Node("file:Orders/Order.cs", CodeNodeKind.File, "«file»", "Order.cs", null, "folder:Orders"),
      Node("file:Root.cs", CodeNodeKind.File, "«file»", "Root.cs", null, null),
      Node("T:Shop.Orders.Order", CodeNodeKind.Type, "«class»", "Order", "N:Shop.Orders", "file:Orders/Order.cs"),
      Node("T:Shop.Orders.Order.Line", CodeNodeKind.Type, "«class»", "Line", "T:Shop.Orders.Order", "T:Shop.Orders.Order"),
      Node("M:Shop.Orders.Order.Save", CodeNodeKind.Member, "«method»", "Save()", "T:Shop.Orders.Order", "T:Shop.Orders.Order"),
      Node("M:Shop.Orders.Order.Line.Total", CodeNodeKind.Member, "«property»", "Total", "T:Shop.Orders.Order.Line", "T:Shop.Orders.Order.Line"),
      Node("T:Shop.Root", CodeNodeKind.Type, "«class»", "Root", "N:Shop", "file:Root.cs"),
      Node("M:Shop.Root.Run", CodeNodeKind.Member, "«method»", "Run()", "T:Shop.Root", "T:Shop.Root"),
    };

    system.SetBuildUnitCode(OrdersId, ApiId, new BuildUnitCode(GeneratedAt, null, nodes, links));
    return system;
  }

  internal static CodeNode Node(string key, CodeNodeKind kind, string label, string name, string? namespaceParent, string? folderParent)
  {
    CodeKey? namespaceKey = namespaceParent is null ? null : CodeKey.Parse(namespaceParent);
    CodeKey? folderKey = folderParent is null ? null : CodeKey.Parse(folderParent);
    return new CodeNode(CodeKey.Parse(key), kind, label, name, namespaceKey, folderKey);
  }

  internal static CodeScope NodeScope(CodeOwner owner, string key)
  {
    return CodeScope.ForBox(new CodeBoxKey(owner, CodeKey.Parse(key)));
  }

  internal static CodeMap Build(
    SoftwareSystem system,
    CodeScope scope,
    CodeGrouping grouping = CodeGrouping.Namespace,
    IReadOnlyCollection<CodeBoxKey>? expanded = null,
    bool showsPlatformLibraries = false,
    IReadOnlyCollection<BuildUnitKey>? markedNew = null,
    bool showsExternalPackages = true,
    bool showsOtherBuildUnits = true,
    IReadOnlyCollection<CodeBoxKey>? collapsed = null)
  {
    CodeMapQuery query = new CodeMapQuery(scope, expanded ?? Array.Empty<CodeBoxKey>(), showsPlatformLibraries, grouping, showsExternalPackages, showsOtherBuildUnits, collapsed ?? Array.Empty<CodeBoxKey>());
    CodeIndex index = new CodeIndex(system);
    return CodeMapBuilder.Build(system, index, query, markedNew ?? Array.Empty<BuildUnitKey>());
  }

  internal static IReadOnlyList<string> KeysOf(IEnumerable<CodeMapBox> boxes)
  {
    return boxes.Select(box => box.Key.Key?.Value ?? box.Name).ToList();
  }

  internal static Integration Calls(CodeOwner sourceOwner, string sourceKey, CodeOwner targetOwner, string targetKey, ItemKind targetKind)
  {
    LinkEnd source = LinkEnd.ForCode(SourceKindOf(sourceKey), sourceOwner, CodeKey.Parse(sourceKey));
    LinkEnd target = LinkEnd.ForCode(targetKind, targetOwner, CodeKey.Parse(targetKey));
    return new Integration(source, IntegrationCatalog.ReferenceId, target, IntegrationCatalog.TargetId, IntegrationCatalog.CallsId);
  }

  internal static Integration Inherits(CodeOwner sourceOwner, string sourceKey, CodeOwner targetOwner, string targetKey)
  {
    LinkEnd source = LinkEnd.ForCode(ItemKind.Type, sourceOwner, CodeKey.Parse(sourceKey));
    LinkEnd target = LinkEnd.ForCode(ItemKind.Type, targetOwner, CodeKey.Parse(targetKey));
    return new Integration(source, IntegrationCatalog.DerivedId, target, IntegrationCatalog.BaseId, IntegrationCatalog.InheritsId);
  }

  internal static Integration Implements(CodeOwner sourceOwner, string sourceKey, CodeOwner targetOwner, string targetKey)
  {
    LinkEnd source = LinkEnd.ForCode(ItemKind.Type, sourceOwner, CodeKey.Parse(sourceKey));
    LinkEnd target = LinkEnd.ForCode(ItemKind.Type, targetOwner, CodeKey.Parse(targetKey));
    return new Integration(source, IntegrationCatalog.TypePointId, target, IntegrationCatalog.InterfaceId, IntegrationCatalog.ImplementsId);
  }

  private static ItemKind SourceKindOf(string key)
  {
    return key.StartsWith("T:", StringComparison.Ordinal) ? ItemKind.Type : ItemKind.Member;
  }

  [Fact]
  public void Build_GroupedPackages_AreInsideAClosedGroupBox()
  {
    // Given
    SoftwareSystem system = ApiCallingLogging();

    // When
    CodeMap map = Build(system, NodeScope(Api, "T:Shop.Root"));

    // Then
    CodeMapBox group = Assert.Single(map.Boxes, box => box.Key.Owner.IsPackageGroup);
    Assert.Equal(LoggingGroupBox, group.Key);
    Assert.Equal("Logging", group.Name);
    Assert.Equal(CodeMapBuilder.PackageGroupKindLabel, group.KindLabel);
    Assert.Equal(CodeOwnership.External, group.Ownership);
    Assert.False(group.IsExpanded);
    Assert.Empty(group.Children);
    Assert.DoesNotContain(map.Boxes, box => box.Key.Owner.PackageKey is not null);
  }

  [Fact]
  public void Build_ExpandedGroup_HoldsOnlyItsShownPackages()
  {
    // Given
    SoftwareSystem system = ApiCallingLogging("Unused");

    // When
    CodeMap map = Build(system, NodeScope(Api, "T:Shop.Root"), expanded: new[] { LoggingGroupBox });

    // Then
    CodeMapBox group = Assert.Single(map.Boxes, box => box.Key == LoggingGroupBox);
    Assert.True(group.IsExpanded);
    Assert.Equal(new[] { "NLog", "Serilog" }, group.Children.Select(box => box.Name).Order());
  }

  [Fact]
  public void Build_LinksIntoAClosedGroupsPackages_RollUpToOneLinePerPattern()
  {
    // Given
    SoftwareSystem system = ApiCallingLogging();

    // When
    CodeMap componentLevel = Build(system, CodeScope.ForComponent(OrdersId));
    CodeMap namespaceLevel = Build(system, NodeScope(Api, "N:Shop"));

    // Then
    CodeMapLine fromApi = Assert.Single(componentLevel.Lines, line => line.To == LoggingGroupBox);
    Assert.Equal(new CodeBoxKey(Api, null), fromApi.From);
    Assert.Equal(IntegrationCatalog.PackageReferenceId, fromApi.PatternId);
    Assert.Equal(2, fromApi.Count);
    Assert.False(fromApi.IsMissingReference);
    CodeMapLine fromRoot = Assert.Single(namespaceLevel.Lines, line => line.To == LoggingGroupBox);
    Assert.Equal(new CodeBoxKey(Api, CodeKey.Parse("T:Shop.Root")), fromRoot.From);
    Assert.Equal(IntegrationCatalog.ReferencesId, fromRoot.PatternId);
  }

  [Fact]
  public void Build_GroupOfOnlyHiddenPlatformLibraries_IsNotShown()
  {
    // Given
    SoftwareSystem system = ApiCallingLogging(isPlatform: true);

    // When
    CodeMap map = Build(system, CodeScope.ForComponent(OrdersId));

    // Then
    Assert.DoesNotContain(AllBoxesOf(map), box => box.Key.Owner.IsPackageGroup);
  }

  [Fact]
  public void Build_EmptyGroup_ShowsOnlyOnItsHomeScope()
  {
    // Given
    SoftwareSystem system = ApiCallingLogging();
    system.MovePackagesToGroup(new[] { "Serilog", "NLog" }, null, null);

    // When
    CodeMap home = Build(system, CodeScope.ForComponent(OrdersId));
    CodeMap elsewhere = Build(system, NodeScope(Api, "T:Shop.Root"));

    // Then
    CodeMapBox group = Assert.Single(home.Boxes, box => box.Key == LoggingGroupBox);
    Assert.Empty(group.Children);
    Assert.DoesNotContain(elsewhere.Boxes, box => box.Key == LoggingGroupBox);
  }

  internal static readonly CodeBoxKey LoggingGroupBox = new CodeBoxKey(CodeOwner.ForPackageGroup(ItemId.Parse("logging")), null);

  // Root.Run calls a type in Serilog and one in NLog; both are in the group "logging", made on the
  // Orders component's level. Other package names are packages outside the group.
  internal static SoftwareSystem ApiCallingLogging(string? otherPackage = null, bool isPlatform = false)
  {
    CodeOwner serilog = CodeOwner.ForPackage("serilog@3.1.0");
    CodeOwner nlog = CodeOwner.ForPackage("nlog@5.2.0");
    SoftwareSystem system = SystemWithApiCode(
      Calls(Api, "M:Shop.Root.Run", serilog, "T:Serilog.Log", ItemKind.Type),
      Calls(Api, "M:Shop.Root.Run", nlog, "T:NLog.Logger", ItemKind.Type));
    List<ExternalPackage> packages = new List<ExternalPackage>
    {
      new ExternalPackage("Serilog", "3.1.0", isPlatform, new[] { Node("T:Serilog.Log", CodeNodeKind.Type, "«class»", "Log", null, null) }),
      new ExternalPackage("NLog", "5.2.0", isPlatform, new[] { Node("T:NLog.Logger", CodeNodeKind.Type, "«class»", "Logger", null, null) }),
    };
    List<string> names = new List<string> { "Serilog", "NLog" };
    if (otherPackage is not null)
    {
      packages.Add(new ExternalPackage(otherPackage, "1.0.0", isPlatform, Array.Empty<CodeNode>()));
      names.Add(otherPackage);
    }

    system.SetExternalPackages(packages);
    system.AddPackageGroup(ItemId.Parse("logging"), "Logging", null, names, MapLevelKey.ForComponent(OrdersId));
    return system;
  }
}
