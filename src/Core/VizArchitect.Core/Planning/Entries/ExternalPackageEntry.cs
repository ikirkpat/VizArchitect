using VizArchitect.Core.Systems;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Planning.Entries;

/// <summary>
/// An external package a plan adds, removes or changes: its name and version. Its key comes from
/// both, so a changed name or version gives it a new key.
/// </summary>
public sealed record ExternalPackageEntry(PlanItemRef Item, PlanEntryChange Change, IReadOnlyDictionary<string, string?> Fields)
  : PlanEntry(Item, Change, Fields)
{
  private const int PackageDepth = 3;

  /// <inheritdoc />
  protected override int Depth => PackageDepth;

  /// <inheritdoc />
  public override IReadOnlyDictionary<string, string?>? FieldsIn(SoftwareSystem system, PlanItemRef place)
  {
    ExternalPackage? package = system.ExternalPackages.FirstOrDefault(candidate => candidate.Key == place.CodeOwner!.PackageKey);
    if (package is null)
    {
      return null;
    }

    return new Dictionary<string, string?>
    {
      [PlanFields.Name] = package.Name,
      [PlanFields.Version] = package.Version,
    };
  }

  /// <inheritdoc />
  protected override void Add(SoftwareSystem shown, PlanItemRef place)
  {
    shown.AddPlannedPackage(NameOr(string.Empty), FieldOr(PlanFields.Version, null) ?? string.Empty);
  }

  /// <inheritdoc />
  protected override PlanItemRef Edit(SoftwareSystem shown, PlanItemRef place)
  {
    string currentKey = place.CodeOwner!.PackageKey!;
    IReadOnlyDictionary<string, string?> current = FieldsIn(shown, place)
      ?? throw new DomainRuleException(string.Format(SoftwareSystem.NoSuchPackageReasonFormat, currentKey));
    string name = NameOr(current[PlanFields.Name]!);
    string version = FieldOr(PlanFields.Version, current[PlanFields.Version]) ?? string.Empty;
    shown.EditPlannedPackage(currentKey, name, version);
    return PlanItemRef.ForPackage(ExternalPackage.KeyOf(name.Trim(), version.Trim()));
  }
}
