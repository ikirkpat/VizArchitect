using System.Text.Json;
using VizArchitect.Core.Planning.Feedback;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Storage;

/// <summary>
/// Keeps a plan's threads in its plan file's <c>threads</c>, written through
/// <see cref="PlanFileRetry"/> so the rest of the file, and another app's notes, stay as they are.
/// </summary>
public sealed class JsonPlanNoteStore : IPlanNoteStore
{
  private readonly PlanFileRetry retry;

  /// <summary>
  /// Creates a store that writes through <paramref name="retry"/>, or an ordinary one.
  /// </summary>
  public JsonPlanNoteStore(PlanFileRetry? retry = null)
  {
    this.retry = retry ?? new PlanFileRetry();
  }

  /// <inheritdoc />
  public async Task<PlanThreads> ThreadsIn(string planFile)
  {
    string json = await File.ReadAllTextAsync(planFile);
    PlanFileDocument document = JsonSystemFolderStore.DocumentOf<PlanFileDocument>(json, planFile);
    return ThreadsOf(document, planFile);
  }

  /// <inheritdoc />
  public async Task<string?> PlanPartOf(string planFile)
  {
    if (!File.Exists(planFile))
    {
      return null;
    }

    string json = await File.ReadAllTextAsync(planFile);
    PlanFileDocument document = JsonSystemFolderStore.DocumentOf<PlanFileDocument>(json, planFile);
    PlanFileDocument planPart = document with { Threads = null };
    return JsonSerializer.Serialize(planPart, JsonSystemFolderStore.JsonOptions);
  }

  /// <inheritdoc />
  public Task Update(string planFile, Func<PlanThreads, PlanThreads> change)
  {
    return retry.Update(planFile, document =>
    {
      PlanFileDocument read = document ?? throw new FileNotFoundException($"{Path.GetFileName(planFile)} isn't there.", planFile);
      PlanThreads changed = change(ThreadsOf(read, planFile));
      return read with { Threads = ThreadFiles.ToDocument(changed) };
    });
  }

  private static PlanThreads ThreadsOf(PlanFileDocument document, string planFile)
  {
    try
    {
      return ThreadFiles.FromDocument(document.Threads);
    }
    catch (DomainRuleException exception)
    {
      throw new SystemFolderException($"{Path.GetFileName(planFile)} has a bad thread: {exception.Message}", exception);
    }
  }
}
