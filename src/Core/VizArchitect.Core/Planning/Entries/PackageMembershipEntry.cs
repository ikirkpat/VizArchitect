using VizArchitect.Core.Systems;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Planning.Entries;

/// <summary>
/// Which package group a plan puts a package in, by the package's name: the group's ID in the
/// <see cref="PlanFields.GroupId"/> field, or null for none. It's applied after every other entry,
/// so the groups it names are there.
/// </summary>
public sealed record PackageMembershipEntry(PlanItemRef Item, PlanEntryChange Change, IReadOnlyDictionary<string, string?> Fields)
  : PlanEntry(Item, Change, Fields)
{
  private const int AfterAdditions = 3;
  private const int MembershipDepth = 0;

  /// <inheritdoc />
  public override int Rank => AfterAdditions * RanksPerChange;

  /// <inheritdoc />
  protected override int Depth => MembershipDepth;

  /// <inheritdoc />
  public override IReadOnlyDictionary<string, string?>? FieldsIn(SoftwareSystem system, PlanItemRef place)
  {
    bool exists = system.ExternalPackages.Any(package => ItemName.IsSame(package.Name, place.PackageName!));
    if (!exists)
    {
      return null;
    }

    return new Dictionary<string, string?>
    {
      [PlanFields.GroupId] = system.GroupOfPackage(place.PackageName!)?.Id.Value,
    };
  }

  /// <inheritdoc />
  protected override void Add(SoftwareSystem shown, PlanItemRef place)
  {
    MoveTo(shown, place);
  }

  /// <inheritdoc />
  protected override PlanItemRef Edit(SoftwareSystem shown, PlanItemRef place)
  {
    MoveTo(shown, place);
    return place;
  }

  private void MoveTo(SoftwareSystem shown, PlanItemRef place)
  {
    string? groupText = FieldOr(PlanFields.GroupId, null);
    ItemId? groupId = groupText is null ? null : ItemId.Parse(groupText);
    shown.MovePackagesToGroup(new[] { place.PackageName! }, groupId, null);
  }
}
