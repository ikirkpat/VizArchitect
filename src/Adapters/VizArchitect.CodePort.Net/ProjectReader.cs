using Microsoft.CodeAnalysis;
using VizArchitect.Domain.Common;

namespace VizArchitect.CodePort.Net;

/// <summary>
/// Turns a loaded project into what the adapter hands back.
/// </summary>
internal static class ProjectReader
{
  /// <summary>
  /// Everything the adapter reports about a loaded project, telling <paramref name="progress"/>
  /// each stage and member as it goes.
  /// </summary>
  /// <exception cref="OperationCanceledException"><paramref name="cancel"/> was set while reading.</exception>
  public static CodeReadResult Read(LoadedProject loaded, IProgress<CodeReadProgress> progress, CancellationToken cancel)
  {
    Compilation compilation = loaded.Compilation!;
    Project project = loaded.Project!;
    IReadOnlyList<INamedTypeSymbol> shownTypes = SymbolReader.ShownTypesOf(compilation).ToList();
    TargetResolver targets = new TargetResolver(compilation, project);
    int memberTotal = shownTypes.Sum(type => SymbolReader.ShownMembersOf(type).Count());
    ReadProgress readProgress = new ReadProgress(progress, memberTotal, cancel);

    readProgress.StartStage(GenerationStage.ReadingMembers);
    IReadOnlyList<CodeNodeInfo> nodes = SymbolReader.Read(compilation, project.FilePath!, readProgress);

    readProgress.StartStage(GenerationStage.FindingCalls);
    IReadOnlyList<CodeLinkInfo> calls = new CallFinder(compilation, targets).Find(shownTypes, readProgress);

    readProgress.StartStageWithoutMembers(GenerationStage.FindingInheritance);
    IReadOnlyList<CodeLinkInfo> inheritance = new InheritanceFinder(compilation, targets).Find(shownTypes);
    List<CodeLinkInfo> links = calls.Concat(inheritance).ToList();

    readProgress.StartStage(GenerationStage.ReadingMethodFlows);
    IReadOnlyList<CodeFlowInfo> flows = new FlowReader(compilation, targets).FlowsOf(shownTypes, readProgress);

    return new CodeReadResult(
      nodes,
      links,
      targets.ProjectReferences(),
      targets.Packages(),
      null,
      flows);
  }
}
