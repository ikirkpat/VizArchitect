using VizArchitect.Core.Systems;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Planning.Entries;

/// <summary>
/// An external system a plan adds, removes or changes: its ID, name and description.
/// </summary>
public sealed record ExternalSystemEntry(PlanItemRef Item, PlanEntryChange Change, IReadOnlyDictionary<string, string?> Fields)
  : PlanEntry(Item, Change, Fields)
{
  /// <inheritdoc />
  protected override int Depth => 1;

  /// <inheritdoc />
  public override IReadOnlyDictionary<string, string?>? FieldsIn(SoftwareSystem system, PlanItemRef place)
  {
    ExternalSystem? externalSystem = system.ExternalSystems.FirstOrDefault(candidate => candidate.Id == place.Id);
    if (externalSystem is null)
    {
      return null;
    }

    return new Dictionary<string, string?>
    {
      [PlanFields.Id] = externalSystem.Id.Value,
      [PlanFields.Name] = externalSystem.Name,
      [PlanFields.Description] = externalSystem.Description,
    };
  }

  /// <inheritdoc />
  protected override void Add(SoftwareSystem shown, PlanItemRef place)
  {
    shown.AddExternalSystem(place.Id!, NameOr(string.Empty), FieldOr(PlanFields.Description, null));
  }

  /// <inheritdoc />
  protected override PlanItemRef Edit(SoftwareSystem shown, PlanItemRef place)
  {
    ExternalSystem current = shown.ExternalSystemWithId(place.Id!);
    ItemId id = IdOr(current.Id);
    shown.EditExternalSystem(current.Id, id, NameOr(current.Name), FieldOr(PlanFields.Description, current.Description));
    return PlanItemRef.ForExternalSystem(id);
  }
}
