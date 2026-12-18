# D2 option B: Beside the settings

## Changes

| Layer | File | Change |
| --- | --- | --- |
| Startup | `ApiAdapters/VizArchitectCoreOptions.cs` [CHANGED] | `CodeArtifactsRoot` default = `code-artifacts` beside the code location settings file. |
| Application | `Editing/CodeArtifactsPlaces.cs` [NEW] | Same naming as option A. |

## Resulting folders

```text
Windows  C:\Users\<user>\AppData\Roaming\VizArchitect\code-artifacts\shop\
macOS    /Users/<user>/Library/Application Support/VizArchitect/code-artifacts/shop/
Linux    /home/<user>/.config/VizArchitect/code-artifacts/shop/
```

## Trade-offs

- ✅ Everything the app writes on a machine is under one folder.
- ⚠️ On Windows, large files roam with the user's profile, slowing sign-in on managed networks.
- ⚠️ On Linux, data sits in the config folder, against the XDG rules.
