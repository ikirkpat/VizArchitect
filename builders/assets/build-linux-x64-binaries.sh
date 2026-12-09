#!/bin/bash

# ====================================
# Publishes the VizArchitect applications for linux x64.
# Run from the repo root.
#
# Example usage
#   ./builders/assets/build-linux-x64-binaries.sh clean
#   ./builders/assets/build-linux-x64-binaries.sh desktop
#   ./builders/assets/build-linux-x64-binaries.sh cli
#   ./builders/assets/build-linux-x64-binaries.sh cli 1.0.0-alpha1
#
# The optional second argument is the app version (SemVer); it defaults to
# 0.0.0-dev so local builds never claim to be a release.
# ====================================

BUILD_DIR=bld
LINUX_BUILD_DIR=${BUILD_DIR}/linux-x64

DESKTOP_BUILD_DIR=$LINUX_BUILD_DIR/desktop
DESKTOP_SRC=src/Apps/VizArchitect.App.Desktop/VizArchitect.App.Desktop.csproj

CLI_BUILD_DIR=$LINUX_BUILD_DIR/cli
CLI_SRC=src/Apps/VizArchitect.App.Cli/VizArchitect.App.Cli.csproj

VERSION="${2:-0.0.0-dev}"

if [ -z $1 ]; then
  echo "Whatchu buildin?"
elif [ $1 = "clean" ]; then
  rm -rf $LINUX_BUILD_DIR
elif [ $1 = "desktop" ]; then
  dotnet publish -c Release -r linux-x64 --self-contained true -p:PublishSingleFile=true -p:Version=$VERSION -o $DESKTOP_BUILD_DIR $DESKTOP_SRC
elif [ $1 = "cli" ]; then
  dotnet publish -c Release -r linux-x64 --self-contained true -p:PublishSingleFile=true -p:Version=$VERSION -o $CLI_BUILD_DIR $CLI_SRC
fi