using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Cli.Running;

/// <summary>
/// A link as the command line names it: its ends written with <see cref="ScopeText"/>, and the
/// IDs of its points and pattern.
/// </summary>
/// <param name="Source">Where it starts.</param>
/// <param name="SourcePoint">The source integration point's ID.</param>
/// <param name="Target">Where it ends.</param>
/// <param name="TargetPoint">The target integration point's ID.</param>
/// <param name="Pattern">The integration pattern's ID.</param>
public sealed record LinkText(string Source, string SourcePoint, string Target, string TargetPoint, string Pattern)
{
  /// <summary>
  /// Reads the link, taking <c>system</c> as the open system, whose ID is <paramref name="systemId"/>,
  /// and the kind of each code node end from <paramref name="codeKindOf"/>.
  /// </summary>
  /// <exception cref="FormatException">An end isn't written as a link end.</exception>
  /// <exception cref="DomainRuleException">An ID isn't valid, or a node can't be a link end.</exception>
  public IntegrationRef Parse(ItemId systemId, Func<CodeBoxRef, ItemKind> codeKindOf)
  {
    LinkEndRef source = ScopeText.ParseLinkEnd(Source, systemId, codeKindOf);
    LinkEndRef target = ScopeText.ParseLinkEnd(Target, systemId, codeKindOf);
    ItemId sourcePointId = ItemId.Parse(SourcePoint);
    ItemId targetPointId = ItemId.Parse(TargetPoint);
    ItemId patternId = ItemId.Parse(Pattern);
    return new IntegrationRef(source, sourcePointId, target, targetPointId, patternId);
  }
}
