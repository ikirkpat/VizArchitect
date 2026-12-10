using VizArchitect.Core.Systems;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Planning.Entries;

/// <summary>
/// A link a plan adds or removes: a hand-made one, or one between code items, as if found in the
/// code. A link has no fields of its own to change.
/// </summary>
public sealed record LinkEntry(PlanItemRef Item, PlanEntryChange Change, IReadOnlyDictionary<string, string?> Fields)
  : PlanEntry(Item, Change, Fields)
{
  private const string NotChangedReason = "A link can't be changed, only added or removed.";
  private const int LinkDepth = 9;

  /// <inheritdoc />
  protected override int Depth => LinkDepth;

  /// <inheritdoc />
  public override IReadOnlyDictionary<string, string?>? FieldsIn(SoftwareSystem system, PlanItemRef place)
  {
    bool exists = system.AllLinks().Any(link => link.IsSameLinkAs(place.Link!));
    if (!exists)
    {
      return null;
    }

    return new Dictionary<string, string?>();
  }

  /// <inheritdoc />
  protected override void Add(SoftwareSystem shown, PlanItemRef place)
  {
    if (place.Link!.Source.IsCode)
    {
      shown.AddPlannedCodeLink(place.Link);
      return;
    }

    // A link a code item's move needs is the code's, as a refresh would find it, so it may join
    // build units in different components.
    bool followsAMove = Fields.ContainsKey(PlanFields.FollowsKey);
    Integration link = place.Link with { IsFromCode = followsAMove };
    shown.AddIntegration(link);
  }

  /// <inheritdoc />
  protected override PlanItemRef Edit(SoftwareSystem shown, PlanItemRef place) => throw new DomainRuleException(NotChangedReason);
}
