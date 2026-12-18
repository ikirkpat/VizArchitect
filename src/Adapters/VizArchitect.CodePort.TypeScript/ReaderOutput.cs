using System.Text.Json;
using System.Text.Json.Serialization;
using VizArchitect.Domain.Common;

namespace VizArchitect.CodePort.TypeScript;

/// <summary>
/// Takes the Node reader's output one line at a time: passes each progress line and the projects
/// line on as they come, and keeps the last line, a result or a problem, as the read's
/// <see cref="CodeReadResult"/>.
/// </summary>
internal sealed class ReaderOutput
{
  private static readonly JsonSerializerOptions JsonOptions = new JsonSerializerOptions(JsonSerializerDefaults.Web)
  {
    Converters = { new JsonStringEnumConverter() },
  };

  private readonly IProgress<CodeReadProgress> progress;

  /// <summary>Passes progress lines on to this progress.</summary>
  public ReaderOutput(IProgress<CodeReadProgress> progress)
  {
    this.progress = progress;
  }

  /// <summary>The read's result, once its result or problem line has been taken; null until then.</summary>
  public CodeReadResult? Result { get; private set; }

  /// <summary>Takes one line of the reader's output.</summary>
  /// <exception cref="JsonException">The line isn't one the reader writes.</exception>
  public void Take(string line)
  {
    ReaderLineJson? parsed = JsonSerializer.Deserialize<ReaderLineJson>(line, JsonOptions);
    if (parsed is null)
    {
      throw new JsonException("The reader wrote an empty line.");
    }

    if (parsed.Progress is not null)
    {
      CodeReadProgress report = ProgressOf(parsed.Progress);
      progress.Report(report);
      return;
    }

    if (parsed.Projects is not null)
    {
      CodeReadProgress found = CodeReadProgress.ProjectsFound(parsed.Projects);
      progress.Report(found);
      return;
    }

    if (parsed.Problem is not null)
    {
      Result = CodeReadResult.WithProblem(parsed.Problem);
      return;
    }

    if (parsed.Result is null)
    {
      throw new JsonException("The reader wrote a line with no progress, projects, result or problem.");
    }

    Result = ResultOf(parsed.Result);
  }

  private static CodeReadProgress ProgressOf(ProgressJson json)
  {
    return new CodeReadProgress(json.Stage, json.MemberName, json.MemberNumber, json.MemberTotal);
  }

  private static CodeReadResult ResultOf(ResultJson json)
  {
    List<CodeNodeInfo> nodes = json.Nodes.Select(NodeOf).ToList();
    List<CodeLinkInfo> links = json.Links.Select(LinkOf).ToList();
    List<CodePackageInfo> packages = json.Packages.Select(PackageOf).ToList();
    List<CodeFlowInfo> flows = json.Flows.Select(FlowOf).ToList();
    return new CodeReadResult(nodes, links, json.ProjectReferences, packages, null, flows);
  }

  private static CodeNodeInfo NodeOf(NodeJson json)
  {
    CodeKey key = CodeKey.Parse(json.Key);
    CodeKey? namespaceParent = OptionalKey(json.NamespaceParent);
    CodeKey? folderParent = OptionalKey(json.FolderParent);
    CodeSpotInfo? spot = null;
    if (json.Spot is not null)
    {
      spot = new CodeSpotInfo(json.Spot.FilePath, json.Spot.Line);
    }

    return new CodeNodeInfo(key, json.Kind, json.KindLabel, json.Name, namespaceParent, folderParent, spot, json.Details);
  }

  private static CodeLinkInfo LinkOf(LinkJson json)
  {
    CodeKey sourceKey = CodeKey.Parse(json.SourceKey);
    CodeTargetInfo target = TargetOf(json.Target);
    return new CodeLinkInfo(json.Kind, sourceKey, target);
  }

  private static CodeTargetInfo TargetOf(TargetJson json)
  {
    CodeKey key = CodeKey.Parse(json.Key);
    return new CodeTargetInfo(key, json.Kind, json.ProjectPath, json.PackageKey);
  }

  private static CodePackageInfo PackageOf(PackageJson json)
  {
    List<CodeNodeInfo> nodes = json.Nodes.Select(NodeOf).ToList();
    return new CodePackageInfo(json.Key, json.Name, json.Version, json.IsPlatform, nodes);
  }

  private static CodeFlowInfo FlowOf(FlowJson json)
  {
    CodeKey member = CodeKey.Parse(json.Member);
    List<CodeStepInfo> steps = json.Steps.Select(StepOf).ToList();
    return new CodeFlowInfo(member, steps);
  }

  private static CodeStepInfo StepOf(StepJson json)
  {
    CodeTargetInfo? target = null;
    if (json.Target is not null)
    {
      target = TargetOf(json.Target);
    }

    List<CodeBranchInfo> branches = json.Branches.Select(BranchOf).ToList();
    return new CodeStepInfo(json.Key, json.Kind, target, json.Text, json.Name, json.Line, branches);
  }

  private static CodeBranchInfo BranchOf(BranchJson json)
  {
    List<CodeStepInfo> steps = json.Steps.Select(StepOf).ToList();
    return new CodeBranchInfo(json.Label, steps);
  }

  private static CodeKey? OptionalKey(string? text)
  {
    if (text is null)
    {
      return null;
    }

    return CodeKey.Parse(text);
  }
}
