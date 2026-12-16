#!/bin/bash

# ====================================
# Builds the linux x64 .deb package without running the tests, uninstalls the
# installed version if there is one, then installs the new package.
# Run from the repo root.
#
# Example usage
#   ./builders/install-dev-build.sh
#   ./builders/install-dev-build.sh 1.0.0-dev2
#
# Every argument is passed on to builders/build-release-linux-x64.sh (see that script
# for what it takes). Installing asks for sudo.
# ====================================

set -euo pipefail

RELEASE_SCRIPT=builders/build-release-linux-x64.sh
NO_TESTS_FLAG=--no-tests
PACKAGE_NAME=vizarchitect
OUTPUT_DIR=bld
DEB_FILE_PATTERN="$PACKAGE_NAME-*-linux-x64.deb"

build_package() {
  "./$RELEASE_SCRIPT" "$NO_TESTS_FLAG" "$@"
}

# The build names the package after its version, so the newest matching file
# is the one just built.
newest_deb_file() {
  ls -t "$OUTPUT_DIR"/$DEB_FILE_PATTERN | head -n 1
}

is_package_installed() {
  dpkg -s "$PACKAGE_NAME" > /dev/null 2>&1
}

# Runs after the build, so a failed build leaves the installed version in place.
uninstall_package() {
  if ! is_package_installed; then
    echo "==> No installed $PACKAGE_NAME to remove"
    return
  fi

  echo "==> Uninstalling the installed $PACKAGE_NAME"
  sudo apt remove -y "$PACKAGE_NAME"
}

# apt, unlike dpkg, also installs the package's dependencies.
install_package() {
  local debFile
  debFile=$(newest_deb_file)

  echo "==> Installing $debFile"
  sudo apt install -y "./$debFile"
}

build_package "$@"
uninstall_package
install_package
