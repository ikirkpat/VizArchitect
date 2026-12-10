using System.Globalization;
using VizArchitect.Core.Systems;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Planning.Entries;

/// <summary>
/// A step of a member's method flow a plan adds, removes, moves or changes: its kind, the member
/// it uses, its text and name, and its place (the step whose branch it's in, which branch, and the
/// step it comes right after).
/// </summary>
public sealed record FlowStepEntry(PlanItemRef Item, PlanEntryChange Change, IReadOnlyDictionary<string, string?> Fields)
  : PlanEntry(Item, Change, Fields)
{
  // Inside its member, which is at 7.
  private const int StepDepth = 8;

  private static readonly string[] PlaceFields = { PlanFields.Parent, PlanFields.Branch, PlanFields.After };

  private static readonly string[] ContentFields =
  {
    PlanFields.StepKind, PlanFields.Uses, PlanFields.UsesKind, PlanFields.UsesComponentId, PlanFields.UsesBuildUnitId,
    PlanFields.UsesPackage, PlanFields.Text, PlanFields.Name,
  };

  /// <inheritdoc />
  protected override int Depth => StepDepth;

  /// <summary>
  /// Every field of a step at a place, as an added step's entry holds them.
  /// </summary>
  /// <param name="kind">What kind of step it is.</param>
  /// <param name="uses">For a member use, the member it uses; otherwise null.</param>
  /// <param name="text">A decision's or loop's condition, or an exit's keyword; otherwise null.</param>
  /// <param name="name">An inner function's name; otherwise null.</param>
  /// <param name="place">Where it is.</param>
  public static IReadOnlyDictionary<string, string?> FieldsFor(FlowNodeKind kind, LinkEnd? uses, string? text, string? name, FlowStepPlace place)
  {
    return new Dictionary<string, string?>
    {
      [PlanFields.StepKind] = kind.ToString(),
      [PlanFields.Uses] = uses?.CodeKey?.Value,
      [PlanFields.UsesKind] = uses?.Kind.ToString(),
      [PlanFields.UsesComponentId] = uses?.CodeOwner?.ComponentId?.Value,
      [PlanFields.UsesBuildUnitId] = uses?.CodeOwner?.BuildUnitId?.Value,
      [PlanFields.UsesPackage] = uses?.CodeOwner?.PackageKey,
      [PlanFields.Text] = text,
      [PlanFields.Name] = name,
      [PlanFields.Parent] = place.Parent,
      [PlanFields.Branch] = place.Branch.ToString(CultureInfo.InvariantCulture),
      [PlanFields.After] = place.After,
    };
  }

  /// <summary>
  /// The member a step's fields say it uses, or null when they name none.
  /// </summary>
  public static LinkEnd? UsesIn(IReadOnlyDictionary<string, string?> fields)
  {
    string? key = fields.GetValueOrDefault(PlanFields.Uses);
    string? kind = fields.GetValueOrDefault(PlanFields.UsesKind);
    if (key is null || kind is null)
    {
      return null;
    }

    string? package = fields.GetValueOrDefault(PlanFields.UsesPackage);
    CodeOwner owner = package is not null
      ? CodeOwner.ForPackage(package)
      : CodeOwner.ForBuildUnit(ItemId.Parse(fields[PlanFields.UsesComponentId]!), ItemId.Parse(fields[PlanFields.UsesBuildUnitId]!));
    return LinkEnd.ForCode(Enum.Parse<ItemKind>(kind), owner, CodeKey.Parse(key));
  }

  /// <inheritdoc />
  public override IReadOnlyDictionary<string, string?>? FieldsIn(SoftwareSystem system, PlanItemRef place)
  {
    FlowStep? step = system.FlowStepOf(place.CodeOwner!, place.CodeKey!, place.StepKey!);
    FlowStepPlace? stepPlace = system.PlaceOfFlowStep(place.CodeOwner!, place.CodeKey!, place.StepKey!);
    if (step is null || stepPlace is null)
    {
      return null;
    }

    return FieldsFor(step.Kind, step.Uses, step.Text, step.Name, stepPlace);
  }

  /// <inheritdoc />
  protected override PlanEntry ResolvedThrough(ShownPlaces places)
  {
    LinkEnd? uses = UsesIn(Fields);
    if (uses is null)
    {
      return this;
    }

    LinkEnd shownUses = places.ShownOf(PlanItemRef.ForEnd(uses)).ToEnd();
    if (shownUses == uses)
    {
      return this;
    }

    Dictionary<string, string?> fields = Fields.ToDictionary(field => field.Key, field => field.Value);
    fields[PlanFields.Uses] = shownUses.CodeKey?.Value;
    fields[PlanFields.UsesComponentId] = shownUses.CodeOwner?.ComponentId?.Value;
    fields[PlanFields.UsesBuildUnitId] = shownUses.CodeOwner?.BuildUnitId?.Value;
    fields[PlanFields.UsesPackage] = shownUses.CodeOwner?.PackageKey;
    return this with { Fields = fields };
  }

  /// <inheritdoc />
  protected override void Add(SoftwareSystem shown, PlanItemRef place)
  {
    FlowNodeKind kind = Enum.Parse<FlowNodeKind>(FieldOr(PlanFields.StepKind, null) ?? nameof(FlowNodeKind.MemberUse));
    shown.AddPlannedFlowStep(
      place.CodeOwner!,
      place.CodeKey!,
      place.StepKey!,
      kind,
      UsesIn(Fields),
      FieldOr(PlanFields.Text, null),
      FieldOr(PlanFields.Name, null),
      PlaceOr(new FlowStepPlace(null, 0, null)));
  }

  /// <inheritdoc />
  protected override PlanItemRef Edit(SoftwareSystem shown, PlanItemRef place)
  {
    CodeOwner owner = place.CodeOwner!;
    CodeKey member = place.CodeKey!;
    string key = place.StepKey!;
    FlowStep? current = shown.FlowStepOf(owner, member, key);
    FlowStepPlace? currentPlace = shown.PlaceOfFlowStep(owner, member, key);
    if (current is null || currentPlace is null)
    {
      throw new DomainRuleException(string.Format(SoftwareSystem.NoSuchFlowStepReasonFormat, key));
    }

    if (PlaceFields.Any(Fields.ContainsKey))
    {
      shown.MovePlannedFlowStep(owner, member, key, PlaceOr(currentPlace));
    }

    if (ContentFields.Any(Fields.ContainsKey))
    {
      // A changed entry holds only the fields that differ, so they're laid over the current ones.
      Dictionary<string, string?> fields = FieldsFor(current.Kind, current.Uses, current.Text, current.Name, currentPlace)
        .ToDictionary(field => field.Key, field => field.Value);
      foreach (KeyValuePair<string, string?> field in Fields)
      {
        fields[field.Key] = field.Value;
      }

      FlowNodeKind kind = Enum.Parse<FlowNodeKind>(fields[PlanFields.StepKind]!);
      shown.EditPlannedFlowStep(owner, member, key, kind, UsesIn(fields), fields[PlanFields.Text], fields[PlanFields.Name]);
    }

    return place;
  }

  // The place the entry holds, over the current one.
  private FlowStepPlace PlaceOr(FlowStepPlace current)
  {
    string? branchText = FieldOr(PlanFields.Branch, null);
    int branch = branchText is null ? current.Branch : int.Parse(branchText, CultureInfo.InvariantCulture);
    return new FlowStepPlace(FieldOr(PlanFields.Parent, current.Parent), branch, FieldOr(PlanFields.After, current.After));
  }
}
