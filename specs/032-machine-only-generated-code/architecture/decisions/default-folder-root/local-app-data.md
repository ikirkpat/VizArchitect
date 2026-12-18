# D2 option A: `LocalApplicationData`

## Changes

| Layer | File | Change |
| --- | --- | --- |
| Startup | `ApiAdapters/VizArchitectCoreOptions.cs` [CHANGED] | `CodeArtifactsRoot` (settable), default `DefaultCodeArtifactsRoot()` = `Path.Combine(GetFolderPath(LocalApplicationData), "VizArchitect", "code-artifacts")`. |
| Application | `Editing/CodeArtifactsPlaces.cs` [NEW] | Picks `<root>/<system-id>`, then `<root>/<system-id>-2`, … for the first name not on disk and not in the list. |

## Resulting folders

```text
Windows  C:\Users\<user>\AppData\Local\VizArchitect\code-artifacts\shop\
macOS    /Users/<user>/Library/Application Support/VizArchitect/code-artifacts/shop/
Linux    /home/<user>/.local/share/VizArchitect/code-artifacts/shop/
```

## Trade-offs

- ✅ Follows each OS's rule for a user's own data on one machine; large files never roam on Windows.
- ✅ Linux honors `$XDG_DATA_HOME`.
- ⚠️ On Windows and Linux, settings and code artifacts sit in two different parent folders.
