using VizArchitect.Core.Systems;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Planning.Entries;

/// <summary>
/// A build unit a plan adds, removes or changes: its ID, name, description, code path and language
/// adapter, and the component it's in (a plan can move it).
/// </summary>
public sealed record BuildUnitEntry(PlanItemRef Item, PlanEntryChange Change, IReadOnlyDictionary<string, string?> Fields)
  : PlanEntry(Item, Change, Fields)
{
  /// <inheritdoc />
  protected override int Depth => 2;

  /// <inheritdoc />
  public override IReadOnlyDictionary<string, string?>? FieldsIn(SoftwareSystem system, PlanItemRef place)
  {
    BuildUnit? buildUnit = system.Components
      .Where(component => component.Id == place.ComponentId)
      .SelectMany(component => component.BuildUnits)
      .FirstOrDefault(candidate => candidate.Id == place.Id);
    if (buildUnit is null)
    {
      return null;
    }

    return new Dictionary<string, string?>
    {
      [PlanFields.Id] = buildUnit.Id.Value,
      [PlanFields.Name] = buildUnit.Name,
      [PlanFields.Description] = buildUnit.Description,
      [PlanFields.CodePath] = buildUnit.CodePath?.Value,
      [PlanFields.LanguageAdapterId] = buildUnit.LanguageAdapterId?.Value,
      [PlanFields.ComponentId] = buildUnit.ComponentId.Value,
    };
  }

  /// <inheritdoc />
  protected override void Add(SoftwareSystem shown, PlanItemRef place)
  {
    shown.AddBuildUnit(
      place.ComponentId!,
      place.Id!,
      NameOr(string.Empty),
      FieldOr(PlanFields.Description, null),
      CodePathOf(FieldOr(PlanFields.CodePath, null)),
      AdapterIdOf(FieldOr(PlanFields.LanguageAdapterId, null)));
  }

  /// <inheritdoc />
  protected override PlanItemRef Edit(SoftwareSystem shown, PlanItemRef place)
  {
    BuildUnit current = shown.BuildUnitWithId(place.ComponentId!, place.Id!);
    string? toComponentText = FieldOr(PlanFields.ComponentId, null);
    if (toComponentText is not null && ItemId.Parse(toComponentText) != current.ComponentId)
    {
      shown.MoveBuildUnit(current.ComponentId, current.Id, ItemId.Parse(toComponentText));
      current = shown.BuildUnitWithId(ItemId.Parse(toComponentText), current.Id);
    }

    ItemId id = IdOr(current.Id);
    shown.EditBuildUnit(
      current.ComponentId,
      current.Id,
      id,
      NameOr(current.Name),
      FieldOr(PlanFields.Description, current.Description),
      CodePathOf(FieldOr(PlanFields.CodePath, current.CodePath?.Value)),
      AdapterIdOf(FieldOr(PlanFields.LanguageAdapterId, current.LanguageAdapterId?.Value)));
    return PlanItemRef.ForBuildUnit(current.ComponentId, id);
  }

  private static CodePath? CodePathOf(string? text) => text is null ? null : CodePath.Parse(text);

  private static ItemId? AdapterIdOf(string? text) => text is null ? null : ItemId.Parse(text);
}
