using System.Text;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// Writes the path a change list line shows after its name: the names of the entries above it,
/// from the top down. A build unit or external package is followed by <c>#</c>; a namespace,
/// folder, file, package group, region or component by <c>/</c>; types and members are joined with
/// <c>.</c>, with nothing after the last one.
/// </summary>
public static class PlanChangePath
{
  private const string UnitSeparator = "#";
  private const string FolderSeparator = "/";
  private const string MemberSeparator = ".";

  /// <summary>
  /// The path of a run of entries, each holding the next; null for none.
  /// </summary>
  /// <param name="run">The entries, from the top down.</param>
  public static string? Of(IReadOnlyList<PlanChangeDto> run)
  {
    if (run.Count == 0)
    {
      return null;
    }

    StringBuilder path = new StringBuilder();
    for (int index = 0; index < run.Count; index++)
    {
      PlanChangeDto entry = run[index];
      bool isLast = index == run.Count - 1;
      string separator = SeparatorAfter(entry, isLast);
      path.Append(entry.Name);
      path.Append(separator);
    }

    return path.ToString();
  }

  private static string SeparatorAfter(PlanChangeDto entry, bool isLast)
  {
    ItemKind kind = entry.Item.Kind;
    if (kind is ItemKind.BuildUnit or ItemKind.ExternalPackage or ItemKind.PackageGroupMember)
    {
      return UnitSeparator;
    }

    if (kind is ItemKind.Type or ItemKind.Member or ItemKind.FlowStep)
    {
      return isLast ? string.Empty : MemberSeparator;
    }

    return FolderSeparator;
  }
}
