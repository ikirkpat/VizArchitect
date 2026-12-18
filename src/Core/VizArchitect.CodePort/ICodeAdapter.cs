using VizArchitect.Domain.Common;

namespace VizArchitect.CodePort;

/// <summary>
/// Reads the code of one language. Core calls it to generate a build unit's contents; it only
/// reads, and Core decides what to do with what it found.
/// </summary>
public interface ICodeAdapter
{
  /// <summary>The adapter's ID, saved on each build unit that uses it, such as <c>csharp</c>.</summary>
  ItemId Id { get; }

  /// <summary>The name the user sees, such as "C#".</summary>
  string Name { get; }

  /// <summary>
  /// How the language groups its own code: by namespace for C#. A map of the language's build units
  /// starts grouped this way, and plan entries record their code's parent in it.
  /// </summary>
  CodeGrouping NaturalGrouping { get; }

  /// <summary>
  /// Reads the project at this full path. Never throws for code that can't be read: the result's
  /// <see cref="CodeReadResult.Problem"/> says why instead, written for the user. Core may read
  /// several projects at once, so an adapter keeps no state between reads.
  /// </summary>
  /// <param name="projectFilePath">The full path of the project file to read.</param>
  /// <param name="progress">
  /// Told each stage as it starts and each member as it's reached, on the thread the read runs on,
  /// in order.
  /// </param>
  /// <param name="cancel">Set when the read is no longer wanted; the read then stops early.</param>
  /// <exception cref="OperationCanceledException"><paramref name="cancel"/> was set before the read ended.</exception>
  Task<CodeReadResult> Read(string projectFilePath, IProgress<CodeReadProgress> progress, CancellationToken cancel);

  /// <summary>
  /// The path that stands for the project at this full path, for matching a linked project to a
  /// build unit: two paths of the same project give the same answer. Only works with the path; it
  /// never reads the disk.
  /// </summary>
  /// <param name="fullPath">The full path of a project, as a build unit's code path or a read's project reference gives it.</param>
  string ProjectOf(string fullPath);
}
