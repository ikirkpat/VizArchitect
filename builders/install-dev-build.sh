#!/bin/bash

# ====================================
# Builds the linux x64 .deb package without running the tests, then installs it.
# Run from the repo root.
#
# Example usage
#   ./builders/install-dev-build.sh
#   ./builders/install-dev-build.sh 1.0.0-dev2
#
# Every argument is passed on to builders/release-linux-x64.sh (see that script
# for what it takes). Installing asks for sudo.
# ====================================

set -euo pipefail

RELEASE_SCRIPT=builders/release-linux-x64.sh
NO_TESTS_FLAG=--no-tests
OUTPUT_DIR=bld
DEB_FILE_PATTERN="vizarchitect-*-linux-x64.deb"

build_package() {
  "./$RELEASE_SCRIPT" "$NO_TESTS_FLAG" "$@"
}

# The build names the package after its version, so the newest matching file
# is the one just built.
newest_deb_file() {
  ls -t "$OUTPUT_DIR"/$DEB_FILE_PATTERN | head -n 1
}

# apt, unlike dpkg, also installs the package's dependencies. A dev build's
# version can sort below an installed release, so downgrades are allowed.
install_package() {
  local debFile
  debFile=$(newest_deb_file)

  echo "==> Installing $debFile"
  sudo apt install --allow-downgrades -y "./$debFile"
}

build_package "$@"
install_package
