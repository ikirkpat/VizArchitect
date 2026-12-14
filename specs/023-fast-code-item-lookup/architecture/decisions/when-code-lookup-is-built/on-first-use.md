# D2 option A: Build on first use

## Changes

| Layer | File | Change |
|---|---|---|
| Domain (`Systems/`) | `BuildUnitCode.cs` | [NEW] private `Lazy<Dictionary<CodeKey, CodeNode>>` (thread-safe), made from `Nodes` (first wins). [NEW] `NodeOf(CodeKey)`. |
| Domain | `ExternalPackage.cs` | Same. |
| Domain | `CodeNodes` helper (shared, `Systems/`) | [NEW] one static method that builds the first-wins lookup from a node list, used by both, so the rule lives once. |

## API contract change

None.

## Trade-offs

- ✅ No cost when an owner is remade for link changes and never asked about.
- ✅ Same pattern as the `Lazy<CodeIndex>` already in `ReadSnapshot`.
- ⚠️ A `Lazy` field per owner: a little more memory and code than option B.

## Shape

```csharp
private readonly Lazy<IReadOnlyDictionary<CodeKey, CodeNode>> nodesByKey;

/// <summary>The code node with this key, or null when there's none.</summary>
public CodeNode? NodeOf(CodeKey key) => nodesByKey.Value.GetValueOrDefault(key);
```
