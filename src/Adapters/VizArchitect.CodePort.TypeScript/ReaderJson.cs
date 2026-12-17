using VizArchitect.Domain.Common;

namespace VizArchitect.CodePort.TypeScript;

// The JSON lines the Node reader writes, as reader/src/output.ts describes them. Each shape is read
// as written and then turned into the port's record by ReaderOutput.

/// <summary>One line of the reader's output: exactly one of its parts is set.</summary>
internal sealed record ReaderLineJson(
  ProgressJson? Progress,
  ResultJson? Result,
  string? Problem,
  IReadOnlyList<string>? Projects = null);

/// <summary>One progress report.</summary>
internal sealed record ProgressJson(GenerationStage Stage, string? MemberName, int MemberNumber, int MemberTotal);

/// <summary>Everything a read found.</summary>
internal sealed record ResultJson(
  IReadOnlyList<NodeJson> Nodes,
  IReadOnlyList<LinkJson> Links,
  IReadOnlyList<string> ProjectReferences,
  IReadOnlyList<PackageJson> Packages,
  IReadOnlyList<FlowJson> Flows);

/// <summary>Where a type or member is written.</summary>
internal sealed record SpotJson(string FilePath, int Line);

/// <summary>One node found.</summary>
internal sealed record NodeJson(
  string Key,
  CodeNodeKind Kind,
  string KindLabel,
  string Name,
  string? NamespaceParent,
  string? FolderParent,
  SpotJson? Spot,
  IReadOnlyDictionary<string, string>? Details);

/// <summary>Where a link's far end is.</summary>
internal sealed record TargetJson(string Key, CodeNodeKind Kind, string? ProjectPath, string? PackageKey);

/// <summary>One link.</summary>
internal sealed record LinkJson(CodeLinkKind Kind, string SourceKey, TargetJson Target);

/// <summary>One package used, with only the nodes touched.</summary>
internal sealed record PackageJson(string Key, string Name, string Version, bool IsPlatform, IReadOnlyList<NodeJson> Nodes);

/// <summary>One member's flow.</summary>
internal sealed record FlowJson(string Member, IReadOnlyList<StepJson> Steps);

/// <summary>One step of a flow.</summary>
internal sealed record StepJson(
  string Key,
  FlowNodeKind Kind,
  TargetJson? Target,
  string? Text,
  string? Name,
  int Line,
  IReadOnlyList<BranchJson> Branches);

/// <summary>One branch of a step.</summary>
internal sealed record BranchJson(string? Label, IReadOnlyList<StepJson> Steps);
