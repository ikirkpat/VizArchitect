using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Fakes;

/// <summary>
/// The fake's answers to a code item's move checks: what a test scripts, or an allowed move with no
/// links when it scripts nothing.
/// </summary>
public sealed partial class FakeOpenSystem
{
  private const string FakeOwnerName = "Old owner";

  private readonly Dictionary<CodeBoxRef, CodeMoveCheckDto> scriptedMoveChecks = new Dictionary<CodeBoxRef, CodeMoveCheckDto>();
  private CodeMoveTargetsDto scriptedMoveTargets = new CodeMoveTargetsDto(new Dictionary<CodeBoxRef, string?>());

  /// <summary>The moves checked with <see cref="CodeMoveCheckFor"/>, in order: the item and where it would go.</summary>
  public List<(CodeBoxRef Node, CodeBoxRef ToParent)> MoveChecks { get; } = new List<(CodeBoxRef Node, CodeBoxRef ToParent)>();

  /// <summary>
  /// Makes <see cref="CodeMoveCheckFor"/> answer this for any item moving to this parent.
  /// </summary>
  public void ScriptMoveCheck(CodeBoxRef toParent, CodeMoveCheckDto check) => scriptedMoveChecks[toParent] = check;

  /// <summary>
  /// Makes <see cref="CodeMoveTargetsFor"/> answer this for any item.
  /// </summary>
  public void ScriptMoveTargets(CodeMoveTargetsDto targets) => scriptedMoveTargets = targets;

  /// <inheritdoc />
  public CodeMoveCheckDto CodeMoveCheckFor(CodeBoxRef node, CodeBoxRef toParent)
  {
    Record(nameof(CodeMoveCheckFor));
    RequirePlanForMoves();
    MoveChecks.Add((node, toParent));
    if (scriptedMoveChecks.TryGetValue(toParent, out CodeMoveCheckDto? check))
    {
      return check;
    }

    return new CodeMoveCheckDto(null, FakeOwnerName, Array.Empty<CodeMoveLinkDto>(), Array.Empty<CodeMoveLinkDto>());
  }

  /// <inheritdoc />
  public CodeMoveTargetsDto CodeMoveTargetsFor(CodeBoxRef node)
  {
    Record(nameof(CodeMoveTargetsFor));
    RequirePlanForMoves();
    return scriptedMoveTargets;
  }

  private void RequirePlanForMoves()
  {
    if (OpenPlanId is null)
    {
      throw new DomainRuleException(NoPlanOpenReason);
    }
  }
}
