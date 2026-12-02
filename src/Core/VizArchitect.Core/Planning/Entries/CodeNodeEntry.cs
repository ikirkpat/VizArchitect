using VizArchitect.Core.Systems;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Planning.Entries;

/// <summary>
/// A code item a plan adds, removes or changes: its key, label, name, description, parent and
/// detail fields. Its parent is the item holding it in the system's grouping.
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
      [PlanFields.Parent] = node.ParentIn(system.CodeGrouping)?.Value,
    };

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

    if (Fields.TryGetValue(PlanFields.Parent, out string? parentText))
    {
      shown.MovePlannedCodeNode(owner, current.Key, KeyOf(parentText));
    }

    CodeKey key = KeyOf(FieldOr(PlanFields.Id, null)) ?? current.Key;
    shown.EditPlannedCodeNode(
      owner,
      current.Key,
      key,
      FieldOr(PlanFields.KindLabel, current.KindLabel) ?? current.KindLabel,
      NameOr(current.Name),
      FieldOr(PlanFields.Description, current.Description),
      DetailsOr(current.Details));
    return PlanItemRef.ForCode(place.Kind, owner, key);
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
