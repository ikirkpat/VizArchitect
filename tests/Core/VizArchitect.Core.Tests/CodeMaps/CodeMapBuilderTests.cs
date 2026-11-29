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
    IReadOnlyCollection<BuildUnitKey>? markedNew = null)
  {
    CodeMapQuery query = new CodeMapQuery(scope, expanded ?? Array.Empty<CodeBoxKey>(), showsPlatformLibraries, grouping);
    CodeIndex index = new CodeIndex(system);
    return CodeMapBuilder.Build(system, index, query, markedNew ?? Array.Empty<BuildUnitKey>());
  }

  internal static IReadOnlyList<string> KeysOf(IEnumerable<CodeMapBox> boxes)
  {
    return boxes.Select(box => box.Key.Key?.Value ?? box.Name).ToList();
  }
}
