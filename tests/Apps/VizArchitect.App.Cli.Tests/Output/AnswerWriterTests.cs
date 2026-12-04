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

  [Theory]
  [InlineData(false)]
  [InlineData(true)]
  public void Ok_FlowFortyStepsDeep_WritesItWhole(bool isText)
  {
    // Given: each step down the tree is four levels of JSON (node, branches, branch, nodes), well
    // past the serializer's usual limit of 64.
    StringWriter output = new StringWriter();
    AnswerWriter writer = new AnswerWriter(output);
    FlowNodeOutput node = Step(40, Array.Empty<FlowBranchOutput>());
    for (int depth = 39; depth >= 0; depth--)
    {
      node = Step(depth, new[] { new FlowBranchOutput(null, new[] { node }) });
    }

    FlowOutput flow = new FlowOutput("node:member", Array.Empty<CrumbOutput>(), node, Array.Empty<FlowClassBoxOutput>());

    // When
    int exitCode = writer.Ok(flow, isText);

    // Then
    Assert.Equal(AnswerWriter.OkExitCode, exitCode);
    Assert.Contains("step 40", output.ToString());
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
  public void Ok_WithAPlanId_WritesItAtTheRoot()
  {
    // Given
    StringWriter output = new StringWriter();
    AnswerWriter writer = new AnswerWriter(output);
    ComponentOutput component = new ComponentOutput("billing", "Billing", null);

    // When
    writer.Ok(component, false, "add-payments");

    // Then
    using JsonDocument answer = JsonDocument.Parse(output.ToString());
    List<string> names = answer.RootElement.EnumerateObject().Select(property => property.Name).ToList();
    Assert.Equal(new[] { "ok", "planId", "result" }, names);
    Assert.Equal("add-payments", answer.RootElement.GetProperty("planId").GetString());
  }

  [Fact]
  public void Fail_WithAPlanId_WritesItAtTheRoot()
  {
    // Given
    StringWriter output = new StringWriter();
    AnswerWriter writer = new AnswerWriter(output);
    ErrorOutput error = new ErrorOutput(ErrorKinds.Rule, "There's no plan with the ID \"add-payments\".", null);

    // When
    writer.Fail(error, false, "add-payments");

    // Then
    using JsonDocument answer = JsonDocument.Parse(output.ToString());
    List<string> names = answer.RootElement.EnumerateObject().Select(property => property.Name).ToList();
    Assert.Equal(new[] { "ok", "planId", "error" }, names);
    Assert.Equal("add-payments", answer.RootElement.GetProperty("planId").GetString());
  }

  [Fact]
  public void Ok_WithoutAPlan_LeavesPlanIdOut()
  {
    // Given
    StringWriter output = new StringWriter();
    AnswerWriter writer = new AnswerWriter(output);
    ComponentOutput component = new ComponentOutput("billing", "Billing", null);

    // When
    writer.Ok(component, false, null);

    // Then
    using JsonDocument answer = JsonDocument.Parse(output.ToString());
    Assert.False(answer.RootElement.TryGetProperty("planId", out _));
  }

  [Fact]
  public void Ok_TextUnderAPlan_StartsWithPlanLine()
  {
    // Given
    StringWriter output = new StringWriter();
    AnswerWriter writer = new AnswerWriter(output);
    ComponentOutput component = new ComponentOutput("billing", "Billing", null);

    // When
    writer.Ok(component, true, "add-payments");

    // Then
    string[] lines = output.ToString().Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);
    Assert.Equal("plan: add-payments", lines[0]);
    Assert.Equal("id: billing", lines[1]);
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

  private static FlowNodeOutput Step(int depth, IReadOnlyList<FlowBranchOutput> branches)
  {
    return new FlowNodeOutput("path-" + depth, "step:" + depth, "decision", "step " + depth, null, null, null, branches, null, false, null, null);
  }
}
