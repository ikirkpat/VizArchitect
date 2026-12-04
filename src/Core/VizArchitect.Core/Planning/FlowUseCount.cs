using VizArchitect.Core.Systems;

namespace VizArchitect.Core.Planning;

/// <summary>
/// How often a member's flow uses another member before and after a plan change.
/// </summary>
/// <param name="Used">The member used.</param>
/// <param name="Before">How often the flow used it before.</param>
/// <param name="After">How often it uses it after.</param>
public sealed record FlowUseCount(LinkEnd Used, int Before, int After);
