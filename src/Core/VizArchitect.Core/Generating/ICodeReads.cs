using VizArchitect.CodePort;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Generating;

/// <summary>
/// Reads one project's code with one language adapter, apart from the caller, so a run can have
/// several reads going at once.
/// </summary>
public interface ICodeReads
{
  /// <summary>
  /// Reads the project at this full path with the adapter that has this ID. Never throws for code
  /// that can't be read, nor for an adapter that fails: the result's problem says why.
  /// </summary>
  /// <param name="adapterId">The ID of the language adapter to read with; it must be registered.</param>
  /// <param name="fullPath">The full path of the project to read.</param>
  /// <param name="progress">Told each stage and member the read reaches, on the read's own thread.</param>
  /// <param name="cancel">Set when the read is no longer wanted.</param>
  /// <exception cref="OperationCanceledException"><paramref name="cancel"/> was set before the read ended.</exception>
  Task<CodeReadResult> Read(ItemId adapterId, string fullPath, IProgress<CodeReadProgress> progress, CancellationToken cancel);
}
