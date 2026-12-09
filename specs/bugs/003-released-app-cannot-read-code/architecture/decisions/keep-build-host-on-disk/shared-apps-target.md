# Option: shared apps publish target

## Changes

| Layer | File | Change |
|---|---|---|
| Build | `src/Apps/Directory.Build.targets` [NEW] | Holds `KeepBuildHostOnDisk`: after `ComputeResolvedFilesToPublishList`, every `ResolvedFileToPublish` whose `RelativePath` starts with `BuildHost-` gets `ExcludeFromSingleFile="true"` |
| Build | `build.sh` | No change |
| Apps | both `.csproj` files | No change; MSBuild picks up the nearest `Directory.Build.targets` |

```xml
<Project>
  <!-- Roslyn's MSBuildWorkspace starts its build host from disk as its own process, so a
       single-file publish must leave the BuildHost-* folders as real files. -->
  <Target Name="KeepBuildHostOnDisk" AfterTargets="ComputeResolvedFilesToPublishList">
    <ItemGroup>
      <ResolvedFileToPublish
        Update="@(ResolvedFileToPublish)"
        Condition="$([System.String]::Copy('%(ResolvedFileToPublish.RelativePath)').StartsWith('BuildHost-'))"
        ExcludeFromSingleFile="true" />
    </ItemGroup>
  </Target>
</Project>
```

No API contract change.

## Trade-offs

- ✅ Keeps the single-file layout; the release folder stays small and tidy.
- ✅ One copy of the rule; both apps, and any app added later under `src/Apps/`, get it.
- ✅ Proven while designing: the published CLI read the sample project.
- ⚠️ A `Directory.Build.targets` is easy to overlook: someone reading an app's `.csproj` won't see it.
- ⚠️ Depends on Roslyn keeping the `BuildHost-` folder prefix; a rename would bring the bug back
  silently (D3's release check would catch it).

## Shape

```text
src/Apps/
  Directory.Build.targets      [NEW] KeepBuildHostOnDisk
  VizArchitect.App.Cli/        (unchanged)
  VizArchitect.App.Desktop/    (unchanged)
```

```mermaid
flowchart LR
  publish["build.sh: dotnet publish (single file)"] --> resolve["ComputeResolvedFilesToPublishList"]
  resolve --> keep["KeepBuildHostOnDisk [NEW]: BuildHost-* → ExcludeFromSingleFile"]
  keep --> bundle["Bundle everything else into the executable"]
  keep --> disk["BuildHost-netcore/, BuildHost-net472/ copied as files"]
```
