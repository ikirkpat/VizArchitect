#!/bin/bash

# ====================================
# Builds the VizArchitect .deb package for linux x64.
# Run from the repo root.
#
# Example usage
#   ./builders/build-linux-x64.sh 1.0.0-alpha1
#
# The version is SemVer, as in git tags. The apps report it as-is; the package
# uses the Debian form, where "~" makes a pre-release sort before its release
# (1.0.0~alpha1 < 1.0.0), while "-" would mark a package revision instead.
#
# Output
#   bld/vizarchitect-{version}-linux-x64.deb
# ====================================

set -euo pipefail

VERSION="${1:-0.0.0-dev}"
DEB_VERSION="${VERSION/-/\~}"

PACKAGE_NAME=vizarchitect
OUTPUT_DIR=bld
RUNTIME=linux-x64
BINARY_SOURCE=$OUTPUT_DIR/$RUNTIME
PUBLISH_SCRIPT=builders/assets/build-binaries.sh
STAGING_DIR=$BINARY_SOURCE/deb
DEB_FILE=$OUTPUT_DIR/$PACKAGE_NAME-$VERSION-linux-x64.deb

INSTALL_DIR=/usr/lib/$PACKAGE_NAME
DESKTOP_BINARY=$INSTALL_DIR/desktop/VizArchitect.App.Desktop
CLI_BINARY=$INSTALL_DIR/cli/vizarchitect
DESKTOP_COMMAND=$PACKAGE_NAME-desktop
# The class name Avalonia gives the app's windows: the desktop app's assembly name.
# The dock matches windows to the desktop entry by it, to show the app's icon.
DESKTOP_WINDOW_CLASS=VizArchitect.App.Desktop
CLI_COMMAND=$PACKAGE_NAME

APP_ID=org.michdev.$PACKAGE_NAME
DEVELOPER_ID=org.michdev
DEVELOPER_NAME="MiCH Development"
SUMMARY="Deterministic architecture visualization for software systems"
HOMEPAGE_URL=https://github.com/ikirkpat/VizArchitect
APP_CATEGORY=Development
METAINFO_INSTALL_PATH=/usr/share/metainfo/$APP_ID.metainfo.xml

# The package description is the README's intro: the paragraphs between these headings.
README_FILE=README.md
README_INTRO_START="# VizArchitect"
README_INTRO_END="## Deterministic"

# A square, rounded-corner copy of vizarchitect-logo.png, made by
# builders/assets/make-icon.py. Icon themes need square images, and the folder
# name must match the image's size.
ICON_SOURCE=builders/assets/$PACKAGE_NAME.png
ICON_INSTALL_PATH=/usr/share/icons/hicolor/512x512/apps/$PACKAGE_NAME.png

# File types the desktop app opens. Registering them makes it the default app
# for these files, since no other app claims them.
MIME_INSTALL_PATH=/usr/share/mime/packages/$PACKAGE_NAME.xml
SYSTEM_MIME_TYPE=application/x-$PACKAGE_NAME-system
SYSTEM_FILE_EXTENSION=vas
PLAN_MIME_TYPE=application/x-$PACKAGE_NAME-plan
PLAN_FILE_EXTENSION=vap

MAN_PAGE_SOURCE=docs/cli/$CLI_COMMAND.1
MAN_PAGE_INSTALL_PATH=/usr/share/man/man1/$CLI_COMMAND.1.gz

build_binaries() {
  "./$PUBLISH_SCRIPT" "$RUNTIME" clean
  "./$PUBLISH_SCRIPT" "$RUNTIME" desktop "$VERSION"
  "./$PUBLISH_SCRIPT" "$RUNTIME" cli "$VERSION"
}

reset_staging_dir() {
  rm -rf "$STAGING_DIR"
  mkdir -p "$STAGING_DIR/DEBIAN"
  mkdir -p "$STAGING_DIR$INSTALL_DIR"
  mkdir -p "$STAGING_DIR/usr/bin"
  mkdir -p "$STAGING_DIR/usr/share/applications"
}

stage_binaries() {
  cp -r "$BINARY_SOURCE/desktop" "$STAGING_DIR$INSTALL_DIR/desktop"
  cp -r "$BINARY_SOURCE/cli" "$STAGING_DIR$INSTALL_DIR/cli"
  find "$STAGING_DIR$INSTALL_DIR" \( -name '*.pdb' -o -name '*.xml' \) -delete

  ln -s "$DESKTOP_BINARY" "$STAGING_DIR/usr/bin/$DESKTOP_COMMAND"
  ln -s "$CLI_BINARY" "$STAGING_DIR/usr/bin/$CLI_COMMAND"
}

stage_icon() {
  mkdir -p "$(dirname "$STAGING_DIR$ICON_INSTALL_PATH")"
  cp "$ICON_SOURCE" "$STAGING_DIR$ICON_INSTALL_PATH"
}

# Debian expects man pages compressed with -9n; -n leaves out the timestamp so
# rebuilding the same page gives the same bytes.
stage_man_page() {
  mkdir -p "$(dirname "$STAGING_DIR$MAN_PAGE_INSTALL_PATH")"
  gzip -9n -c "$MAN_PAGE_SOURCE" > "$STAGING_DIR$MAN_PAGE_INSTALL_PATH"
}

write_desktop_entry() {
  cat > "$STAGING_DIR/usr/share/applications/$PACKAGE_NAME.desktop" <<EOF
[Desktop Entry]
Type=Application
Name=VizArchitect
Exec=$DESKTOP_COMMAND %f
Icon=$PACKAGE_NAME
StartupWMClass=$DESKTOP_WINDOW_CLASS
Terminal=false
Categories=$APP_CATEGORY;
MimeType=$SYSTEM_MIME_TYPE;$PLAN_MIME_TYPE;
EOF
}

# Both file types are JSON, so they are sub-classes of it: text editors stay in
# "Open With". The glob weight is above the default so the extension wins over
# a guess from the file's contents. dpkg refreshes the MIME and desktop-entry
# caches on its own when files land in these folders, so no postinst is needed.
write_mime_types() {
  mkdir -p "$(dirname "$STAGING_DIR$MIME_INSTALL_PATH")"
  cat > "$STAGING_DIR$MIME_INSTALL_PATH" <<EOF
<?xml version="1.0" encoding="UTF-8"?>
<mime-info xmlns="http://www.freedesktop.org/standards/shared-mime-info">
  <mime-type type="$SYSTEM_MIME_TYPE">
    <comment>VizArchitect system</comment>
    <sub-class-of type="application/json"/>
    <icon name="$PACKAGE_NAME"/>
    <glob pattern="*.$SYSTEM_FILE_EXTENSION" weight="60"/>
  </mime-type>
  <mime-type type="$PLAN_MIME_TYPE">
    <comment>VizArchitect plan</comment>
    <sub-class-of type="application/json"/>
    <icon name="$PACKAGE_NAME"/>
    <glob pattern="*.$PLAN_FILE_EXTENSION" weight="60"/>
  </mime-type>
</mime-info>
EOF
}

# Prints each intro paragraph of the README on its own line.
readme_intro_paragraphs() {
  awk -v start="$README_INTRO_START" -v end="$README_INTRO_END" '
    $0 == start { isInside = 1; next }
    $0 == end { isInside = 0 }
    isInside && NF { print }
  ' "$README_FILE"
}

# Debian's long description: lines start with a space, wrap under 80 columns,
# and paragraphs are separated by a line holding only " .".
control_long_description() {
  local isFirstParagraph=true

  readme_intro_paragraphs | while IFS= read -r paragraph; do
    if [ "$isFirstParagraph" = false ]; then
      echo " ."
    fi
    isFirstParagraph=false

    echo "$paragraph" | fold -s -w 78 | sed -e 's/ *$//' -e 's/^/ /'
  done
}

metainfo_description_paragraphs() {
  readme_intro_paragraphs | sed \
    -e 's/&/\&amp;/g' \
    -e 's/</\&lt;/g' \
    -e 's/>/\&gt;/g' \
    -e 's|^|    <p>|' \
    -e 's|$|</p>|'
}

# The metainfo file is what software installers read for the publisher, release
# date and description.
write_metainfo_file() {
  local releaseDate
  releaseDate=$(date +%F)

  mkdir -p "$(dirname "$STAGING_DIR$METAINFO_INSTALL_PATH")"
  cat > "$STAGING_DIR$METAINFO_INSTALL_PATH" <<EOF
<?xml version="1.0" encoding="UTF-8"?>
<component type="desktop-application">
  <id>$APP_ID</id>
  <metadata_license>CC0-1.0</metadata_license>
  <project_license>LicenseRef-proprietary</project_license>
  <name>VizArchitect</name>
  <summary>$SUMMARY</summary>
  <developer id="$DEVELOPER_ID">
    <name>$DEVELOPER_NAME</name>
  </developer>
  <description>
$(metainfo_description_paragraphs)
  </description>
  <url type="homepage">$HOMEPAGE_URL</url>
  <icon type="stock">$PACKAGE_NAME</icon>
  <categories>
    <category>$APP_CATEGORY</category>
  </categories>
  <launchable type="desktop-id">$PACKAGE_NAME.desktop</launchable>
  <provides>
    <mediatype>$SYSTEM_MIME_TYPE</mediatype>
    <mediatype>$PLAN_MIME_TYPE</mediatype>
  </provides>
  <content_rating type="oars-1.1"/>
  <releases>
    <release version="$DEB_VERSION" date="$releaseDate"/>
  </releases>
</component>
EOF
}

# The .NET SDK is only suggested, so apt never installs it: the apps start
# without it (the runtime is bundled), it's needed only to read projects, and
# many developers install .NET outside apt.
write_control_file() {
  cat > "$STAGING_DIR/DEBIAN/control" <<EOF
Package: $PACKAGE_NAME
Version: $DEB_VERSION
Section: devel
Priority: optional
Architecture: amd64
Maintainer: $DEVELOPER_NAME <appdev@oaisd.org>
Homepage: $HOMEPAGE_URL
Depends: libc6, libgcc-s1, libstdc++6, libfontconfig1, libx11-6, libice6, libsm6,
 libxcursor1, libxi6, libxrandr2, libicu74 | libicu78 | libicu76 | libicu72 | libicu70
Recommends: libgl1
Suggests: dotnet-sdk-10.0 | dotnet-sdk-9.0 | dotnet-sdk-8.0
Description: $SUMMARY
$(control_long_description)
EOF
}

# Installed files must not be group-writable, whatever the builder's umask is.
# Directories and executables become 755, everything else 644.
normalize_permissions() {
  chmod -R u=rwX,go=rX "$STAGING_DIR"
}

build_binaries
reset_staging_dir
stage_binaries
stage_icon
stage_man_page
write_desktop_entry
write_mime_types
write_metainfo_file
write_control_file
normalize_permissions
dpkg-deb --build --root-owner-group "$STAGING_DIR" "$DEB_FILE"
