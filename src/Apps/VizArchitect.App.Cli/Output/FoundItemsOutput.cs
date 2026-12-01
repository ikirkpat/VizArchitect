namespace VizArchitect.App.Cli.Output;

/// <summary>
/// What <c>find</c> prints.
/// </summary>
/// <param name="Items">The items found, best match first.</param>
public sealed record FoundItemsOutput(IReadOnlyList<FoundItemOutput> Items);
