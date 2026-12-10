using VizArchitect.Core.Planning.Feedback;
using VizArchitect.Core.Storage;

namespace VizArchitect.Core.Tests.Fakes;

/// <summary>
/// Keeps each plan file's threads in memory, and records the file of every update.
/// </summary>
public sealed class FakePlanNoteStore : IPlanNoteStore
{
  private readonly Dictionary<string, PlanThreads> threadsByFile = new Dictionary<string, PlanThreads>();
  private readonly List<string> updatedFiles = new List<string>();
  private readonly Dictionary<string, string> planParts = new Dictionary<string, string>();

  /// <summary>The file of every update, in order.</summary>
  public IReadOnlyList<string> UpdatedFiles => updatedFiles;

  /// <summary>
  /// The threads the file holds now; empty for a file never written.
  /// </summary>
  public PlanThreads ThreadsOf(string planFile) => threadsByFile.GetValueOrDefault(planFile, PlanThreads.Empty);

  /// <summary>
  /// Puts threads in a file, as another app writing them would.
  /// </summary>
  public void Put(string planFile, PlanThreads threads) => threadsByFile[planFile] = threads;

  /// <summary>
  /// Puts the plan part of a file (everything but its threads), as a text to compare.
  /// </summary>
  public void PutPlanPart(string planFile, string planPart) => planParts[planFile] = planPart;

  /// <inheritdoc />
  /// <remarks>Null for a file whose plan part was never put.</remarks>
  public Task<string?> PlanPartOf(string planFile) => Task.FromResult(planParts.GetValueOrDefault(planFile));

  /// <inheritdoc />
  public Task<PlanThreads> ThreadsIn(string planFile) => Task.FromResult(ThreadsOf(planFile));

  /// <inheritdoc />
  public Task Update(string planFile, Func<PlanThreads, PlanThreads> change)
  {
    PlanThreads changed = change(ThreadsOf(planFile));
    threadsByFile[planFile] = changed;
    updatedFiles.Add(planFile);
    return Task.CompletedTask;
  }
}
