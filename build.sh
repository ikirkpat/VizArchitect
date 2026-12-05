#!/bin/bash

# ====================================
# Builds the VizArchitect applications
# 
# Example usage
#   ./build.sh clean
#   ./build.sh desktop
#   ./build.sh cli
# ====================================

BUILD_DIR=bld

DESKTOP_BUILD_DIR=$BUILD_DIR/desktop
DESKTOP_SRC=src/Apps/VizArchitect.App.Desktop/VizArchitect.App.Desktop.csproj

CLI_BUILD_DIR=$BUILD_DIR/cli
CLI_SRC=src/Apps/VizArchitect.App.Cli/VizArchitect.App.Cli.csproj

if [ -z $1 ]; then
  echo "Whatchu buildin?"
elif [ $1 = "clean" ]; then
  rm -rf $BUILD_DIR
elif [ $1 = "desktop" ]; then
  dotnet publish -c Release -r linux-x64 --self-contained true -p:PublishSingleFile=true -o $DESKTOP_BUILD_DIR $DESKTOP_SRC
elif [ $1 = "cli" ]; then
  dotnet publish -c Release -r linux-x64 --self-contained true -p:PublishSingleFile=true -o $CLI_BUILD_DIR $CLI_SRC
fi