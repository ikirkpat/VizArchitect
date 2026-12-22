using System.Diagnostics;

namespace VizArchitect.App.Cli.ReleaseTests;

/// <summary>
/// What a finished program printed and how it ended.
/// </summary>
/// <param name="ExitCode">The program's exit code.</param>
/// <param name="StandardOutput">Everything it wrote to standard output.</param>
/// <param name="StandardError">Everything it wrote to standard error.</param>
public sealed record ProcessResult(int ExitCode, string StandardOutput, string StandardError)
{
  /// <summary>Everything it wrote to standard output and standard error, in that order.</summary>
  public string Output => StandardOutput + StandardError;
}

/// <summary>
/// Runs a program to the end and collects what it printed, for tests that drive a real build or a
/// published app.
/// </summary>
public static class ProcessRunner
{
  /// <summary>
  /// Runs <paramref name="fileName"/> with <paramref name="arguments"/> in
  /// <paramref name="workingDirectory"/> and waits for it to exit.
  /// </summary>
  public static Task<ProcessResult> Run(string fileName, string workingDirectory, params string[] arguments)
  {
    Dictionary<string, string> noVariables = new Dictionary<string, string>();
    return Run(fileName, workingDirectory, noVariables, arguments);
  }

  /// <summary>
  /// Runs <paramref name="fileName"/> as the other <c>Run</c> does, with
  /// <paramref name="environment"/> added to its environment variables.
  /// </summary>
  public static async Task<ProcessResult> Run(
    string fileName,
    string workingDirectory,
    IReadOnlyDictionary<string, string> environment,
    params string[] arguments)
  {
    ProcessStartInfo startInfo = new ProcessStartInfo(fileName, arguments)
    {
      WorkingDirectory = workingDirectory,
      RedirectStandardOutput = true,
      RedirectStandardError = true,
    };

    foreach (KeyValuePair<string, string> variable in environment)
    {
      startInfo.Environment[variable.Key] = variable.Value;
    }

    using Process process = Process.Start(startInfo)!;
    Task<string> standardOutput = process.StandardOutput.ReadToEndAsync();
    Task<string> standardError = process.StandardError.ReadToEndAsync();
    await process.WaitForExitAsync();

    string output = await standardOutput;
    string error = await standardError;
    return new ProcessResult(process.ExitCode, output, error);
  }
}
