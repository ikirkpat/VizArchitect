using VizArchitect.Core.Systems;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Planning;

/// <summary>
/// Writes a map level as text, for the names and values of a plan entry's fields, and reads it back:
/// <c>world</c>, <c>system</c>, or a kind and an ID such as <c>component:orders</c>, followed by
/// <c>#</c> and a key for the inside of a code node.
/// </summary>
public static class MapLevelText
{
  private const string World = "world";
  private const string System = "system";
  private const string ComponentPrefix = "component:";
  private const string BuildUnitPrefix = "build-unit:";
  private const string PackagePrefix = "package:";
  private const string PackageGroupPrefix = "package-group:";
  private const string RegionPrefix = "region:";
  private const char BuildUnitSeparator = '/';
  private const char KeySeparator = '#';
  private const string NotALevelFormat = "\"{0}\" isn't a map level.";

  /// <summary>
  /// The level as text.
  /// </summary>
  public static string Of(MapLevelKey level)
  {
    if (level.IsWorld)
    {
      return World;
    }

    if (level.ComponentId is not null)
    {
      return ComponentPrefix + level.ComponentId;
    }

    if (level.Owner is not CodeOwner owner)
    {
      return System;
    }

    string ownerText = TextOf(owner);
    return level.Key is null ? ownerText : ownerText + KeySeparator + level.Key.Value;
  }

  /// <summary>
  /// The level a text names.
  /// </summary>
  /// <exception cref="DomainRuleException">It names none.</exception>
  public static MapLevelKey Parse(string text)
  {
    if (text == World)
    {
      return MapLevelKey.ForWorld();
    }

    if (text == System)
    {
      return MapLevelKey.ForSystem();
    }

    if (After(text, ComponentPrefix) is string componentId)
    {
      return MapLevelKey.ForComponent(ItemId.Parse(componentId));
    }

    string[] parts = text.Split(KeySeparator, 2);
    CodeOwner owner = OwnerIn(parts[0]) ?? throw new DomainRuleException(string.Format(NotALevelFormat, text));
    CodeKey? key = parts.Length == 1 ? null : CodeKey.Parse(parts[1]);
    return MapLevelKey.ForBox(owner, key);
  }

  private static string TextOf(CodeOwner owner)
  {
    if (owner.IsBuildUnit)
    {
      return BuildUnitPrefix + owner.ComponentId + BuildUnitSeparator + owner.BuildUnitId;
    }

    if (owner.IsPackageGroup)
    {
      return PackageGroupPrefix + owner.PackageGroupId;
    }

    return owner.IsRegion ? RegionPrefix + owner.RegionId : PackagePrefix + owner.PackageKey;
  }

  private static CodeOwner? OwnerIn(string text)
  {
    if (After(text, BuildUnitPrefix) is string buildUnit)
    {
      string[] ids = buildUnit.Split(BuildUnitSeparator);
      return ids.Length == 2 ? CodeOwner.ForBuildUnit(ItemId.Parse(ids[0]), ItemId.Parse(ids[1])) : null;
    }

    if (After(text, PackagePrefix) is string packageKey)
    {
      return CodeOwner.ForPackage(packageKey);
    }

    if (After(text, PackageGroupPrefix) is string groupId)
    {
      return CodeOwner.ForPackageGroup(ItemId.Parse(groupId));
    }

    return After(text, RegionPrefix) is string regionId ? CodeOwner.ForRegion(ItemId.Parse(regionId)) : null;
  }

  private static string? After(string text, string prefix)
  {
    return text.StartsWith(prefix, StringComparison.Ordinal) ? text.Substring(prefix.Length) : null;
  }
}
