using VizArchitect.CodePort;
using VizArchitect.Core.Planning.Entries;
using VizArchitect.Core.Systems;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Planning;

/// <summary>
/// Says whether a plan's change to a member changes its signature: its name, kind, parameters or
/// return type, and not its description or other details. The name, ID and kind
/// label always count; a detail counts when the member's language marks it
/// <see cref="CodeDetailField.IsSignature"/>. A package's code has no language help, so only its
/// name, ID and kind label count.
/// </summary>
public sealed class SignatureRule
{
  private readonly PlanningHelpFinder? help;

  private SignatureRule(PlanningHelpFinder? help)
  {
    this.help = help;
  }

  /// <summary>
  /// The rule that counts only a member's name, ID and kind label, for a planned system no one
  /// reads statuses from, or with no language help.
  /// </summary>
  public static SignatureRule NamesOnly { get; } = new SignatureRule(null);

  /// <summary>
  /// The rule that also counts the details each language marks as signature.
  /// </summary>
  /// <param name="help">The languages' planning help; null counts names only.</param>
  public static SignatureRule For(PlanningHelpFinder? help) => new SignatureRule(help);

  /// <summary>
  /// Whether a member's change holds a signature field. Only a member's changed entry can.
  /// </summary>
  /// <param name="member">The member, at its place in the shown system.</param>
  /// <param name="entry">The member's entry.</param>
  /// <param name="shown">The shown system, which says the member's build unit's language.</param>
  public bool IsSignatureChange(PlanItemRef member, PlanEntry entry, SoftwareSystem shown)
  {
    if (entry.Change != PlanEntryChange.Changed || member.Kind != ItemKind.Member || !member.IsCodeNode)
    {
      return false;
    }

    IReadOnlyCollection<string> signatureDetails = SignatureDetailsOf(member.CodeOwner!, shown);
    return entry.Fields.Keys.Any(field => IsSignatureField(field, signatureDetails));
  }

  private static bool IsSignatureField(string field, IReadOnlyCollection<string> signatureDetails)
  {
    if (field == PlanFields.Id || field == PlanFields.Name || field == PlanFields.KindLabel)
    {
      return true;
    }

    if (!field.StartsWith(PlanFields.DetailPrefix, StringComparison.Ordinal))
    {
      return false;
    }

    string detail = field.Substring(PlanFields.DetailPrefix.Length);
    return signatureDetails.Contains(detail);
  }

  // The names of the member details its build unit's language marks as signature; none for a
  // package's member or with no help.
  private IReadOnlyCollection<string> SignatureDetailsOf(CodeOwner owner, SoftwareSystem shown)
  {
    if (help is null || !owner.IsBuildUnit)
    {
      return Array.Empty<string>();
    }

    ItemId? adapterId = shown.BuildUnitWithId(owner.ComponentId!, owner.BuildUnitId!).LanguageAdapterId;
    CodePlanningInfo info = help.HelpFor(adapterId);
    return info.Kinds
      .Where(kind => kind.Kind == CodeNodeKind.Member)
      .SelectMany(kind => kind.Details)
      .Where(detail => detail.IsSignature)
      .Select(detail => detail.Name)
      .ToHashSet();
  }
}
