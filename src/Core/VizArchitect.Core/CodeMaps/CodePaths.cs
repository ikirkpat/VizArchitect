using VizArchitect.Core.Systems;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.CodeMaps;

/// <summary>
/// Names a code box by where it is: its build unit or package, then each node holding it.
/// </summary>
public static class CodePaths
{
  /// <summary>
  /// The way down to a box: its build unit or package, then each node holding it in this grouping,
  /// then the box itself.
  /// </summary>
  public static IReadOnlyList<CodeCrumb> To(SoftwareSystem system, CodeIndex index, CodeBoxKey box, CodeGrouping grouping)
  {
    CodeBoxKey ownerBox = new CodeBoxKey(box.Owner, null);
    List<CodeCrumb> path = new List<CodeCrumb> { new CodeCrumb(OwnerNameOf(system, box.Owner), CodeScope.ForBox(ownerBox)) };
    if (box.Key is null)
    {
      return path;
    }

    IEnumerable<CodeKey> keys = index.AncestorsOf(box.Owner, box.Key, grouping).Append(box.Key);
    foreach (CodeKey key in keys)
    {
      CodeNode node = index.NodeOf(box.Owner, key)!;
      CodeBoxKey nodeBox = new CodeBoxKey(box.Owner, key);
      path.Add(new CodeCrumb(node.Name, CodeScope.ForBox(nodeBox)));
    }

    return path;
  }

  /// <summary>The build unit's name, or the package's.</summary>
  public static string OwnerNameOf(SoftwareSystem system, CodeOwner owner)
  {
    if (owner.IsBuildUnit)
    {
      return system.Components
        .SelectMany(component => component.BuildUnits)
        .First(buildUnit => buildUnit.ComponentId == owner.ComponentId && buildUnit.Id == owner.BuildUnitId)
        .Name;
    }

    return PackageOf(system, owner).Name;
  }

  /// <summary>The package a package's code is in.</summary>
  public static ExternalPackage PackageOf(SoftwareSystem system, CodeOwner owner)
  {
    return system.ExternalPackages.First(package => package.Key == owner.PackageKey);
  }
}
