#!/bin/bash

# ====================================
# Publishes the VizArchitect applications for one platform, self-contained as
# single files. Run from the repo root.
#
# Example usage
#   ./builders/assets/build-binaries.sh linux-x64 clean
#   ./builders/assets/build-binaries.sh linux-x64 desktop
#   ./builders/assets/build-binaries.sh win-x64 cli
#   ./builders/assets/build-binaries.sh win-x64 cli 1.0.0-alpha1
#
# The first argument is the .NET runtime identifier: linux-x64, win-x64 or
# osx-arm64. All publish from Linux; the SDK signs the macOS apps ad hoc. The optional third argument is the app version (SemVer);
# it defaults to 0.0.0-dev so local builds never claim to be a release.
#
# Output
#   bld/{runtime}/desktop/ and bld/{runtime}/cli/
# ====================================

set -euo pipefail

SUPPORTED_RUNTIMES="linux-x64 win-x64 osx-arm64"
BUILD_DIR=bld

DESKTOP_SRC=src/Apps/VizArchitect.App.Desktop/VizArchitect.App.Desktop.csproj
CLI_SRC=src/Apps/VizArchitect.App.Cli/VizArchitect.App.Cli.csproj

RUNTIME="${1:-}"
TARGET="${2:-}"
VERSION="${3:-0.0.0-dev}"

RUNTIME_BUILD_DIR=$BUILD_DIR/$RUNTIME

is_supported_runtime() {
  for supportedRuntime in $SUPPORTED_RUNTIMES; do
    if [ "$RUNTIME" = "$supportedRuntime" ]; then
      return 0
    fi
  done

  return 1
}

publish() {
  local project="$1"
  local outputDir="$2"

  dotnet publish -c Release \
    -r "$RUNTIME" \
    --self-contained true \
    -p:PublishSingleFile=true \
    -p:Version="$VERSION" \
    -o "$outputDir" \
    "$project"
}

if ! is_supported_runtime; then
  echo "Which platform? Expected one of: $SUPPORTED_RUNTIMES" >&2
  exit 1
fi

case "$TARGET" in
  clean)
    rm -rf "$RUNTIME_BUILD_DIR"
    ;;
  desktop)
    publish "$DESKTOP_SRC" "$RUNTIME_BUILD_DIR/desktop"
    ;;
  cli)
    publish "$CLI_SRC" "$RUNTIME_BUILD_DIR/cli"
    ;;
  *)
    echo "Whatchu buildin? Expected clean, desktop or cli" >&2
    exit 1
    ;;
esac
