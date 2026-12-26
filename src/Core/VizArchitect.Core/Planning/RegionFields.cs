using System.Globalization;
using VizArchitect.Core.Systems;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Planning;

/// <summary>
/// Turns a region into the fields a plan entry holds for it, and back. The nodes placed in it aren't
/// among them: each has an entry of its own.
/// </summary>
public static class RegionFields
{
  private const string X = "x";
  private const string Y = "y";
  private const string Rotation = "rotation";
  private const string Width = "width";
  private const string Height = "height";
  private const string MiddleWidth = "middleWidth";
  private const string MiddleHeight = "middleHeight";
  private const string Place = "place";
  private const string Share = "share";
  private const string True = "true";
  private const string False = "false";
  private const char PartSeparator = '.';

  /// <summary>
  /// Every field of a region. An arrangement's automatic parts are left out.
  /// </summary>
  public static IReadOnlyDictionary<string, string?> Of(Region region)
  {
    Dictionary<string, string?> fields = new Dictionary<string, string?>
    {
      [PlanFields.Id] = region.Id.Value,
      [PlanFields.Name] = region.Name,
      [PlanFields.Description] = region.Description,
      [PlanFields.Shape] = region.Shape?.ToString(),
      [PlanFields.Hollow] = region.IsHollow ? True : False,
      [PlanFields.Color] = region.Color.Value,
      [PlanFields.Parent] = region.ParentId?.Value,
      [PlanFields.Middle] = region.MiddleRegionId?.Value,
      [PlanFields.SubRegionNumber] = region.SubRegionNumber?.ToString(CultureInfo.InvariantCulture),
      [PlanFields.Home] = MapLevelText.Of(region.Home),
    };

    foreach (RegionArrangement arrangement in region.Arrangements)
    {
      string level = MapLevelText.Of(arrangement.Level);
      foreach ((string part, double? value) in PartsOf(arrangement).Where(pair => pair.Value is not null))
      {
        fields[NameOf(part, level)] = value!.Value.ToString("R", CultureInfo.InvariantCulture);
      }
    }

    return fields;
  }

  /// <summary>
  /// The region the fields describe. A missing shape is a rectangle, unless it's a sub-region, and a
  /// missing home is the system's level.
  /// </summary>
  /// <param name="id">Its ID.</param>
  /// <param name="fields">Its fields; an ID among them isn't used.</param>
  /// <param name="nodes">The nodes placed in it.</param>
  /// <exception cref="DomainRuleException">An ID, the color or a level isn't valid.</exception>
  public static Region ToRegion(ItemId id, IReadOnlyDictionary<string, string?> fields, IReadOnlyList<PlacedNode> nodes)
  {
    RegionColor color = RegionColor.Parse(fields.GetValueOrDefault(PlanFields.Color) ?? string.Empty);
    string? homeText = fields.GetValueOrDefault(PlanFields.Home);
    MapLevelKey home = homeText is null ? MapLevelKey.ForSystem() : MapLevelText.Parse(homeText);
    int? subRegionNumber = int.TryParse(fields.GetValueOrDefault(PlanFields.SubRegionNumber), CultureInfo.InvariantCulture, out int number) ? number : null;

    return new Region(id, fields.GetValueOrDefault(PlanFields.Name) ?? string.Empty, color, home)
    {
      Description = fields.GetValueOrDefault(PlanFields.Description),
      Shape = subRegionNumber is null ? ShapeIn(fields) : null,
      IsHollow = fields.GetValueOrDefault(PlanFields.Hollow) == True,
      ParentId = IdIn(fields, PlanFields.Parent),
      MiddleRegionId = IdIn(fields, PlanFields.Middle),
      SubRegionNumber = subRegionNumber,
      Nodes = nodes,
      Arrangements = ArrangementsIn(fields),
    };
  }

  /// <summary>
  /// The fields with the regions and levels they name put through <paramref name="map"/>.
  /// </summary>
  public static IReadOnlyDictionary<string, string?> WithItemsNamed(IReadOnlyDictionary<string, string?> fields, Func<PlanItemRef, PlanItemRef> map)
  {
    Dictionary<string, string?> named = new Dictionary<string, string?>();
    foreach ((string name, string? value) in fields)
    {
      if (TryReadName(name, out string part, out string level))
      {
        named[NameOf(part, Mapped(level, map))] = value;
      }
      else
      {
        named[name] = value is null ? null : MappedValue(name, value, map);
      }
    }

    return named;
  }

  /// <summary>
  /// Whether a field is the size of a region's hollow middle on a level.
  /// </summary>
  public static bool IsMiddleSize(string field) => TryReadName(field, out string part, out _) && part is MiddleWidth or MiddleHeight;

  private static IEnumerable<(string Part, double? Value)> PartsOf(RegionArrangement arrangement)
  {
    return new[]
    {
      (X, arrangement.Center?.X),
      (Y, arrangement.Center?.Y),
      (Rotation, arrangement.Rotation),
      (Width, arrangement.Size?.Width),
      (Height, arrangement.Size?.Height),
      (MiddleWidth, arrangement.MiddleSize?.Width),
      (MiddleHeight, arrangement.MiddleSize?.Height),
      (Place, arrangement.Place),
      (Share, arrangement.Share),
    };
  }

  private static IReadOnlyList<RegionArrangement> ArrangementsIn(IReadOnlyDictionary<string, string?> fields)
  {
    Dictionary<string, Dictionary<string, double>> partsByLevel = new Dictionary<string, Dictionary<string, double>>();
    foreach ((string name, string? text) in fields)
    {
      bool isPart = TryReadName(name, out string part, out string level);
      if (!isPart || !double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out double value))
      {
        continue;
      }

      if (!partsByLevel.TryGetValue(level, out Dictionary<string, double>? parts))
      {
        parts = new Dictionary<string, double>();
        partsByLevel[level] = parts;
      }

      parts[part] = value;
    }

    return partsByLevel.Select(pair => ArrangementOf(MapLevelText.Parse(pair.Key), pair.Value)).ToList();
  }

  private static RegionArrangement ArrangementOf(MapLevelKey level, IReadOnlyDictionary<string, double> parts)
  {
    double? PartOf(string part) => parts.TryGetValue(part, out double value) ? value : null;
    RegionSize? SizeOf(string width, string height) => PartOf(width) is double wide && PartOf(height) is double high ? new RegionSize(wide, high) : null;

    return new RegionArrangement(level)
    {
      Center = PartOf(X) is double x && PartOf(Y) is double y ? new RegionSpot(x, y) : null,
      Rotation = PartOf(Rotation),
      Size = SizeOf(Width, Height),
      MiddleSize = SizeOf(MiddleWidth, MiddleHeight),
      Place = PartOf(Place),
      Share = PartOf(Share),
    };
  }

  private static RegionShape ShapeIn(IReadOnlyDictionary<string, string?> fields)
  {
    return Enum.TryParse(fields.GetValueOrDefault(PlanFields.Shape), out RegionShape shape) ? shape : RegionShape.Rectangle;
  }

  private static ItemId? IdIn(IReadOnlyDictionary<string, string?> fields, string name)
  {
    string? text = fields.GetValueOrDefault(name);
    return text is null ? null : ItemId.Parse(text);
  }

  private static string NameOf(string part, string level) => PlanFields.ArrangementPrefix + part + PartSeparator + level;

  private static bool TryReadName(string field, out string part, out string level)
  {
    part = string.Empty;
    level = string.Empty;
    if (!field.StartsWith(PlanFields.ArrangementPrefix, StringComparison.Ordinal))
    {
      return false;
    }

    string[] parts = field.Substring(PlanFields.ArrangementPrefix.Length).Split(PartSeparator, 2);
    if (parts.Length != 2)
    {
      return false;
    }

    part = parts[0];
    level = parts[1];
    return true;
  }

  private static string MappedValue(string name, string value, Func<PlanItemRef, PlanItemRef> map)
  {
    return name switch
    {
      PlanFields.Parent or PlanFields.Middle or PlanFields.RegionId => map(PlanItemRef.ForRegion(ItemId.Parse(value))).Id!.Value,
      PlanFields.Home => Mapped(value, map),
      _ => value,
    };
  }

  private static string Mapped(string level, Func<PlanItemRef, PlanItemRef> map)
  {
    MapLevelKey named = PlanItemRenames.Level(MapLevelText.Parse(level), map);
    return MapLevelText.Of(named);
  }
}
