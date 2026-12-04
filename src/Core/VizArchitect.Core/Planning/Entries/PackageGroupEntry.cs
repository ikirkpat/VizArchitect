using VizArchitect.Core.Systems;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Planning.Entries;

/// <summary>
/// A package group a plan adds, removes or changes: its ID, name and description. Which packages
/// are in it are separate membership entries (<see cref="PackageMembershipEntry"/>).
/// </summary>
public sealed record PackageGroupEntry(PlanItemRef Item, PlanEntryChange Change, IReadOnlyDictionary<string, string?> Fields)
  : PlanEntry(Item, Change, Fields)
{
  private const int GroupDepth = 1;
  private const string NoGroupFormat = "There's no package group with the ID \"{0}\".";

  /// <inheritdoc />
  protected override int Depth => GroupDepth;

  /// <inheritdoc />
  public override IReadOnlyDictionary<string, string?>? FieldsIn(SoftwareSystem system, PlanItemRef place)
  {
    PackageGroup? group = system.PackageGroups.FirstOrDefault(candidate => candidate.Id == place.Id);
    if (group is null)
    {
      return null;
    }

    return new Dictionary<string, string?>
    {
      [PlanFields.Id] = group.Id.Value,
      [PlanFields.Name] = group.Name,
      [PlanFields.Description] = group.Description,
    };
  }

  /// <inheritdoc />
  protected override void Add(SoftwareSystem shown, PlanItemRef place)
  {
    shown.AddPlannedPackageGroup(place.Id!, NameOr(string.Empty), FieldOr(PlanFields.Description, null));
  }

  /// <inheritdoc />
  protected override PlanItemRef Edit(SoftwareSystem shown, PlanItemRef place)
  {
    PackageGroup current = shown.PackageGroups.FirstOrDefault(group => group.Id == place.Id)
      ?? throw new DomainRuleException(string.Format(NoGroupFormat, place.Id));
    ItemId id = IdOr(current.Id);
    shown.EditPackageGroup(current.Id, id, NameOr(current.Name), FieldOr(PlanFields.Description, current.Description));
    return PlanItemRef.ForPackageGroup(id);
  }
}
