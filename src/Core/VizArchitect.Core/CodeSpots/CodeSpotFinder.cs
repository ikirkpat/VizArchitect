using VizArchitect.Core.Api;
using VizArchitect.Core.CodeMaps;
using VizArchitect.Core.Storage;
using VizArchitect.Core.Systems;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.CodeSpots;

/// <summary>
/// Works out where each box's code is on this machine, so it can be opened in a code editor: a
/// build unit's file is its code path, a code file's comes from its folders, and a type's or
/// member's is where generating noted it. Boxes with nothing to open (components, packages,
/// namespaces, folders, and build units with no code path or a folder code path) get no spot.
/// Reads the disk only through <see cref="IDiskProbe"/>; changes nothing.
/// </summary>
public sealed class CodeSpotFinder
{
  /// <summary>Why code can't be opened when this machine has no code location for the system.</summary>
  public const string NoCodeLocationProblem =
    "No code location is set for this system on this machine, so its code can't be found. Set the code location first.";

  /// <summary>Why code can't be opened when its file isn't on disk; {0} is its path inside the code location.</summary>
  public const string CodeNotFoundProblemFormat =
    "Code not found: {0} isn't in the code location on this machine.";

  /// <summary>Why a type's or member's code can't be opened when where it's written wasn't noted.</summary>
  public const string RefreshNeededProblem =
    "Where this is written isn't known yet. Refresh its build unit's code, then try again.";

  private const char Separator = '/';

  private readonly SoftwareSystem system;
  private readonly CodeIndex index;
  private readonly string? codeLocation;
  private readonly IDiskProbe disk;

  /// <summary>
  /// Makes a finder for one state of a system.
  /// </summary>
  /// <param name="system">The system the boxes are from.</param>
  /// <param name="codeLocation">The full path of the code location in use on this machine, or null.</param>
  /// <param name="disk">What's on this machine's disk.</param>
  public CodeSpotFinder(SoftwareSystem system, string? codeLocation, IDiskProbe disk)
    : this(system, new CodeIndex(system), codeLocation, disk)
  {
  }

  /// <summary>
  /// Makes a finder for one state of a system, reading its code from an index already built for
  /// that same state.
  /// </summary>
  /// <param name="system">The system the boxes are from.</param>
  /// <param name="index">The system's code, indexed.</param>
  /// <param name="codeLocation">The full path of the code location in use on this machine, or null.</param>
  /// <param name="disk">What's on this machine's disk.</param>
  public CodeSpotFinder(SoftwareSystem system, CodeIndex index, string? codeLocation, IDiskProbe disk)
  {
    this.system = system;
    this.index = index;
    this.codeLocation = codeLocation;
    this.disk = disk;
  }

  /// <summary>
  /// The map with each box, and each box inside it, given its spot.
  /// </summary>
  /// <param name="map">A code map worked out for this system.</param>
  public CodeMapDto WithSpots(CodeMapDto map)
  {
    List<CodeBoxDto> boxes = map.Boxes.Select(WithSpot).ToList();
    return map with { Boxes = boxes };
  }

  private CodeBoxDto WithSpot(CodeBoxDto box)
  {
    List<CodeBoxDto> children = box.Children.Select(WithSpot).ToList();
    CodeSpotDto? spot = SpotOf(box.Ref);
    return box with { Children = children, Spot = spot };
  }

  /// <summary>
  /// Where a code box's code is: a build unit's project file, a code file, or the line a type or
  /// member is declared on. Null when it has no code of the system's to open, such as a package's.
  /// </summary>
  public CodeSpotDto? SpotOf(CodeBoxRef box)
  {
    BuildUnit? buildUnit = BuildUnitOf(box.Owner);
    if (buildUnit is null)
    {
      return null;
    }

    if (box.Key is null)
    {
      return BuildUnitSpot(buildUnit);
    }

    CodeOwner owner = CodeOwner.ForBuildUnit(buildUnit.ComponentId, buildUnit.Id);
    CodeNode? node = index.NodeOf(owner, box.Key);
    if (node is null)
    {
      return null;
    }

    switch (node.Kind)
    {
      case CodeNodeKind.File:
        return CodeFileSpot(buildUnit, owner, node);
      case CodeNodeKind.Type:
      case CodeNodeKind.Member:
        return WrittenSpot(node);
      default:
        return null;
    }
  }

  /// <summary>
  /// Where a step of a member's method flow is: its own line, in the file the member is written
  /// in. Null for a package's member.
  /// </summary>
  /// <param name="member">The member the step is in.</param>
  /// <param name="line">The step's line.</param>
  public CodeSpotDto? SpotOfStep(CodeBoxRef member, int line)
  {
    BuildUnit? buildUnit = BuildUnitOf(member.Owner);
    if (buildUnit is null || member.Key is null)
    {
      return null;
    }

    CodeOwner owner = CodeOwner.ForBuildUnit(buildUnit.ComponentId, buildUnit.Id);
    CodeNode? node = index.NodeOf(owner, member.Key);
    if (node?.Spot is null)
    {
      return new CodeSpotDto(null, null, null, RefreshNeededProblem);
    }

    return SpotAt(node.Spot.File, line);
  }

  private CodeSpotDto? BuildUnitSpot(BuildUnit buildUnit)
  {
    if (buildUnit.CodePath is null)
    {
      return null;
    }

    if (codeLocation is not null && disk.IsFolder(FullPathOf(buildUnit.CodePath)))
    {
      return null;
    }

    return SpotAt(buildUnit.CodePath, null);
  }

  // A code file is under its build unit's project folder, inside the folders holding it.
  private CodeSpotDto? CodeFileSpot(BuildUnit buildUnit, CodeOwner owner, CodeNode file)
  {
    if (buildUnit.CodePath is null)
    {
      return null;
    }

    List<string> parts = ProjectFolderPartsOf(buildUnit.CodePath);
    parts.AddRange(FolderNamesAbove(owner, file));
    parts.Add(file.Name);

    string joined = string.Join(Separator, parts);
    CodePath path = CodePath.Parse(joined);
    return SpotAt(path, null);
  }

  private CodeSpotDto WrittenSpot(CodeNode node)
  {
    if (node.Spot is null)
    {
      return new CodeSpotDto(null, null, null, RefreshNeededProblem);
    }

    return SpotAt(node.Spot.File, node.Spot.Line);
  }

  private CodeSpotDto SpotAt(CodePath path, int? line)
  {
    if (codeLocation is null)
    {
      return new CodeSpotDto(null, path, line, NoCodeLocationProblem);
    }

    string fullPath = FullPathOf(path);
    if (!disk.IsFile(fullPath))
    {
      string problem = string.Format(CodeNotFoundProblemFormat, path.Value);
      return new CodeSpotDto(null, path, line, problem);
    }

    return new CodeSpotDto(fullPath, path, line, null);
  }

  private BuildUnit? BuildUnitOf(CodeOwnerRef owner)
  {
    if (owner.BuildUnit is not BuildUnitRef buildUnitRef)
    {
      return null;
    }

    return system.Components
      .Where(component => component.Id == buildUnitRef.ComponentId)
      .SelectMany(component => component.BuildUnits)
      .FirstOrDefault(buildUnit => buildUnit.Id == buildUnitRef.Id);
  }

  // The project folder is the code path itself when it's a folder (as a TypeScript build unit's
  // can be), or the folder holding the project file otherwise.
  private List<string> ProjectFolderPartsOf(CodePath codePath)
  {
    List<string> parts = codePath.Value.Split(Separator).ToList();
    if (codeLocation is not null && disk.IsFolder(FullPathOf(codePath)))
    {
      return parts;
    }

    parts.RemoveAt(parts.Count - 1);
    return parts;
  }

  private IEnumerable<string> FolderNamesAbove(CodeOwner owner, CodeNode file)
  {
    Stack<string> names = new Stack<string>();
    CodeNode? folder = ParentFolderOf(owner, file);
    while (folder is not null)
    {
      names.Push(folder.Name);
      folder = ParentFolderOf(owner, folder);
    }

    return names;
  }

  private CodeNode? ParentFolderOf(CodeOwner owner, CodeNode node)
  {
    if (node.FolderParent is null)
    {
      return null;
    }

    return index.NodeOf(owner, node.FolderParent);
  }

  private string FullPathOf(CodePath path)
  {
    string combined = Path.Combine(codeLocation!, path.Value);
    return Path.GetFullPath(combined);
  }
}
