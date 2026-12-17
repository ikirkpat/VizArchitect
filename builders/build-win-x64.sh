#!/bin/bash

# ====================================
# Builds the VizArchitect Windows installer for x64, on Linux.
# Run from the repo root.
#
# Needs NSIS: sudo apt install nsis
#
# Example usage
#   ./builders/build-win-x64.sh 1.0.0-alpha1
#
# The version is SemVer, as in git tags. The apps and the installer report it
# as-is. Windows' file-version field takes only four numbers, so it gets the
# release part with a trailing .0 (1.0.0-alpha1 becomes 1.0.0.0).
#
# Output
#   bld/vizarchitect-{version}-win-x64-setup.exe
# ====================================

set -euo pipefail

VERSION="${1:-0.0.0-dev}"
FILE_VERSION="${VERSION%%-*}.0"

PACKAGE_NAME=vizarchitect
PRODUCT_NAME=VizArchitect
PUBLISHER="MiCH Development"
HOMEPAGE_URL=https://github.com/ikirkpat/VizArchitect
OUTPUT_DIR=bld
RUNTIME=win-x64
BINARY_SOURCE=$OUTPUT_DIR/$RUNTIME
PUBLISH_SCRIPT=builders/assets/build-binaries.sh
INSTALLER_SCRIPT=builders/assets/$PACKAGE_NAME-installer.nsi
INSTALLER_FILE=$OUTPUT_DIR/$PACKAGE_NAME-$VERSION-$RUNTIME-setup.exe

# The publish names the desktop app after its assembly. Its Windows file gets a
# friendlier name, the one Task Manager and Explorer show. Only the file is
# renamed: the assembly keeps its name, which the app's resource paths use.
PUBLISHED_DESKTOP_EXE_NAME=VizArchitect.App.Desktop.exe
DESKTOP_EXE_NAME="VizArchitect Desktop.exe"

# Made by builders/assets/make-icon.py, with the Linux icon.
ICON_FILE_NAME=$PACKAGE_NAME.ico
ICON_SOURCE=builders/assets/$ICON_FILE_NAME

# File types the desktop app opens. Windows ties each extension to a ProgID,
# the key that says how to open and show that type.
SYSTEM_FILE_EXTENSION=vas
SYSTEM_PROG_ID=$PRODUCT_NAME.System
PLAN_FILE_EXTENSION=vap
PLAN_PROG_ID=$PRODUCT_NAME.Plan

check_nsis_installed() {
  if command -v makensis > /dev/null; then
    return
  fi

  echo "makensis not found. Install NSIS: sudo apt install nsis" >&2
  exit 1
}

build_binaries() {
  "./$PUBLISH_SCRIPT" "$RUNTIME" clean
  "./$PUBLISH_SCRIPT" "$RUNTIME" desktop "$VERSION"
  "./$PUBLISH_SCRIPT" "$RUNTIME" cli "$VERSION"
}

rename_desktop_exe() {
  local desktopDir=$BINARY_SOURCE/desktop
  mv "$desktopDir/$PUBLISHED_DESKTOP_EXE_NAME" "$desktopDir/$DESKTOP_EXE_NAME"
}

# makensis reads paths relative to the .nsi file's folder, so every path it gets
# is absolute.
build_installer() {
  local repoRoot
  repoRoot=$(pwd)

  makensis -V2 \
    -DVERSION="$VERSION" \
    -DFILE_VERSION="$FILE_VERSION" \
    -DPRODUCT_NAME="$PRODUCT_NAME" \
    -DPUBLISHER="$PUBLISHER" \
    -DHOMEPAGE_URL="$HOMEPAGE_URL" \
    -DSOURCE_DIR="$repoRoot/$BINARY_SOURCE" \
    -DOUTPUT_FILE="$repoRoot/$INSTALLER_FILE" \
    -DICON_FILE="$repoRoot/$ICON_SOURCE" \
    -DICON_FILE_NAME="$ICON_FILE_NAME" \
    -DDESKTOP_EXE_NAME="$DESKTOP_EXE_NAME" \
    -DSYSTEM_FILE_EXTENSION="$SYSTEM_FILE_EXTENSION" \
    -DSYSTEM_PROG_ID="$SYSTEM_PROG_ID" \
    -DPLAN_FILE_EXTENSION="$PLAN_FILE_EXTENSION" \
    -DPLAN_PROG_ID="$PLAN_PROG_ID" \
    "$INSTALLER_SCRIPT"
}

check_nsis_installed
build_binaries
rename_desktop_exe
build_installer
