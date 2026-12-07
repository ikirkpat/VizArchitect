using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Cli.Running;

/// <summary>
/// A plan named on the command line: by the ID of a plan in the system's plans folder, or by its
/// plan file, anywhere.
/// </summary>
/// <param name="Text">What was typed, trimmed.</param>
public sealed record PlanArgument(string Text)
{
  /// <summary>
  /// Whether it names a plan file: text ending in <c>.vap</c>.
  /// </summary>
  public bool IsFile => PlanFileFormat.IsPlanFile(Text);

  /// <summary>
  /// The plan's ID, for a plan named by ID.
  /// </summary>
  /// <exception cref="DomainRuleException">The text isn't a valid ID.</exception>
  public ItemId Id => ItemId.Parse(Text);

  /// <summary>
  /// The plan file's full path, taken from <paramref name="workingFolder"/>, for a plan named by
  /// its file.
  /// </summary>
  public string FullPath(string workingFolder) => Path.GetFullPath(Text, workingFolder);
}
