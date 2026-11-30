namespace VizArchitect.Domain.Common;

/// <summary>
/// How the arrowhead at the end of a pattern's lines is drawn. Core says which; the app draws it.
/// </summary>
public enum ArrowHeadStyle
{
  /// <summary>Two strokes, open at the back: most patterns.</summary>
  Open,

  /// <summary>
  /// A closed, unfilled triangle, as UML draws it: a type built on another, by inheriting or
  /// implementing.
  /// </summary>
  Hollow,
}
