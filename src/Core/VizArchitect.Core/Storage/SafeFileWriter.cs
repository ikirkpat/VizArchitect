namespace VizArchitect.Core.Storage;

/// <summary>
/// Writes a file so a failure part-way never leaves it half written: the text goes to a temporary
/// file next to it first, which then replaces the real file in one move.
/// </summary>
public static class SafeFileWriter
{
  /// <summary>The ending of the temporary file a write goes to first.</summary>
  public const string TemporarySuffix = ".saving";

  /// <summary>
  /// Writes the text to the file, replacing what was there.
  /// </summary>
  public static async Task Write(string filePath, string text)
  {
    string temporaryPath = filePath + TemporarySuffix;

    try
    {
      await File.WriteAllTextAsync(temporaryPath, text);
      File.Move(temporaryPath, filePath, true);
    }
    finally
    {
      if (File.Exists(temporaryPath))
      {
        File.Delete(temporaryPath);
      }
    }
  }
}
