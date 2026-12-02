using VizArchitect.Core.Systems;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Planning.Entries;

/// <summary>
/// A component a plan adds, removes or changes: its ID, name and description.
/// </summary>
public sealed record ComponentEntry(PlanItemRef Item, PlanEntryChange Change, IReadOnlyDictionary<string, string?> Fields)
  : PlanEntry(Item, Change, Fields)
{
  /// <inheritdoc />
  protected override int Depth => 1;

  /// <inheritdoc />
  public override IReadOnlyDictionary<string, string?>? FieldsIn(SoftwareSystem system, PlanItemRef place)
  {
    Component? component = system.Components.FirstOrDefault(candidate => candidate.Id == place.Id);
    if (component is null)
    {
      return null;
    }

    return new Dictionary<string, string?>
    {
      [PlanFields.Id] = component.Id.Value,
      [PlanFields.Name] = component.Name,
      [PlanFields.Description] = component.Description,
    };
  }

  /// <inheritdoc />
  protected override void Add(SoftwareSystem shown, PlanItemRef place)
  {
    shown.AddComponent(place.Id!, NameOr(string.Empty), FieldOr(PlanFields.Description, null));
  }

  /// <inheritdoc />
  protected override PlanItemRef Edit(SoftwareSystem shown, PlanItemRef place)
  {
    Component current = shown.ComponentWithId(place.Id!);
    ItemId id = IdOr(current.Id);
    shown.EditComponent(current.Id, id, NameOr(current.Name), FieldOr(PlanFields.Description, current.Description));
    return PlanItemRef.ForComponent(id);
  }
}
