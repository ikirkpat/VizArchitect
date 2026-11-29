using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// One box on the map, on any level: a system in the world view, a component on the System level,
/// a build unit on a component's level, or a build unit, package or code node on a code level.
/// </summary>
public sealed class MapBoxViewModel
{
  private const string BuildUnitKeyPrefix = "unit:";
  private const string PackageKeyPrefix = "package:";
  private const string NodeKeySeparator = "#";

  /// <summary>
  /// Creates the box for an item.
  /// </summary>
  /// <param name="id">The item's ID.</param>
  /// <param name="name">The name shown in the box.</param>
  /// <param name="previousKey">The box's key before the item's ID just changed, if it did.</param>
  /// <param name="ownership">Who owns the item; the open system unless it's an external system.</param>
  public MapBoxViewModel(ItemId id, string name, string? previousKey = null, BoxOwnership ownership = BoxOwnership.Owned)
  {
    Id = id;
    Key = id.Value;
    Name = name;
    PreviousKey = previousKey;
    Ownership = ownership;
  }

  private MapBoxViewModel(CodeBoxDto box, ItemId? id, string key, string name, string? previousKey, string? kindLabel)
  {
    Id = id;
    Key = key;
    PreviousKey = previousKey;
    Name = name;
    Node = box.Ref;
    KindLabel = kindLabel;
    Shape = ShapeOf(box.Kind);
    CanExpand = box.CanExpand;
    IsExpanded = box.IsExpanded;
    Children = box.Children.Select(ForCode).ToList();
    Ownership = OwnershipOf(box.Ownership);
  }

  /// <summary>
  /// The box for a build unit, package or code node on a code level.
  /// </summary>
  public static MapBoxViewModel ForCode(CodeBoxDto box)
  {
    string key = KeyOf(box.Ref);
    return new MapBoxViewModel(box, null, key, box.Name, null, box.KindLabel);
  }

  /// <summary>
  /// This item box, standing for the code box Core gave for its item: it keeps its ID, key and
  /// name, and takes the code box's contents and expand state.
  /// </summary>
  public MapBoxViewModel WithCode(CodeBoxDto box)
  {
    return new MapBoxViewModel(box, Id, Key, Name, PreviousKey, KindLabel);
  }

  /// <summary>
  /// The key a code box is laid out under: unique across build units, packages and their nodes.
  /// </summary>
  public static string KeyOf(CodeBoxRef box)
  {
    string ownerKey = OwnerKeyOf(box.Owner);
    if (box.Key is null)
    {
      return ownerKey;
    }

    return ownerKey + NodeKeySeparator + box.Key.Value;
  }

  /// <summary>
  /// The item's ID, unique within the level it's shown on. Null on a code level's box, which is
  /// named by <see cref="Node"/> instead.
  /// </summary>
  public ItemId? Id { get; }

  /// <summary>
  /// The key the map lays the box out under: the item's ID, or the code box's own key.
  /// </summary>
  public string Key { get; }

  /// <summary>
  /// The key the box had before its item's ID just changed, or null. The map uses it to keep the
  /// box where it was.
  /// </summary>
  public string? PreviousKey { get; }

  /// <summary>
  /// The name shown in the box.
  /// </summary>
  public string Name { get; }

  /// <summary>
  /// The build unit, package or code node a code level's box stands for; null on other levels.
  /// </summary>
  public CodeBoxRef? Node { get; }

  /// <summary>
  /// The label shown above the name, such as «class», or null for no label.
  /// </summary>
  public string? KindLabel { get; }

  /// <summary>
  /// How the box is drawn.
  /// </summary>
  public BoxShape Shape { get; } = BoxShape.Item;

  /// <summary>
  /// Whether the box has contents that can be opened or expanded.
  /// </summary>
  public bool CanExpand { get; }

  /// <summary>
  /// Whether the box shows its contents inside it.
  /// </summary>
  public bool IsExpanded { get; }

  /// <summary>
  /// The boxes shown inside it while it's expanded.
  /// </summary>
  public IReadOnlyList<MapBoxViewModel> Children { get; } = Array.Empty<MapBoxViewModel>();

  /// <summary>
  /// The box and every box inside it, however deep.
  /// </summary>
  public IEnumerable<MapBoxViewModel> WithDescendants()
  {
    yield return this;
    foreach (MapBoxViewModel child in Children)
    {
      foreach (MapBoxViewModel inner in child.WithDescendants())
      {
        yield return inner;
      }
    }
  }

  /// <summary>
  /// Who owns the box's item, which decides its fill.
  /// </summary>
  public BoxOwnership Ownership { get; }

  private static string OwnerKeyOf(CodeOwnerRef owner)
  {
    if (owner.BuildUnit is BuildUnitRef buildUnit)
    {
      return BuildUnitKeyPrefix + buildUnit.ComponentId.Value + "." + buildUnit.Id.Value;
    }

    return PackageKeyPrefix + owner.PackageKey;
  }

  private static BoxOwnership OwnershipOf(CodeOwnership ownership)
  {
    switch (ownership)
    {
      case CodeOwnership.OtherOwned:
        return BoxOwnership.OtherOwned;
      case CodeOwnership.External:
        return BoxOwnership.External;
      default:
        return BoxOwnership.Owned;
    }
  }

  private static BoxShape ShapeOf(CodeNodeKind? kind)
  {
    switch (kind)
    {
      case CodeNodeKind.Type:
        return BoxShape.Type;
      case CodeNodeKind.Member:
        return BoxShape.Member;
      default:
        return BoxShape.Item;
    }
  }
}
