#!/bin/bash

# ====================================
# Tests VizArchitect, then builds every release package: the linux x64 .deb,
# the Windows x64 installer and the macOS Apple Silicon installer. Run from the
# repo root, on Linux.
#
# Example usage
#   ./builders/build-release.sh 1.0.0-alpha1
#   ./builders/build-release.sh --no-tests 1.0.0-alpha1
#
# Every argument except --no-tests is passed on to each package builder,
# builders/build-linux-x64.sh, builders/build-win-x64.sh and
# builders/build-osx-arm64.sh (see those scripts for what they take and where
# they put the package).
#
# The tests are the whole solution plus the release test, which publishes the
# CLI and checks it can read code. The performance tests are left out: they
# time a Release build and need a copy of MiRead's source.
# ====================================

set -euo pipefail

NO_TESTS_FLAG=--no-tests
SOLUTION=VizArchitect.sln
RELEASE_TESTS=tests/Apps/VizArchitect.App.Cli.ReleaseTests
PACKAGE_BUILDERS=(builders/build-linux-x64.sh builders/build-win-x64.sh builders/build-osx-arm64.sh)

# The tools the package builders need beyond the .NET SDK, checked before the
# tests so a missing one doesn't surface only after a long test run.
PACKAGING_TOOLS=(dpkg-deb makensis xar mkbom cpio)

should_run_tests=true
builder_args=()

parse_args() {
  for arg in "$@"; do
    if [ "$arg" = "$NO_TESTS_FLAG" ]; then
      should_run_tests=false
      continue
    fi

    builder_args+=("$arg")
  done
}

check_packaging_tools() {
  local missingTools=()

  for tool in "${PACKAGING_TOOLS[@]}"; do
    if ! command -v "$tool" > /dev/null; then
      missingTools+=("$tool")
    fi
  done

  if [ ${#missingTools[@]} -eq 0 ]; then
    return
  fi

  echo "Missing packaging tools: ${missingTools[*]}" >&2
  echo "dpkg-deb comes with dpkg; makensis with NSIS (sudo apt install nsis);" >&2
  echo "xar with sudo apt install xar; mkbom with bomutils (https://github.com/hogliux/bomutils)." >&2
  exit 1
}

run_tests() {
  echo "==> Running the test suite"
  dotnet test "$SOLUTION"

  echo "==> Running the release test"
  dotnet test "$RELEASE_TESTS" -- xUnit.Explicit=only
}

build_packages() {
  for builder in "${PACKAGE_BUILDERS[@]}"; do
    echo "==> Building the package with $builder"
    "./$builder" "${builder_args[@]}"
  done
}

parse_args "$@"
check_packaging_tools

if [ "$should_run_tests" = true ]; then
  run_tests
else
  echo "==> Skipping the tests ($NO_TESTS_FLAG)"
fi

build_packages
