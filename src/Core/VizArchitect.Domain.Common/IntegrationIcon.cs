namespace VizArchitect.Domain.Common;

/// <summary>
/// Which icon an integration point shows. Core says which; the app draws it.
/// </summary>
public enum IntegrationIcon
{
  /// <summary>A package: something installed into something else.</summary>
  Package,

  /// <summary>An arrow: one system calling another.</summary>
  Arrow,

  /// <summary>A call: code using a type or member.</summary>
  Call,

  /// <summary>Inheritance: a type built on a base type.</summary>
  Inherits,

  /// <summary>Implementation: a type fulfilling an interface.</summary>
  Implements,

  /// <summary>A dependency: one region needing another.</summary>
  DependsOn,

  /// <summary>Resulting calls: work in one region ending up as calls to another.</summary>
  ResultsInCalls,
}
