using VizArchitect.CodePort;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Planning;

/// <summary>
/// Finds the planning help for a build unit's language by its adapter's ID. A build unit with no
/// adapter, or one whose adapter has no help, gets <see cref="PlainHelp"/> and keys Core makes from
/// the parent's key and the name; those won't match the real keys once the code is written.
/// </summary>
public sealed class PlanningHelpFinder
{
  private const string KeySeparator = ".";

  private static readonly CodeDetailField[] NoDetails = Array.Empty<CodeDetailField>();

  private readonly IReadOnlyList<ICodePlanningHelp> helps;

  /// <summary>
  /// Finds help among <paramref name="helps"/>.
  /// </summary>
  /// <param name="helps">Every language's planning help.</param>
  public PlanningHelpFinder(IEnumerable<ICodePlanningHelp> helps)
  {
    this.helps = helps.ToList();
  }

  /// <summary>
  /// The help for code with no language's help: every kind, with a plain label and no details.
  /// </summary>
  public static CodePlanningInfo PlainHelp { get; } = new CodePlanningInfo(new[]
  {
    new CodeKindHelp(CodeNodeKind.Namespace, new[] { "«namespace»" }, NoDetails),
    new CodeKindHelp(CodeNodeKind.Folder, new[] { "«folder»" }, NoDetails),
    new CodeKindHelp(CodeNodeKind.File, new[] { "«file»" }, NoDetails),
    new CodeKindHelp(CodeNodeKind.Type, new[] { "«type»" }, NoDetails),
    new CodeKindHelp(CodeNodeKind.Member, new[] { "«member»" }, NoDetails),
  });

  /// <summary>
  /// The help for a build unit's language, or <see cref="PlainHelp"/>.
  /// </summary>
  /// <param name="adapterId">The build unit's language adapter, or null for none.</param>
  public CodePlanningInfo HelpFor(ItemId? adapterId)
  {
    return HelpWithId(adapterId)?.Help ?? PlainHelp;
  }

  /// <summary>
  /// The key a planned code item gets: the language's, or one made from the parent's key and the
  /// name.
  /// </summary>
  /// <param name="adapterId">The build unit's language adapter, or null for none.</param>
  /// <param name="parent">The key of the node it's in, or null for the top of its build unit.</param>
  /// <param name="kind">Its kind.</param>
  /// <param name="kindLabel">Its label.</param>
  /// <param name="name">Its name.</param>
  /// <param name="details">Its detail fields, by name.</param>
  /// <param name="knownTypes">The keys of every type the system has, written or planned.</param>
  public CodeKey KeyFor(
    ItemId? adapterId,
    CodeKey? parent,
    CodeNodeKind kind,
    string kindLabel,
    string name,
    IReadOnlyDictionary<string, string> details,
    IReadOnlyCollection<CodeKey> knownTypes)
  {
    ICodePlanningHelp? help = HelpWithId(adapterId);
    if (help is not null)
    {
      return help.KeyFor(parent, kind, kindLabel, name, details, knownTypes);
    }

    if (parent is null)
    {
      return CodeKey.Parse(name);
    }

    return CodeKey.Parse(parent.Value + KeySeparator + name);
  }

  /// <summary>
  /// The name a planned code item is shown with: the language's, such as a method's name with its
  /// parameter types, or the name typed.
  /// </summary>
  /// <param name="adapterId">The build unit's language adapter, or null for none.</param>
  /// <param name="kind">Its kind.</param>
  /// <param name="kindLabel">Its label.</param>
  /// <param name="name">Its name as typed, or as the map shows it.</param>
  /// <param name="details">Its detail fields, by name.</param>
  public string NameFor(
    ItemId? adapterId,
    CodeNodeKind kind,
    string kindLabel,
    string name,
    IReadOnlyDictionary<string, string> details)
  {
    ICodePlanningHelp? help = HelpWithId(adapterId);
    if (help is null)
    {
      return name.Trim();
    }

    return help.NameFor(kind, kindLabel, name, details);
  }

  private ICodePlanningHelp? HelpWithId(ItemId? adapterId)
  {
    if (adapterId is null)
    {
      return null;
    }

    return helps.FirstOrDefault(help => help.AdapterId == adapterId);
  }
}
