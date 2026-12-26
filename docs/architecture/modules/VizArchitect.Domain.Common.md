# VizArchitect.Domain.Common Development Conventions

Applies on top of [Code Style](../../conventions/code-style.md),
[C# Code Style](../../conventions/csharp-code-style.md) and
[Service Architecture](../../conventions/service-architecture.md) — those still govern general C#
style and the rules for adding projects. This doc covers what's specific to
`VizArchitect.Domain.Common` (`src/Core/VizArchitect.Domain.Common`): the small domain value types
and errors that both [VizArchitect.Core](VizArchitect.Core.md) and
[VizArchitect.Core.Api](VizArchitect.Core.Api.md) use, so they can cross the boundary between the
app and Core. The desktop app references it directly too. Why it's a separate module is in
[request 004](../../../specs/004-core-api-boundary/request.md) (OQ1, OQ2, OQ7).

The project file (`VizArchitect.Domain.Common.csproj`) is empty: .NET 10, nullable and implicit
usings come from the repo's `Directory.Build.props`. It references nothing, and nothing in it may
depend on another project.

## Project layout

- **The project root** — every type is in the root folder and the `VizArchitect.Domain.Common`
  namespace: `ItemId`, `CodePath`, `CodeLocationSource`, `CodeArtifactsStorage` (where a system's
  code artifacts are saved: `Machine` or `SystemFiles`), `CodeArtifactsCarryOver` (what a save does
  with the ones in the old place: `Move`, `Delete` or `Leave`), `RegionColor` (a `#RRGGBB` color), `RegionShape` (a region's outline: rectangle, circle, oval, triangle,
  hexagon or octagon), `ItemKind` (the kinds of map item: component,
  build unit, system and external system; used by the Api's ID change and link ends, and by Core's
  integration points; also namespace, code folder, code file, type, member, external package,
  package group, a package's membership in one, `Region`, a node's place in one
  (`RegionPlacement`), and `FlowStep`, a step of a method flow that a
  plan changes), `FlowNodeKind` (the language-neutral kind of a method flow node: member use,
  decision, loop, try block, exit, inner function, and the drawn-only method at the top and arrow
  back), `GenerationStage` (the stages of reading a build unit: loading the project, reading
  members, finding calls, finding inheritance and reading method flows; shared by the port and
  Core.Api for generation progress),
  `IntegrationIcon` (which icon an integration point shows: package, arrow, call, inherits,
  implements, depends on or results in calls; the app draws it), `PatternOrigin` (whether a pattern's links are explicit, made by
  hand or found in code, or roll-up only), `FoundPlace` (where an item View → Find turned up is
  from the level looked at), `CodeKey` (an opaque,
  non-empty key a language adapter gives a code node), `CodeGrouping` (namespace or folder),
  `CodeNodeKind` (namespace, folder, file, type, member), `CodeOwnership` (viewed, other owned,
  external), `PlanStatus` (`New`, `Removed`, `Modified`, `Renamed`, `Moved`, `Unchanged`: what a
  plan does to an item), `ChangeAction` (what a change did, for confirmations), `DomainRuleException`, `EditLockedException` and `SystemFolderException`.

## Only value types and errors that cross the boundary

The module holds only what front ends and Core both need to name: the item ID and code path
values, the "which code location is used" choice, and the errors front ends catch. Domain
entities (system, component, build unit) and rules that aren't part of making a value, such as
the name rules, stay in Core (request 004, OQ1). Don't add an entity or a Core service here.

## Value types check themselves when they're made

A value type can only be made through a named factory that checks it, and it's immutable:
`ItemId.Parse`, `CodePath.Parse`, `CodeKey.Parse` and `RegionColor.Parse` (all `sealed record`s with a private
constructor) throw `DomainRuleException` with a message written for the user; `CodeKey.Parse`
refuses a blank key.

```csharp
public static ItemId Parse(string text)
{
  if (!AllowedFormat().IsMatch(text))
  {
    throw new DomainRuleException($"\"{text}\" isn't a valid ID. {FormatRule}");
  }

  return new ItemId(text);
}
```

`CodePath` works out its rules by hand rather than with `Path.IsPathRooted`, which only knows the
running OS's rules (see the comment in `CodePath.cs`). That way a path is judged the same on every
OS.

## Errors carry a message for the user

`DomainRuleException` (a broken rule), `EditLockedException` (a write refused because another
app holds the edit lock; it derives from `DomainRuleException`, so anything that shows a broken
rule shows it too, and it carries the holder, since when and the machine) and
`SystemFolderException` (a folder that can't be read, with the original error kept as the inner
exception) are the exception classes. Their message
is shown to the user as it is, so write it in plain English and name what's wrong.

## Testing

- The module has no test project of its own. Its types are unit tested in
  `tests/Core/VizArchitect.Core.Tests/Systems/` (`ItemIdTests.cs`, `CodePathTests.cs`), where
  they lived before the move.
