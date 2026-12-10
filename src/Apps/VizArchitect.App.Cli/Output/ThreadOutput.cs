namespace VizArchitect.App.Cli.Output;

/// <summary>
/// One thread, with every note, comment first.
/// </summary>
/// <param name="Id">The thread's ID.</param>
/// <param name="On">Each box and line it's on that's in the plan now, written as <c>comment add</c> takes them.</param>
/// <param name="Inside">For an inside comment, the box it's inside; otherwise left out.</param>
/// <param name="InsideWorld">True for a comment inside the world view; otherwise left out.</param>
/// <param name="Notes">Its notes, comment first.</param>
public sealed record ThreadOutput(string Id, IReadOnlyList<string> On, string? Inside, bool? InsideWorld, IReadOnlyList<NoteOutput> Notes);
