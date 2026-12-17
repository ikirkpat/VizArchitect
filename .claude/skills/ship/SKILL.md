---
name: ship
description: Ships a VizArchitect release. Builds the release packages (the Linux .deb, the Windows installer and the macOS .pkg) with builders/build-release.sh (tests included), then creates the GitHub release for its tag with all three attached and the README's introduction as the notes. Takes the version, such as 1.0.0-beta3, and an optional --no-tests to skip every test; without one, it reports the latest pre-release and stable release and asks for it. Use only when the user asks to ship or release a version.
argument-hint: "[version, e.g. 1.0.0-beta3; omit to see the latest releases] [--no-tests]"
metadata:
  author: "MiCH Development"
user-invocable: true
disable-model-invocation: true
---

<!--
Authoring constraints for this skill:
- Keep it short and succinct.
- Reference docs/skills; don't rehash their content.
- Add only what's asked. Ask before adding anything else.
-->

# Ship

## User Input

```text
$ARGUMENTS
```

Required: the version, in SemVer as the git tags use it, without the `v`: `1.0.0-beta3`,
`1.0.0`. A leading `v` is dropped.

Optional: `--no-tests`, to skip the test suite and the release test. Use it only when the user
passes it.

**No version given:** find the latest pre-release and the latest stable release on GitHub
(`gh release list --json tagName,isPrerelease,isDraft,publishedAt`, newest by `publishedAt`; drafts
don't count). Report each one's tag and date, or "none yet" if there isn't one. Then ask the user
what the version should be, and stop until they answer. Don't guess or suggest a version.

Names used below, for version `<version>`:

| Name | Value |
|---|---|
| Tag and title | `v<version>` |
| Linux package | `bld/vizarchitect-<version>-linux-x64.deb` |
| Windows package | `bld/vizarchitect-<version>-win-x64-setup.exe` |
| macOS package | `bld/vizarchitect-<version>-osx-arm64.pkg` |
| Pre-release | yes if `<version>` has a `-` suffix (`-alpha1`, `-beta3`), no otherwise |

## Steps

Stop and report at the first step that fails. Don't work around it.

### 1. Check before building

From the repo root:

- `gh auth status` succeeds.
- The branch is `main`, the working tree is clean (`git status --porcelain` prints nothing), and
  `main` matches `origin/main` after `git fetch origin`.
- The tag isn't taken: `git tag --list v<version>` prints nothing and
  `gh release view v<version>` fails with "release not found".

### 2. Build the packages

Run `./builders/build-release.sh <version>`. It runs the whole test suite and the release test,
then builds the `.deb`, the Windows installer and the macOS `.pkg`. The tools each needs are listed
in its builder's header; the script checks for them first. It takes several minutes, so run it in
the background and wait for it to finish. Pass `--no-tests` before the version only if the user
passed it. Otherwise, never pass it.

When it's done, check all three package files exist.

### 3. Write the release notes

The notes are the README's introduction, as in every release so far: `README.md` from the top
up to, but not including, the `## Applications` heading, with trailing blank lines removed.
Write them to a file in the session's scratchpad.

Don't add a change list or anything else unless the user asks.

### 4. Confirm, then create the release

Creating the release publishes it. Show the user, then ask them to confirm:

- the tag and title, `v<version>`, and the commit it will point to (`main`, with its short hash);
- whether it's a pre-release;
- the package files and their sizes;
- the first lines of the notes;
- that the tests were skipped, if `--no-tests` was passed.

On a yes, run:

```bash
gh release create v<version> \
  bld/vizarchitect-<version>-linux-x64.deb \
  bld/vizarchitect-<version>-win-x64-setup.exe \
  bld/vizarchitect-<version>-osx-arm64.pkg \
  --title v<version> \
  --notes-file <notes file> \
  --target main \
  [--prerelease]
```

`gh` creates the tag on `main`. Then `git fetch --tags` so the local repo has it.

### 5. Report

Give the release URL, the tag, the commit, whether it's a pre-release, the package names and sizes,
and the test results from step 2, or that the tests were skipped.
