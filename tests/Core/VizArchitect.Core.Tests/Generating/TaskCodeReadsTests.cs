using VizArchitect.CodePort;
using VizArchitect.Core.Generating;
using VizArchitect.Core.Tests.Fakes;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Tests.Generating;

public class TaskCodeReadsTests
{
  private static readonly string ApiPath = Path.GetFullPath("/code/shop/src/Orders.Api/Orders.Api.csproj");

  [Fact]
  public async Task Read_AdapterAnswers_ReturnsItsResult()
  {
    // Given
    FakeCodeAdapter adapter = new FakeCodeAdapter();
    CodeNodeInfo service = new CodeNodeInfo(CodeKey.Parse("T:Orders.Service"), CodeNodeKind.Type, "«class»", "Service", null, null);
    CodeReadResult scripted = new CodeReadResult(new[] { service }, Array.Empty<CodeLinkInfo>(), Array.Empty<string>(), Array.Empty<CodePackageInfo>(), null);
    adapter.Script(ApiPath, scripted);
    TaskCodeReads reads = new TaskCodeReads(new ICodeAdapter[] { adapter });

    // When
    CodeReadResult result = await reads.Read(FakeCodeAdapter.CSharpLanguageId, ApiPath, new RecordingProgress<CodeReadProgress>(), CancellationToken.None);

    // Then
    Assert.Same(scripted, result);
    Assert.Equal(new[] { ApiPath }, adapter.ReadPaths);
  }

  [Fact]
  public async Task Read_AdapterThrows_ReturnsAProblemNamingTheError()
  {
    // Given
    FakeCodeAdapter adapter = new FakeCodeAdapter();
    adapter.Failure = new InvalidOperationException("boom");
    TaskCodeReads reads = new TaskCodeReads(new ICodeAdapter[] { adapter });

    // When
    CodeReadResult result = await reads.Read(FakeCodeAdapter.CSharpLanguageId, ApiPath, new RecordingProgress<CodeReadProgress>(), CancellationToken.None);

    // Then
    string expected = string.Format(CodeGeneration.ReadFailedProblemFormat, "boom");
    Assert.Equal(expected, result.Problem);
  }

  [Fact]
  public async Task Read_AdapterBlocksItsThread_ReturnsToTheCallerAtOnce()
  {
    // Given
    using ManualResetEventSlim blocker = new ManualResetEventSlim(false);
    FakeCodeAdapter adapter = new FakeCodeAdapter();
    adapter.Blocker = blocker;
    TaskCodeReads reads = new TaskCodeReads(new ICodeAdapter[] { adapter });
    _ = Task.Delay(TimeSpan.FromSeconds(5)).ContinueWith(_ => blocker.Set());

    // When
    Task<CodeReadResult> read = reads.Read(FakeCodeAdapter.CSharpLanguageId, ApiPath, new RecordingProgress<CodeReadProgress>(), CancellationToken.None);
    bool hasReturnedWhileBlocked = !blocker.IsSet;
    blocker.Set();
    await read;

    // Then
    Assert.True(hasReturnedWhileBlocked);
  }
}
