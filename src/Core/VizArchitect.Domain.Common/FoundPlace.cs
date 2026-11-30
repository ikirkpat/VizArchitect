namespace VizArchitect.Domain.Common;

/// <summary>
/// Where an item Find turned up is, from the level being looked at. Listed in this order.
/// </summary>
public enum FoundPlace
{
  /// <summary>A box of the level being looked at itself.</summary>
  CurrentLevel,

  /// <summary>Inside one of the level's boxes, at any depth.</summary>
  InsideCurrentLevel,

  /// <summary>Anywhere else in the system; found only when the whole system is searched.</summary>
  ElsewhereInSystem,
}
