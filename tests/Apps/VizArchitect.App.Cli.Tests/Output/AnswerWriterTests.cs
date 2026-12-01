using System.Text.Json;
using VizArchitect.App.Cli.Output;

namespace VizArchitect.App.Cli.Tests.Output;

public class AnswerWriterTests
{
  [Fact]
  public void Ok_WritesOkTrueAndTheResultAsCamelCaseJson()
  {
    // Given
    StringWriter output = new StringWriter();
    AnswerWriter writer = new AnswerWriter(output);
    ComponentOutput component = new ComponentOutput("billing", "Billing", null);

    // When
    int exitCode = writer.Ok(component, false);

    // Then
    using JsonDocument answer = JsonDocument.Parse(output.ToString());
    Assert.Equal(AnswerWriter.OkExitCode, exitCode);
    Assert.True(answer.RootElement.GetProperty("ok").GetBoolean());
    JsonElement result = answer.RootElement.GetProperty("result");
    Assert.Equal("billing", result.GetProperty("id").GetString());
    Assert.Equal("Billing", result.GetProperty("name").GetString());
  }

  [Fact]
  public void Fail_WritesOkFalseWithTheErrorKindAndMessage()
  {
    // Given
    StringWriter output = new StringWriter();
    AnswerWriter writer = new AnswerWriter(output);
    ErrorOutput error = new ErrorOutput(ErrorKinds.Rule, "A name can't be blank.", null);

    // When
    int exitCode = writer.Fail(error, false);

    // Then
    using JsonDocument answer = JsonDocument.Parse(output.ToString());
    Assert.Equal(AnswerWriter.ErrorExitCode, exitCode);
    Assert.False(answer.RootElement.GetProperty("ok").GetBoolean());
    JsonElement written = answer.RootElement.GetProperty("error");
    Assert.Equal("rule", written.GetProperty("kind").GetString());
    Assert.Equal("A name can't be blank.", written.GetProperty("message").GetString());
    Assert.False(written.TryGetProperty("lock", out _));
  }

  [Fact]
  public void Ok_WithText_WritesReadableLines()
  {
    // Given
    StringWriter output = new StringWriter();
    AnswerWriter writer = new AnswerWriter(output);
    ComponentOutput component = new ComponentOutput("billing", "Billing", "Takes payments");

    // When
    writer.Ok(component, true);

    // Then
    string[] lines = output.ToString().Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);
    Assert.Equal(new[] { "id: billing", "name: Billing", "description: Takes payments" }, lines);
  }

  [Fact]
  public void Fail_WritesQuotesApostrophesAndAngleBracketsAsTheyAre()
  {
    // Given
    StringWriter output = new StringWriter();
    AnswerWriter writer = new AnswerWriter(output);
    string message = "\"core\" isn't a scope. Write one of: component:<id>.";
    ErrorOutput error = new ErrorOutput(ErrorKinds.Usage, message, null);

    // When
    writer.Fail(error, false);

    // Then
    Assert.Contains(message.Replace("\"", "\\\""), output.ToString());
  }
}
