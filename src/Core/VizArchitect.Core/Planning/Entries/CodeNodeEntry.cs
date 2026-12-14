using VizArchitect.Core.Systems;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Planning.Entries;

/// <summary>
/// A code item a plan adds, removes or changes: its key, label, name, description, parent and
/// detail fields. Its parent is the item holding it by namespace, C#'s own grouping, whatever a
/// window shows. Owner fields move it,
/// with everything inside it, to another build unit or package.
/// </summary>
public sealed record CodeNodeEntry(PlanItemRef Item, PlanEntryChange Change, IReadOnlyDictionary<string, string?> Fields)
  : PlanEntry(Item, Change, Fields)
{
  private const int NamespaceOrFolderDepth = 4;
  private const int FileDepth = 5;
  private const int TypeDepth = 6;
  private const int MemberDepth = 7;

  /// <inheritdoc />
  protected override int Depth => Item.Kind switch
  {
    ItemKind.Namespace or ItemKind.CodeFolder => NamespaceOrFolderDepth,
    ItemKind.CodeFile => FileDepth,
    ItemKind.Member => MemberDepth,
    _ => TypeDepth,
  };

  /// <inheritdoc />
  public override IReadOnlyDictionary<string, string?>? FieldsIn(SoftwareSystem system, PlanItemRef place)
  {
    CodeNode? node = system.CodeNodeOf(place.CodeOwner!, place.CodeKey!);
    if (node is null)
    {
      return null;
    }

    Dictionary<string, string?> fields = new Dictionary<string, string?>
    {
      [PlanFields.Id] = node.Key.Value,
      [PlanFields.Name] = node.Name,
      [PlanFields.Description] = node.Description,
      [PlanFields.KindLabel] = node.KindLabel,
      [PlanFields.Parent] = node.ParentIn(PlanItemRef.RecordedGrouping)?.Value,
    };

    foreach (KeyValuePair<string, string?> field in OwnerFieldsOf(place.CodeOwner!))
    {
      fields[field.Key] = field.Value;
    }

    foreach (KeyValuePair<string, string> detail in node.Details)
    {
      fields[PlanFields.DetailPrefix + detail.Key] = detail.Value;
    }

    return fields;
  }

  /// <inheritdoc />
  protected override void Add(SoftwareSystem shown, PlanItemRef place)
  {
    shown.AddPlannedCodeNode(
      place.CodeOwner!,
      KeyOf(FieldOr(PlanFields.Parent, null)),
      place.CodeKey!,
      SoftwareSystem.CodeNodeKindOf(place.Kind),
      FieldOr(PlanFields.KindLabel, null) ?? string.Empty,
      NameOr(string.Empty),
      FieldOr(PlanFields.Description, null),
      DetailsOr(new Dictionary<string, string>()));
  }

  /// <inheritdoc />
  protected override PlanItemRef Edit(SoftwareSystem shown, PlanItemRef place)
  {
    CodeOwner owner = place.CodeOwner!;
    CodeNode? current = shown.CodeNodeOf(owner, place.CodeKey!);
    if (current is null)
    {
      throw new DomainRuleException(string.Format(SoftwareSystem.NoSuchCodeItemReasonFormat, place.CodeKey));
    }

    CodeOwner toOwner = OwnerIn(owner);
    if (Fields.TryGetValue(PlanFields.Parent, out string? parentText))
    {
      shown.MovePlannedCodeNode(owner, current.Key, toOwner, KeyOf(parentText));
    }

    CodeKey key = KeyOf(FieldOr(PlanFields.Id, null)) ?? current.Key;
    shown.EditPlannedCodeNode(
      toOwner,
      current.Key,
      key,
      FieldOr(PlanFields.KindLabel, current.KindLabel) ?? current.KindLabel,
      NameOr(current.Name),
      FieldOr(PlanFields.Description, current.Description),
      DetailsOr(current.Details));
    return PlanItemRef.ForCode(place.Kind, toOwner, key);
  }

  /// <inheritdoc />
  protected override IEnumerable<(PlanItemRef Before, PlanItemRef After)> MovedAlong(SoftwareSystem shown, PlanItemRef place, PlanItemRef newPlace)
  {
    CodeOwner owner = place.CodeOwner!;
    CodeOwner toOwner = newPlace.CodeOwner!;
    if (toOwner == owner)
    {
      yield break;
    }

    foreach (CodeKey key in shown.SubtreeOf(toOwner, newPlace.CodeKey!).Where(key => key != newPlace.CodeKey))
    {
      ItemKind kind = SoftwareSystem.ItemKindOf(shown.CodeNodeOf(toOwner, key)!.Kind);
      yield return (PlanItemRef.ForCode(kind, owner, key), PlanItemRef.ForCode(kind, toOwner, key));
    }
  }

  /// <summary>
  /// The fields naming the build unit or package a code item is in: those a move to it sets.
  /// </summary>
  public static IReadOnlyDictionary<string, string?> OwnerFieldsOf(CodeOwner owner)
  {
    return new Dictionary<string, string?>
    {
      [PlanFields.OwnerComponentId] = owner.ComponentId?.Value,
      [PlanFields.OwnerBuildUnitId] = owner.BuildUnitId?.Value,
      [PlanFields.OwnerPackage] = owner.PackageKey,
    };
  }

  // The build unit or package the entry moves its item to. A changed entry holds only the owner
  // fields that differ, so a missing one is the current owner's.
  private CodeOwner OwnerIn(CodeOwner current)
  {
    string? package = FieldOr(PlanFields.OwnerPackage, current.PackageKey);
    if (package is not null)
    {
      return CodeOwner.ForPackage(package);
    }

    string? componentId = FieldOr(PlanFields.OwnerComponentId, current.ComponentId?.Value);
    string? buildUnitId = FieldOr(PlanFields.OwnerBuildUnitId, current.BuildUnitId?.Value);
    if (componentId is null || buildUnitId is null)
    {
      return current;
    }

    return CodeOwner.ForBuildUnit(ItemId.Parse(componentId), ItemId.Parse(buildUnitId));
  }

  private static CodeKey? KeyOf(string? text) => text is null ? null : CodeKey.Parse(text);

  // The details the entry holds, over the current ones; a detail set to null is cleared.
  private IReadOnlyDictionary<string, string> DetailsOr(IReadOnlyDictionary<string, string> current)
  {
    Dictionary<string, string> details = current.ToDictionary(detail => detail.Key, detail => detail.Value);
    foreach (KeyValuePair<string, string?> field in Fields.Where(field => field.Key.StartsWith(PlanFields.DetailPrefix, StringComparison.Ordinal)))
    {
      string name = field.Key.Substring(PlanFields.DetailPrefix.Length);
      if (field.Value is null)
      {
        details.Remove(name);
      }
      else
      {
        details[name] = field.Value;
      }
    }

    return details;
  }
}
