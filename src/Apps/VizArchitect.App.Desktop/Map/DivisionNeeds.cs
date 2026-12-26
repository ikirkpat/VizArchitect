namespace VizArchitect.App.Desktop.Map;

/// <summary>
/// What a divided region's parts asked for when it was laid out.
/// </summary>
/// <param name="Keys">The sub-regions' box keys, in order.</param>
/// <param name="Order">What each asks for, in the same order.</param>
/// <param name="FreeArea">The least area to leave free, for what's directly in the region.</param>
public sealed record DivisionNeeds(IReadOnlyList<string> Keys, IReadOnlyList<SliceNeed> Order, double FreeArea);
