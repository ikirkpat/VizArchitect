using VizArchitect.CodePort;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Generating;

/// <summary>
/// Runs each read on a thread-pool task in this process, so several reads can go at once. An error
/// an adapter throws becomes the read's problem, so one failing read never stops the others; a
/// cancelled read still throws <see cref="OperationCanceledException"/>.
/// </summary>
public sealed class TaskCodeReads : ICodeReads
{
  private readonly IReadOnlyList<ICodeAdapter> adapters;

  /// <summary>
  /// Creates the reads over the registered language adapters.
  /// </summary>
  /// <param name="adapters">Every registered language adapter.</param>
  public TaskCodeReads(IReadOnlyList<ICodeAdapter> adapters)
  {
    this.adapters = adapters;
  }

  /// <inheritdoc />
  public async Task<CodeReadResult> Read(ItemId adapterId, string fullPath, IProgress<CodeReadProgress> progress, CancellationToken cancel)
  {
    ICodeAdapter adapter = adapters.Single(candidate => candidate.Id == adapterId);
    try
    {
      return await Task.Run(() => adapter.Read(fullPath, progress, cancel), cancel);
    }
    catch (OperationCanceledException)
    {
      throw;
    }
    catch (Exception exception)
    {
      string problem = string.Format(CodeGeneration.ReadFailedProblemFormat, exception.Message);
      return CodeReadResult.WithProblem(problem);
    }
  }
}
