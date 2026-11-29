using System.Text;
using VizArchitect.Core.Systems;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Generating;

/// <summary>
/// Names a build unit that generating adds, after its project: <c>Orders.Core</c> becomes the ID
/// <c>orders-core</c> and the name "Orders.Core", with <c>-2</c> / " 2" and up when they're taken
/// in the component.
/// </summary>
public static class BuildUnitNaming
{
  private const string FallbackId = "unit";
  private const string FallbackPrefix = "unit-";
  private const char Hyphen = '-';

  /// <summary>
  /// The first ID and name, from the project's name, that no build unit in the component has.
  /// </summary>
  public static BuildUnitName FreeIdAndName(Component component, string projectName)
  {
    string baseId = IdTextFrom(projectName);
    int number = 1;
    while (true)
    {
      string idText = number == 1 ? baseId : $"{baseId}-{number}";
      string name = number == 1 ? projectName : $"{projectName} {number}";
      if (IsFree(component, idText, name))
      {
        return new BuildUnitName(ItemId.Parse(idText), name);
      }

      number++;
    }
  }

  private static bool IsFree(Component component, string idText, string name)
  {
    return !component.BuildUnits.Any(
      buildUnit => buildUnit.Id.Value == idText || string.Equals(buildUnit.Name, name, StringComparison.OrdinalIgnoreCase));
  }

  // Lower case letters and digits, with every run of anything else as one hyphen, starting with a
  // letter so it's a valid ID.
  private static string IdTextFrom(string projectName)
  {
    StringBuilder id = new StringBuilder();
    foreach (char character in projectName.ToLowerInvariant())
    {
      if (char.IsAsciiLetterLower(character) || char.IsAsciiDigit(character))
      {
        id.Append(character);
      }
      else if (id.Length > 0 && id[id.Length - 1] != Hyphen)
      {
        id.Append(Hyphen);
      }
    }

    string text = id.ToString().TrimEnd(Hyphen);
    if (text.Length == 0)
    {
      return FallbackId;
    }

    if (!char.IsAsciiLetterLower(text[0]))
    {
      return FallbackPrefix + text;
    }

    return text;
  }
}
