using System.ComponentModel;
using System.Diagnostics;
using System.Text.Json;

namespace VizArchitect.CodePort.TypeScript;

/// <summary>
/// Runs the Node reader (<c>typescript-reader/reader.js</c>, beside the app) on one project with the
/// <c>node</c> found on <c>PATH</c>, passing its progress on as it comes and handing back what it
/// found. Never throws for a read that goes wrong: Node not starting, the reader's own problem, a
/// crash or output it can't take all become the result's problem, written for the user. A cancelled
/// read stops the reader and throws <see cref="OperationCanceledException"/>.
/// </summary>
internal sealed class NodeReader
{
  private const string NodeCommand = "node";
  private const string ReaderFolderName = "typescript-reader";
  private const string ReaderFileName = "reader.js";
  private const string NoAnswerFormat = "The reader stopped without an answer (exit code {0}).";
  private const string BadOutputFormat = "The reader's output couldn't be read: {0}";

  /// <summary>Reads the project at this path, reporting each progress line to this progress.</summary>
  /// <exception cref="OperationCanceledException"><paramref name="cancel"/> was set before the read ended.</exception>
  public async Task<CodeReadResult> Run(string projectPath, IProgress<CodeReadProgress> progress, CancellationToken cancel)
  {
    cancel.ThrowIfCancellationRequested();
    Process? process = Start(projectPath);
    if (process is null)
    {
      return CodeReadResult.WithProblem(TypeScriptCodeAdapter.NoNodeProblem);
    }

    using (process)
    {
      using CancellationTokenRegistration whenCancelled = cancel.Register(() => Stop(process));
      Task<string> errors = process.StandardError.ReadToEndAsync();
      ReaderOutput output = new ReaderOutput(progress);
      string? badOutput = await TakeEveryLine(process, output);
      await process.WaitForExitAsync();
      string errorText = await errors;
      cancel.ThrowIfCancellationRequested();

      string? reason = FailureOf(output, badOutput, process.ExitCode, errorText);
      if (reason is not null)
      {
        return CannotLoad(projectPath, reason);
      }

      return output.Result!;
    }
  }

  // The started reader, or null when node can't be started.
  private static Process? Start(string projectPath)
  {
    string readerPath = Path.Combine(AppContext.BaseDirectory, ReaderFolderName, ReaderFileName);
    ProcessStartInfo startInfo = new ProcessStartInfo(NodeCommand);
    startInfo.ArgumentList.Add(readerPath);
    startInfo.ArgumentList.Add(projectPath);
    startInfo.RedirectStandardOutput = true;
    startInfo.RedirectStandardError = true;

    try
    {
      return Process.Start(startInfo);
    }
    catch (Win32Exception)
    {
      return null;
    }
  }

  // Stops the reader and anything it started; it may already have ended.
  private static void Stop(Process process)
  {
    try
    {
      process.Kill(true);
    }
    catch (InvalidOperationException)
    {
    }
  }

  // Takes every line the reader writes, to the end; gives why its output couldn't be taken, or null.
  private static async Task<string?> TakeEveryLine(Process process, ReaderOutput output)
  {
    string? badOutput = null;
    string? line = await process.StandardOutput.ReadLineAsync();
    while (line is not null)
    {
      if (badOutput is null)
      {
        badOutput = TakeLine(output, line);
      }

      line = await process.StandardOutput.ReadLineAsync();
    }

    return badOutput;
  }

  private static string? TakeLine(ReaderOutput output, string line)
  {
    try
    {
      output.Take(line);
      return null;
    }
    catch (JsonException exception)
    {
      return string.Format(BadOutputFormat, exception.Message);
    }
  }

  // Why the read failed, or null when the reader answered with a result.
  private static string? FailureOf(ReaderOutput output, string? badOutput, int exitCode, string errorText)
  {
    if (badOutput is not null)
    {
      return badOutput;
    }

    if (output.Result is null)
    {
      string? firstError = FirstLineOf(errorText);
      if (firstError is not null)
      {
        return firstError;
      }

      return string.Format(NoAnswerFormat, exitCode);
    }

    return output.Result.Problem;
  }

  private static CodeReadResult CannotLoad(string projectPath, string reason)
  {
    string projectName = Path.GetFileName(ProjectPath.FolderOf(projectPath));
    string cannotLoad = string.Format(TypeScriptCodeAdapter.CannotLoadFormat, projectName, reason);
    return CodeReadResult.WithProblem(cannotLoad);
  }

  private static string? FirstLineOf(string text)
  {
    string? firstLine = text
      .Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
      .FirstOrDefault();
    return firstLine;
  }
}
