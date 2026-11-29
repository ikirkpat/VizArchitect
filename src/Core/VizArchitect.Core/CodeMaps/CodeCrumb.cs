namespace VizArchitect.Core.CodeMaps;

/// <summary>
/// One step of the breadcrumb path down to a code level.
/// </summary>
/// <param name="Name">The name shown.</param>
/// <param name="Scope">The level it goes back to.</param>
public sealed record CodeCrumb(string Name, CodeScope Scope);
