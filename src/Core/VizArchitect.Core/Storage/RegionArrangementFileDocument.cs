using System.Text.Json.Serialization;

namespace VizArchitect.Core.Storage;

/// <summary>
/// How a region was arranged by hand on one map level, as its file holds it. Only the parts that
/// aren't automatic are written.
/// </summary>
/// <param name="Level">The map level.</param>
/// <param name="X">How far right its center is.</param>
/// <param name="Y">How far down its center is.</param>
/// <param name="Rotation">How far it's turned clockwise, in degrees.</param>
/// <param name="Width">Its width.</param>
/// <param name="Height">Its height.</param>
/// <param name="MiddleWidth">The width of its hollow middle.</param>
/// <param name="MiddleHeight">The height of its hollow middle.</param>
/// <param name="Place">Where a sub-region goes in the order of its parent's.</param>
/// <param name="Share">The part of its parent a sub-region takes up, from 0 to 1.</param>
public sealed record RegionArrangementFileDocument(
  MapLevelKeyFileDocument Level,
  [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] double? X = null,
  [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] double? Y = null,
  [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] double? Rotation = null,
  [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] double? Width = null,
  [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] double? Height = null,
  [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] double? MiddleWidth = null,
  [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] double? MiddleHeight = null,
  [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] double? Place = null,
  [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] double? Share = null);
