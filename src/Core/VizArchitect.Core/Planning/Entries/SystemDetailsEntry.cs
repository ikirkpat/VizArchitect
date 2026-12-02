using VizArchitect.Core.Systems;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Planning.Entries;

/// <summary>
/// A change a plan makes to the system's own ID, name and description. The system is never added
/// or removed.
/// </summary>
public sealed record SystemDetailsEntry(PlanItemRef Item, PlanEntryChange Change, IReadOnlyDictionary<string, string?> Fields)
  : PlanEntry(Item, Change, Fields)
{
  private const string NotAddedReason = "A plan can't add a system.";

  /// <inheritdoc />
  protected override int Depth => 0;

  /// <inheritdoc />
  public override IReadOnlyDictionary<string, string?>? FieldsIn(SoftwareSystem system, PlanItemRef place)
  {
    if (system.Id != place.Id)
    {
      return null;
    }

    return new Dictionary<string, string?>
    {
      [PlanFields.Id] = system.Id.Value,
      [PlanFields.Name] = system.Name,
      [PlanFields.Description] = system.Description,
    };
  }

  /// <inheritdoc />
  protected override void Add(SoftwareSystem shown, PlanItemRef place) => throw new DomainRuleException(NotAddedReason);

  /// <inheritdoc />
  protected override PlanItemRef Edit(SoftwareSystem shown, PlanItemRef place)
  {
    ItemId id = IdOr(shown.Id);
    shown.EditDetails(id, NameOr(shown.Name), FieldOr(PlanFields.Description, shown.Description));
    return PlanItemRef.ForSystem(id);
  }
}
