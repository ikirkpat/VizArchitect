using System.Text.Json;

namespace VizArchitect.App.Cli.Tests;

/// <summary>
/// What one command printed, and its exit code.
/// </summary>
public sealed class CliAnswer
{
  /// <summary>
  /// Keeps a command's exit code, output and log.
  /// </summary>
  public CliAnswer(int exitCode, string output, string log)
  {
    ExitCode = exitCode;
    Output = output;
    Log = log;
  }

  /// <summary>The command's exit code.</summary>
  public int ExitCode { get; }

  /// <summary>Everything the command printed to standard output.</summary>
  public string Output { get; }

  /// <summary>Everything the command logged to standard error.</summary>
  public string Log { get; }

  /// <summary>The printed answer, read as JSON.</summary>
  public JsonElement Json
  {
    get
    {
      using JsonDocument document = JsonDocument.Parse(Output);
      return document.RootElement.Clone();
    }
  }

  /// <summary>The answer's <c>result</c>.</summary>
  public JsonElement Result => Json.GetProperty("result");

  /// <summary>The answer's <c>error</c>.</summary>
  public JsonElement Error => Json.GetProperty("error");

  /// <summary>The answer's <c>error.kind</c>.</summary>
  public string? ErrorKind => Error.GetProperty("kind").GetString();
}
