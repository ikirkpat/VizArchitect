#!/bin/bash

# ====================================
# Tests VizArchitect, then builds the linux x64 .deb package.
# Run from the repo root.
#
# Example usage
#   ./builders/build-release-linux-x64.sh 1.0.0-alpha1
#   ./builders/build-release-linux-x64.sh --no-tests 1.0.0-alpha1
#
# Every argument except --no-tests is passed on to builders/build-linux-x64.sh
# (see that script for what it takes).
#
# The tests are the whole solution plus the release test, which publishes the
# CLI and checks it can read code. The performance tests are left out: they
# time a Release build and need a copy of MiRead's source.
# ====================================

set -euo pipefail

NO_TESTS_FLAG=--no-tests
SOLUTION=VizArchitect.sln
RELEASE_TESTS=tests/Apps/VizArchitect.App.Cli.ReleaseTests
LINUX_BUILDER=builders/build-linux-x64.sh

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

run_tests() {
  echo "==> Running the test suite"
  dotnet test "$SOLUTION"

  echo "==> Running the release test"
  dotnet test "$RELEASE_TESTS" -- xUnit.Explicit=only
}

build_package() {
  echo "==> Building the package"
  "./$LINUX_BUILDER" "${builder_args[@]}"
}

parse_args "$@"

if [ "$should_run_tests" = true ]; then
  run_tests
else
  echo "==> Skipping the tests ($NO_TESTS_FLAG)"
fi

build_package
