using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Systems;

/// <summary>
/// Something to put in a region or take out of one: another region, or a node.
/// </summary>
/// <param name="Owner">The item, or what holds the code item.</param>
/// <param name="Key">The code item's key in <paramref name="Owner"/>; null for anything else.</param>
public sealed record RegionItem(CodeOwner Owner, CodeKey? Key);
