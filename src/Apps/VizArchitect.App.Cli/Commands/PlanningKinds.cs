using VizArchitect.App.Cli.Text;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Cli.Commands;

/// <summary>
/// Reads <c>--kind</c>: one of the labels the planning help offers, written with or without its
/// «guillemets».
/// </summary>
public static class PlanningKinds
{
  private static readonly char[] Guillemets = { '«', '»' };

  /// <summary>
  /// The kind and exact label <paramref name="text"/> names, from any kind the help offers.
  /// </summary>
  /// <exception cref="DomainRuleException">No kind has that label.</exception>
  public static PlanningKindChoice Pick(PlanningHelpDto help, string text)
  {
    return PickFrom(help.Kinds, text);
  }

  /// <summary>
  /// The label <paramref name="text"/> names, from the labels of <paramref name="kind"/> only.
  /// </summary>
  /// <exception cref="DomainRuleException">The kind has no such label.</exception>
  public static PlanningKindChoice Pick(PlanningHelpDto help, CodeNodeKind kind, string text)
  {
    IEnumerable<PlanningKindDto> kinds = help.Kinds.Where(candidate => candidate.Kind == kind);
    return PickFrom(kinds, text);
  }

  private static PlanningKindChoice PickFrom(IEnumerable<PlanningKindDto> kinds, string text)
  {
    List<PlanningKindDto> offered = kinds.ToList();
    string wanted = Bare(text);
    foreach (PlanningKindDto kind in offered)
    {
      string? label = kind.Labels.FirstOrDefault(candidate => string.Equals(Bare(candidate), wanted, StringComparison.OrdinalIgnoreCase));
      if (label is not null)
      {
        return new PlanningKindChoice(kind.Kind, label);
      }
    }

    string labels = string.Join(", ", offered.SelectMany(kind => kind.Labels));
    throw new DomainRuleException(string.Format(CliText.NoKindFormat, text, labels));
  }

  private static string Bare(string label) => label.Trim().Trim(Guillemets).Trim();
}
