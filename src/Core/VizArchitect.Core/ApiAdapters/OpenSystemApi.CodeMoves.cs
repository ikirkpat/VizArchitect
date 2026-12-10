using VizArchitect.Core.Api;
using VizArchitect.Core.CodeMaps;
using VizArchitect.Core.Editing;
using VizArchitect.Core.Editing.Changes;
using VizArchitect.Core.Planning.Entries;
using VizArchitect.Core.Systems;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.ApiAdapters;

/// <summary>
/// A code item's move under a plan: where it may go, the verdict on one target with the links it
/// would add and leave unused, and the move itself, which reuses the last check when nothing
/// changed since (D4).
/// </summary>
public sealed partial class OpenSystemApi
{
  /// <inheritdoc />
  public void MoveCodeNode(CodeBoxRef node, CodeBoxRef toParent, bool removesUnusedLinks = false)
  {
    openSystem.Writes.Run(() =>
    {
      if (openSystem.OpenPlanPlace is not Planning.PlanPlace planPlace)
      {
        throw new DomainRuleException(OpenAPlanFirstReason);
      }

      (CodeOwner owner, CodeNode current) = ShownCodeNode(node);
      MovePreparation preparation = PreparedMove(node, toParent);
      if (preparation.Verdict.RefusedReason is string reason)
      {
        throw new DomainRuleException(reason);
      }

      ItemKind kind = SoftwareSystem.ItemKindOf(current.Kind);
      Planning.PlanItemRef item = Planning.PlanItemRef.ForCode(kind, owner, current.Key);
      CodeOwner toOwner = SystemMapper.ToDomain(toParent.Owner);
      IReadOnlyDictionary<string, string?> nodeFields = CodeNodeFields(current.Key, current.KindLabel, current.Name, current.Description, toParent.Key, current.Details, null);
      IReadOnlyDictionary<string, string?> fields = WithOwnerFields(nodeFields, toOwner);
      Planning.PlanEdit edit = MoveEditFor(item, fields, preparation, toOwner != owner, removesUnusedLinks);
      string targetName = MoveTargetNameOf(preparation.Snapshot.Shown, toOwner, toParent.Key);
      ChangeSummary summary = ChangeSummary.ForOne(ChangeAction.Moved, kind, current.Name, targetName);
      openSystem.Apply(new SetPlanEntryChange(planPlace, new[] { edit }, openSystem.Clock, summary));
    });
  }

  /// <inheritdoc />
  public CodeMoveCheckDto CodeMoveCheckFor(CodeBoxRef node, CodeBoxRef toParent)
  {
    ReadSnapshot read = RequirePlanForMoves();
    MovePreparation preparation = PrepareMove(read, node, toParent);
    lastMove = preparation;
    CodeOwner fromOwner = SystemMapper.ToDomain(node.Owner);
    return CodeMoveMapper.ToDto(preparation.Verdict, fromOwner, read.Shown, read.Planned);
  }

  /// <inheritdoc />
  public CodeMoveTargetsDto CodeMoveTargetsFor(CodeBoxRef node)
  {
    ReadSnapshot read = RequirePlanForMoves();
    CodeOwner owner = SystemMapper.ToDomain(node.Owner);
    CodeKey key = RequireNodeKey(node);
    CodeMoveTargets targets = read.Shown.PlannedCodeMoveTargetsFor(owner, key);
    return CodeMoveMapper.ToDto(targets);
  }

  // A move is worked out on the last snapshot, which needs a plan open.
  private ReadSnapshot RequirePlanForMoves()
  {
    ReadSnapshot read = snapshot;
    if (read.Planned is null)
    {
      throw new DomainRuleException(OpenAPlanFirstReason);
    }

    return read;
  }

  // The last check's verdict when it was for this move on the current snapshot (D4); otherwise
  // the move worked out now.
  private MovePreparation PreparedMove(CodeBoxRef node, CodeBoxRef toParent)
  {
    ReadSnapshot read = snapshot;
    MovePreparation? last = lastMove;
    if (last is not null && last.IsFor(node, toParent, read))
    {
      return last;
    }

    return PrepareMove(read, node, toParent);
  }

  // The move's edit. A move to another owner carries the links it adds, and those it leaves
  // unused when asked to take them away, so the plan keeps them in step with it.
  private static Planning.PlanEdit MoveEditFor(
    Planning.PlanItemRef item,
    IReadOnlyDictionary<string, string?> fields,
    MovePreparation preparation,
    bool isToAnotherOwner,
    bool removesUnusedLinks)
  {
    if (!isToAnotherOwner)
    {
      return new Planning.PlanEdit(Planning.PlanEditKind.Edit, item, fields);
    }

    IReadOnlyList<Integration> added = preparation.Verdict.LinksAdded;
    IReadOnlyList<Integration> removed = removesUnusedLinks ? preparation.Verdict.LinksUnused : Array.Empty<Integration>();
    return new Planning.PlanEdit(Planning.PlanEditKind.Edit, item, fields, added, removed);
  }

  // The name of where a move puts an item: its new parent, or its new owner for the top.
  private static string MoveTargetNameOf(SoftwareSystem shown, CodeOwner toOwner, CodeKey? toParent)
  {
    CodeNode? parent = toParent is null ? null : shown.CodeNodeOf(toOwner, toParent);
    return parent?.Name ?? CodePaths.OwnerNameOf(shown, toOwner);
  }

  // A code item's fields with the build unit or package it's in, so an edit keeps a move to
  // another one.
  private static IReadOnlyDictionary<string, string?> WithOwnerFields(IReadOnlyDictionary<string, string?> fields, CodeOwner owner)
  {
    Dictionary<string, string?> withOwner = fields.ToDictionary(field => field.Key, field => field.Value);
    foreach (KeyValuePair<string, string?> field in CodeNodeEntry.OwnerFieldsOf(owner))
    {
      withOwner[field.Key] = field.Value;
    }

    return withOwner;
  }

  // The verdict on a code item's move, on one snapshot.
  private static MovePreparation PrepareMove(ReadSnapshot read, CodeBoxRef node, CodeBoxRef toParent)
  {
    CodeOwner owner = SystemMapper.ToDomain(node.Owner);
    CodeKey key = RequireNodeKey(node);
    if (read.Shown.CodeNodeOf(owner, key) is null)
    {
      throw new DomainRuleException(string.Format(SoftwareSystem.NoSuchCodeItemReasonFormat, key));
    }

    CodeOwner toOwner = SystemMapper.ToDomain(toParent.Owner);
    CodeMoveVerdict verdict = read.Shown.CodeMoveVerdictFor(owner, key, toOwner, toParent.Key);
    return new MovePreparation(node, toParent, read, verdict);
  }
}
