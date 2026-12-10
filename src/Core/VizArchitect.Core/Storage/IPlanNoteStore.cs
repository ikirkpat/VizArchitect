using VizArchitect.Core.Planning.Feedback;

namespace VizArchitect.Core.Storage;

/// <summary>
/// Reads and writes the threads in a plan's file, leaving the rest of the file as it is. A write
/// needs no edit lock: it rereads the file and makes its change on what's there now, so another
/// app's notes are never lost.
/// </summary>
public interface IPlanNoteStore
{
  /// <summary>
  /// The threads in the plan file now.
  /// </summary>
  /// <param name="planFile">The plan file's full path.</param>
  /// <exception cref="IOException">The file couldn't be read.</exception>
  /// <exception cref="UnauthorizedAccessException">The file can't be read by this app.</exception>
  /// <exception cref="VizArchitect.Domain.Common.SystemFolderException">The file isn't a plan file this app can read.</exception>
  Task<PlanThreads> ThreadsIn(string planFile);

  /// <summary>
  /// Everything in the plan file but its threads, as text, so two reads can tell whether the plan
  /// itself changed or only its threads; null when there's no file.
  /// </summary>
  /// <param name="planFile">The plan file's full path.</param>
  /// <exception cref="IOException">The file couldn't be read.</exception>
  /// <exception cref="UnauthorizedAccessException">The file can't be read by this app.</exception>
  /// <exception cref="VizArchitect.Domain.Common.SystemFolderException">The file isn't a plan file this app can read.</exception>
  Task<string?> PlanPartOf(string planFile);

  /// <summary>
  /// Makes <paramref name="change"/> on the threads in the file now, and writes them back.
  /// </summary>
  /// <param name="planFile">The plan file's full path.</param>
  /// <param name="change">The write, made on the threads read from the file; it may be made more than once.</param>
  /// <exception cref="VizArchitect.Domain.Common.DomainRuleException">The change breaks a rule.</exception>
  /// <exception cref="IOException">The file couldn't be read or written, or another app kept writing it.</exception>
  /// <exception cref="UnauthorizedAccessException">The file can't be written by this app.</exception>
  Task Update(string planFile, Func<PlanThreads, PlanThreads> change);
}
