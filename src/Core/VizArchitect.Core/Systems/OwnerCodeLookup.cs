using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Systems;

/// <summary>
/// A system's build unit code and packages by their <see cref="CodeOwner"/>, so a code lookup
/// doesn't go through every component, build unit and package. It's a picture of the lists it was
/// made from: the system drops it whenever they change.
/// </summary>
internal sealed class OwnerCodeLookup
{
  private readonly Dictionary<CodeOwner, BuildUnitCode?> buildUnitCode;
  private readonly Dictionary<string, ExternalPackage> packages;

  private OwnerCodeLookup(Dictionary<CodeOwner, BuildUnitCode?> buildUnitCode, Dictionary<string, ExternalPackage> packages)
  {
    this.buildUnitCode = buildUnitCode;
    this.packages = packages;
  }

  /// <summary>
  /// The lookup for these components and packages. When an owner repeats, the first one in list
  /// order is kept, as a search in list order would find.
  /// </summary>
  public static OwnerCodeLookup Of(IEnumerable<Component> components, IEnumerable<ExternalPackage> externalPackages)
  {
    Dictionary<CodeOwner, BuildUnitCode?> buildUnitCode = new Dictionary<CodeOwner, BuildUnitCode?>();
    foreach (Component component in components)
    {
      AddBuildUnitCode(buildUnitCode, component);
    }

    Dictionary<string, ExternalPackage> packages = new Dictionary<string, ExternalPackage>();
    foreach (ExternalPackage package in externalPackages)
    {
      packages.TryAdd(package.Key, package);
    }

    return new OwnerCodeLookup(buildUnitCode, packages);
  }

  /// <summary>
  /// Every code node of a build unit's code or a package; empty when there's no such owner, or it
  /// has no code.
  /// </summary>
  public IReadOnlyList<CodeNode> NodesOf(CodeOwner owner)
  {
    if (owner.PackageKey is not null)
    {
      ExternalPackage? package = packages.GetValueOrDefault(owner.PackageKey);
      return package?.Nodes ?? Array.Empty<CodeNode>();
    }

    BuildUnitCode? code = buildUnitCode.GetValueOrDefault(owner);
    return code?.Nodes ?? Array.Empty<CodeNode>();
  }

  /// <summary>The code node with this key in a build unit's code or a package, or null.</summary>
  public CodeNode? NodeOf(CodeOwner owner, CodeKey key)
  {
    if (owner.PackageKey is not null)
    {
      ExternalPackage? package = packages.GetValueOrDefault(owner.PackageKey);
      return package?.NodeOf(key);
    }

    BuildUnitCode? code = buildUnitCode.GetValueOrDefault(owner);
    return code?.NodeOf(key);
  }

  // Every build unit is held, with or without code, so the first one with an owner wins even when
  // it has no code. Any other owner (a component, a package group) isn't held, so it finds nothing.
  private static void AddBuildUnitCode(Dictionary<CodeOwner, BuildUnitCode?> buildUnitCode, Component component)
  {
    foreach (BuildUnit buildUnit in component.BuildUnits)
    {
      CodeOwner owner = CodeOwner.ForBuildUnit(component.Id, buildUnit.Id);
      buildUnitCode.TryAdd(owner, buildUnit.Code);
    }
  }
}
