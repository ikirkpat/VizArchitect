using VizArchitect.Domain.Common;

namespace VizArchitect.CodePort;

/// <summary>
/// What one language offers when planning code that isn't written yet: the kinds of code item it
/// has, with its own labels and detail fields, and the key a planned item will have once it's
/// written. Core matches it to a build unit by <see cref="AdapterId"/>. Like
/// <see cref="ICodeAdapter"/>, it keeps no state about the system.
/// </summary>
public interface ICodePlanningHelp
{
  /// <summary>The ID of the language adapter this help goes with (its <see cref="ICodeAdapter.Id"/>).</summary>
  ItemId AdapterId { get; }

  /// <summary>The kinds of code item the language has, in the order they're offered.</summary>
  CodePlanningInfo Help { get; }

  /// <summary>
  /// The key a planned code item will have once it's written and read by the adapter.
  /// </summary>
  /// <param name="parent">The key of the node it's in, or null for the top of its build unit.</param>
  /// <param name="kind">Its kind.</param>
  /// <param name="kindLabel">Its label, one of <see cref="Help"/>'s labels for its kind.</param>
  /// <param name="name">Its name.</param>
  /// <param name="details">Its detail fields, by name, as <see cref="Help"/> lists them.</param>
  /// <param name="knownTypes">
  /// The keys of every type the system has, written or planned, so a type named in its details can
  /// be found wherever it is.
  /// </param>
  CodeKey KeyFor(
    CodeKey? parent,
    CodeNodeKind kind,
    string kindLabel,
    string name,
    IReadOnlyDictionary<string, string> details,
    IReadOnlyCollection<CodeKey> knownTypes);

  /// <summary>
  /// The name the map will show for a planned code item once it's written and read by the adapter,
  /// such as a method's name with its parameter types, so planned overloads can be told apart.
  /// </summary>
  /// <param name="kind">Its kind.</param>
  /// <param name="kindLabel">Its label, one of <see cref="Help"/>'s labels for its kind.</param>
  /// <param name="name">Its name as typed, or as the map shows it.</param>
  /// <param name="details">Its detail fields, by name, as <see cref="Help"/> lists them.</param>
  string NameFor(CodeNodeKind kind, string kindLabel, string name, IReadOnlyDictionary<string, string> details);
}
