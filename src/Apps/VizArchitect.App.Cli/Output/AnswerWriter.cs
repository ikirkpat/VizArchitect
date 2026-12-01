using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace VizArchitect.App.Cli.Output;

/// <summary>
/// Prints a command's answer: one JSON object, <c>{ ok, result }</c> or <c>{ ok, error }</c>, or,
/// when readable text is asked for, the same content as indented <c>name: value</c> lines.
/// </summary>
public sealed class AnswerWriter
{
  /// <summary>The exit code of a command that worked.</summary>
  public const int OkExitCode = 0;

  /// <summary>The exit code of a command that failed.</summary>
  public const int ErrorExitCode = 1;

  /// <summary>The exit code of a command line that couldn't be understood.</summary>
  public const int UsageExitCode = 2;

  private const string Indent = "  ";
  private const string ListItemMark = "- ";
  private const string EmptyAnswerText = "ok";

  // Answers go to a terminal or an agent, never into a web page, so quotes, apostrophes and angle
  // brackets are written as they are rather than escaped for HTML.
  private static readonly JsonSerializerOptions JsonOptions = new JsonSerializerOptions(JsonSerializerDefaults.Web)
  {
    WriteIndented = true,
    IndentSize = 2,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
  };

  private readonly TextWriter output;

  /// <summary>
  /// Creates a writer that prints to <paramref name="output"/>.
  /// </summary>
  public AnswerWriter(TextWriter output)
  {
    this.output = output;
  }

  /// <summary>
  /// Prints a result and returns <see cref="OkExitCode"/>.
  /// </summary>
  /// <param name="result">One of the output records.</param>
  /// <param name="isText">Whether to print readable text instead of JSON.</param>
  public int Ok(object result, bool isText)
  {
    if (isText)
    {
      WriteText(result);
    }
    else
    {
      WriteJson(new OkAnswer(true, result));
    }

    return OkExitCode;
  }

  /// <summary>
  /// Prints a failure and returns <see cref="UsageExitCode"/> for a <see cref="ErrorKinds.Usage"/>
  /// failure, or <see cref="ErrorExitCode"/> for any other.
  /// </summary>
  /// <param name="error">Why the command failed.</param>
  /// <param name="isText">Whether to print readable text instead of JSON.</param>
  public int Fail(ErrorOutput error, bool isText)
  {
    if (isText)
    {
      WriteText(new TextError(error));
    }
    else
    {
      WriteJson(new FailAnswer(false, error));
    }

    if (error.Kind == ErrorKinds.Usage)
    {
      return UsageExitCode;
    }

    return ErrorExitCode;
  }

  /// <summary>
  /// Prints <paramref name="text"/> exactly as it is, not as an answer, and returns
  /// <see cref="OkExitCode"/>.
  /// </summary>
  public int Page(string text)
  {
    output.Write(text);
    return OkExitCode;
  }

  private void WriteJson(object answer)
  {
    string json = JsonSerializer.Serialize(answer, JsonOptions);
    output.WriteLine(json);
  }

  private void WriteText(object content)
  {
    JsonNode? node = JsonSerializer.SerializeToNode(content, JsonOptions);
    List<string> lines = new List<string>();
    AddLines(node, string.Empty, lines);
    if (lines.Count == 0)
    {
      lines.Add(EmptyAnswerText);
    }

    foreach (string line in lines)
    {
      output.WriteLine(line);
    }
  }

  private static void AddLines(JsonNode? node, string indent, List<string> lines)
  {
    if (node is JsonObject jsonObject)
    {
      AddObjectLines(jsonObject, indent, lines);
    }
    else if (node is JsonArray jsonArray)
    {
      AddArrayLines(jsonArray, indent, lines);
    }
    else
    {
      lines.Add(indent + ScalarText(node));
    }
  }

  private static void AddObjectLines(JsonObject jsonObject, string indent, List<string> lines)
  {
    foreach (KeyValuePair<string, JsonNode?> property in jsonObject)
    {
      if (property.Value is JsonObject || property.Value is JsonArray)
      {
        lines.Add($"{indent}{property.Key}:");
        AddLines(property.Value, indent + Indent, lines);
      }
      else
      {
        lines.Add($"{indent}{property.Key}: {ScalarText(property.Value)}");
      }
    }
  }

  // Each item starts with "- "; an item's later lines line up under its first.
  private static void AddArrayLines(JsonArray jsonArray, string indent, List<string> lines)
  {
    foreach (JsonNode? item in jsonArray)
    {
      List<string> itemLines = new List<string>();
      AddLines(item, string.Empty, itemLines);
      for (int index = 0; index < itemLines.Count; index++)
      {
        string prefix = Indent;
        if (index == 0)
        {
          prefix = ListItemMark;
        }

        lines.Add(indent + prefix + itemLines[index]);
      }
    }
  }

  private static string ScalarText(JsonNode? node)
  {
    if (node is JsonValue value && value.TryGetValue(out string? text))
    {
      return text;
    }

    return node?.ToJsonString() ?? string.Empty;
  }

  private sealed record OkAnswer(bool Ok, object Result);

  private sealed record FailAnswer(bool Ok, ErrorOutput Error);

  private sealed record TextError(ErrorOutput Error);
}
