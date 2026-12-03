using Microsoft.CodeAnalysis;

namespace VizArchitect.CodePort.Net;

/// <summary>
/// Turns a loaded project into what the adapter hands back.
/// </summary>
internal static class ProjectReader
{
  /// <summary>
  /// Everything the adapter reports about a loaded project.
  /// </summary>
  public static CodeReadResult Read(LoadedProject loaded)
  {
    Compilation compilation = loaded.Compilation!;
    Project project = loaded.Project!;
    IReadOnlyList<INamedTypeSymbol> shownTypes = SymbolReader.ShownTypesOf(compilation).ToList();
    TargetResolver targets = new TargetResolver(compilation, project);

    IReadOnlyList<CodeNodeInfo> nodes = SymbolReader.Read(compilation, project.FilePath!);
    IReadOnlyList<CodeLinkInfo> calls = new CallFinder(compilation, targets).Find(shownTypes);
    IReadOnlyList<CodeLinkInfo> inheritance = new InheritanceFinder(compilation, targets).Find(shownTypes);
    List<CodeLinkInfo> links = calls.Concat(inheritance).ToList();
    IReadOnlyList<CodeFlowInfo> flows = new FlowReader(compilation, targets).FlowsOf(shownTypes);

    return new CodeReadResult(
      nodes,
      links,
      targets.ProjectReferences(),
      targets.Packages(),
      null,
      flows);
  }
}
