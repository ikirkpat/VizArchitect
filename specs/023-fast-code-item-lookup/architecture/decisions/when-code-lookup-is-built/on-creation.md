# D2 option B: Build on creation

## Changes

| Layer | File | Change |
|---|---|---|
| Domain (`Systems/`) | `BuildUnitCode.cs` | [NEW] private `IReadOnlyDictionary<CodeKey, CodeNode>`, built in the constructor from `Nodes` (first wins). [NEW] `NodeOf(CodeKey)`. |
| Domain | `ExternalPackage.cs` | Same. |
| Domain | `CodeNodes` helper (shared, `Systems/`) | [NEW] one static method that builds the first-wins lookup. |

## API contract change

None.

## Trade-offs

- ✅ Simplest code, and safe across threads with no extra work.
- ⚠️ Every one of the 24 places that remakes an owner pays for a full build, even when only links changed. That could undo part of the speed-up while a plan is laid over the system.
- ⚠️ Loading a system builds every lookup up front.

## Shape

```csharp
private readonly IReadOnlyDictionary<CodeKey, CodeNode> nodesByKey;

/// <summary>The code node with this key, or null when there's none.</summary>
public CodeNode? NodeOf(CodeKey key) => nodesByKey.GetValueOrDefault(key);
```
