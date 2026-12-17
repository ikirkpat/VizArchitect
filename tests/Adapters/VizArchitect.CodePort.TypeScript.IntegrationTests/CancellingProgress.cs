using VizArchitect.Domain.Common;

namespace VizArchitect.CodePort.TypeScript.IntegrationTests;

/// <summary>
/// Cancels a read, through the token source it's given, as soon as the read reports a given stage.
/// </summary>
public sealed class CancellingProgress : IProgress<CodeReadProgress>
{
  private readonly GenerationStage cancelAt;
  private readonly CancellationTokenSource source;

  /// <summary>Cancels <paramref name="source"/> when a report of <paramref name="cancelAt"/> comes.</summary>
  public CancellingProgress(GenerationStage cancelAt, CancellationTokenSource source)
  {
    this.cancelAt = cancelAt;
    this.source = source;
  }

  /// <inheritdoc />
  public void Report(CodeReadProgress value)
  {
    if (value.Stage == cancelAt)
    {
      source.Cancel();
    }
  }
}
