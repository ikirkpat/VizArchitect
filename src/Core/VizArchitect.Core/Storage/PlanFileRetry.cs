using System.Text.Json;

namespace VizArchitect.Core.Storage;

/// <summary>
/// Writes a plan file that another app may be writing too. It reads the file, makes the change on
/// what it read, and writes only if the file is still as it read it; if not, it starts over on the
/// new text, up to <see cref="MostTries"/> times. A note write and a plan save both go through it,
/// so neither loses what the other wrote.
/// </summary>
public sealed class PlanFileRetry
{
  /// <summary>How many times a write is tried before giving up.</summary>
  public const int MostTries = 5;

  /// <summary>Why a write gave up; {0} is the plan file's name.</summary>
  public const string BeingWrittenMessageFormat = "{0} is being written by another app; try again.";

  private readonly Func<Task>? betweenReadAndWrite;

  /// <summary>
  /// Creates a retrying writer.
  /// </summary>
  /// <param name="betweenReadAndWrite">
  /// Runs after each read and change, just before the file is checked again; tests use it to act
  /// out another app writing at that moment.
  /// </param>
  public PlanFileRetry(Func<Task>? betweenReadAndWrite = null)
  {
    this.betweenReadAndWrite = betweenReadAndWrite;
  }

  /// <summary>
  /// Writes the document <paramref name="change"/> makes from the file's document now.
  /// </summary>
  /// <param name="planFile">The plan file's full path.</param>
  /// <param name="change">Makes the document to write from the one in the file, or from null when there's no file yet. It may run more than once.</param>
  /// <exception cref="IOException">The file couldn't be read or written, or kept changing.</exception>
  /// <exception cref="UnauthorizedAccessException">The file can't be written by this app.</exception>
  /// <exception cref="VizArchitect.Domain.Common.SystemFolderException">The file isn't a plan file this app can read.</exception>
  public async Task Update(string planFile, Func<PlanFileDocument?, PlanFileDocument> change)
  {
    for (int tries = 0; tries < MostTries; tries++)
    {
      string? before = await TextOf(planFile);
      PlanFileDocument? document = before is null ? null : JsonSystemFolderStore.DocumentOf<PlanFileDocument>(before, planFile);
      PlanFileDocument changed = change(document);
      string json = JsonSerializer.Serialize(changed, JsonSystemFolderStore.JsonOptions);
      if (betweenReadAndWrite is not null)
      {
        await betweenReadAndWrite();
      }

      if (await TextOf(planFile) == before)
      {
        await SafeFileWriter.Write(planFile, json);
        return;
      }
    }

    throw new IOException(string.Format(BeingWrittenMessageFormat, Path.GetFileName(planFile)));
  }

  // The file's text, or null when there's no file.
  private static async Task<string?> TextOf(string planFile)
  {
    if (!File.Exists(planFile))
    {
      return null;
    }

    return await File.ReadAllTextAsync(planFile);
  }
}
