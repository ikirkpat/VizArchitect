#!/bin/bash

# ====================================
# Builds the VizArchitect macOS installer (.pkg) for Apple Silicon, on Linux.
# Run from the repo root.
#
# Needs xar and bomutils' mkbom, which write the .pkg's archive and file list:
#   sudo apt install xar
#   bomutils: build and install from https://github.com/hogliux/bomutils
#
# Example usage
#   ./builders/build-osx-arm64.sh 1.0.0-alpha1
#
# The version is SemVer, as in git tags. The apps report it as-is. macOS's
# bundle and package versions take only numbers, so they get the release part
# (1.0.0-alpha1 becomes 1.0.0).
#
# The .pkg holds two packages, so each can own the folder it installs into:
#   - the desktop app, as /Applications/VizArchitect.app, which also makes it
#     the opener of .vas and .vap files
#   - the CLI in /usr/local/lib/vizarchitect/cli, linked as
#     /usr/local/bin/vizarchitect (on every Mac's PATH), with its man page
#
# The apps are signed ad hoc by the .NET SDK, not with an Apple Developer ID,
# so macOS asks the user to allow the installer in System Settings first.
#
# Output
#   bld/vizarchitect-{version}-osx-arm64.pkg
# ====================================

set -euo pipefail

VERSION="${1:-0.0.0-dev}"
NUMERIC_VERSION="${VERSION%%-*}"

PACKAGE_NAME=vizarchitect
PRODUCT_NAME=VizArchitect
OUTPUT_DIR=bld
RUNTIME=osx-arm64
BINARY_SOURCE=$OUTPUT_DIR/$RUNTIME
PUBLISH_SCRIPT=builders/assets/build-binaries.sh
STAGING_DIR=$BINARY_SOURCE/pkg
PKG_FILE=$OUTPUT_DIR/$PACKAGE_NAME-$VERSION-$RUNTIME.pkg

APP_ID=org.michdev.$PACKAGE_NAME
APP_CATEGORY=public.app-category.developer-tools
MINIMUM_MACOS_VERSION=14.0
HOST_ARCHITECTURE=arm64

# The desktop app's package.
APP_PACKAGE=app.pkg
APP_PACKAGE_ID=$APP_ID.app
APP_INSTALL_LOCATION=/Applications
APP_BUNDLE=$PRODUCT_NAME.app
APP_ROOT=$STAGING_DIR/app-root
APP_CONTENTS=$APP_ROOT/$APP_BUNDLE/Contents
DESKTOP_EXECUTABLE=VizArchitect.App.Desktop

# The CLI's package. Its paths are inside its install location.
CLI_PACKAGE=cli.pkg
CLI_PACKAGE_ID=$APP_ID.cli
CLI_INSTALL_LOCATION=/usr/local
CLI_ROOT=$STAGING_DIR/cli-root
CLI_COMMAND=$PACKAGE_NAME
CLI_LIB_DIR=lib/$PACKAGE_NAME
CLI_DIR=$CLI_LIB_DIR/cli
CLI_LINK=bin/$CLI_COMMAND
MAN_PAGE_SOURCE=docs/cli/$CLI_COMMAND.1
MAN_PAGE_DIR=share/man/man1

# Made by builders/assets/make-icon.py, with the Linux and Windows icons. The
# bundle names icons without their extension.
ICON_NAME=$PACKAGE_NAME
ICON_SOURCE=builders/assets/$ICON_NAME.icns

# File types the desktop app opens. macOS knows a file type by its type ID and
# finds the extension through it. Both types are JSON underneath.
SYSTEM_TYPE_ID=$APP_ID.system
SYSTEM_TYPE_NAME="$PRODUCT_NAME system"
SYSTEM_FILE_EXTENSION=vas
PLAN_TYPE_ID=$APP_ID.plan
PLAN_TYPE_NAME="$PRODUCT_NAME plan"
PLAN_FILE_EXTENSION=vap

# Each package's files are owned by root. The app package's top folder is
# /Applications, which macOS gives to the admin group with group write.
ROOT_USER_ID=0
WHEEL_GROUP_ID=0
ADMIN_GROUP_ID=80

REQUIRED_TOOLS=(xar mkbom cpio)

check_tools_installed() {
  local missingTools=()

  for tool in "${REQUIRED_TOOLS[@]}"; do
    if ! command -v "$tool" > /dev/null; then
      missingTools+=("$tool")
    fi
  done

  if [ ${#missingTools[@]} -eq 0 ]; then
    return
  fi

  echo "Missing tools: ${missingTools[*]}" >&2
  echo "xar: sudo apt install xar. mkbom: build bomutils from https://github.com/hogliux/bomutils" >&2
  exit 1
}

build_binaries() {
  "./$PUBLISH_SCRIPT" "$RUNTIME" clean
  "./$PUBLISH_SCRIPT" "$RUNTIME" desktop "$VERSION"
  "./$PUBLISH_SCRIPT" "$RUNTIME" cli "$VERSION"
}

reset_staging_dir() {
  rm -rf "$STAGING_DIR"
  mkdir -p "$APP_CONTENTS/MacOS" "$APP_CONTENTS/Resources"
  mkdir -p "$CLI_ROOT/$CLI_LIB_DIR" "$CLI_ROOT/bin" "$CLI_ROOT/$MAN_PAGE_DIR"
  mkdir -p "$STAGING_DIR/flat/$APP_PACKAGE" "$STAGING_DIR/flat/$CLI_PACKAGE"
}

# The whole publish folder goes beside the executable, since the app starts
# Roslyn's build host and the TypeScript reader from its own folder.
stage_app_bundle() {
  cp -r "$BINARY_SOURCE/desktop/." "$APP_CONTENTS/MacOS"
  find "$APP_CONTENTS/MacOS" \( -name '*.pdb' -o -name '*.xml' \) -delete
  cp "$ICON_SOURCE" "$APP_CONTENTS/Resources/"
  write_info_plist
}

stage_cli() {
  cp -r "$BINARY_SOURCE/cli" "$CLI_ROOT/$CLI_DIR"
  find "$CLI_ROOT/$CLI_DIR" \( -name '*.pdb' -o -name '*.xml' \) -delete
  ln -s "$CLI_INSTALL_LOCATION/$CLI_DIR/$CLI_COMMAND" "$CLI_ROOT/$CLI_LINK"
  cp "$MAN_PAGE_SOURCE" "$CLI_ROOT/$MAN_PAGE_DIR/"
}

# Prints the bundle's entry for a file type the app opens. "Owner" makes it the
# default app for the type.
document_type() {
  local typeId="$1"
  local typeName="$2"

  cat <<EOF
    <dict>
      <key>CFBundleTypeName</key>
      <string>$typeName</string>
      <key>CFBundleTypeRole</key>
      <string>Editor</string>
      <key>LSHandlerRank</key>
      <string>Owner</string>
      <key>LSItemContentTypes</key>
      <array>
        <string>$typeId</string>
      </array>
    </dict>
EOF
}

# Prints the declaration of a file type the app defines: its ID, extension and
# icon.
exported_type() {
  local typeId="$1"
  local typeName="$2"
  local extension="$3"

  cat <<EOF
    <dict>
      <key>UTTypeIdentifier</key>
      <string>$typeId</string>
      <key>UTTypeDescription</key>
      <string>$typeName</string>
      <key>UTTypeConformsTo</key>
      <array>
        <string>public.json</string>
      </array>
      <key>UTTypeIconFile</key>
      <string>$ICON_NAME</string>
      <key>UTTypeTagSpecification</key>
      <dict>
        <key>public.filename-extension</key>
        <array>
          <string>$extension</string>
        </array>
      </dict>
    </dict>
EOF
}

write_info_plist() {
  cat > "$APP_CONTENTS/Info.plist" <<EOF
<?xml version="1.0" encoding="UTF-8"?>
<!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
<plist version="1.0">
<dict>
  <key>CFBundleIdentifier</key>
  <string>$APP_ID</string>
  <key>CFBundleName</key>
  <string>$PRODUCT_NAME</string>
  <key>CFBundleDisplayName</key>
  <string>$PRODUCT_NAME</string>
  <key>CFBundleExecutable</key>
  <string>$DESKTOP_EXECUTABLE</string>
  <key>CFBundleIconFile</key>
  <string>$ICON_NAME</string>
  <key>CFBundlePackageType</key>
  <string>APPL</string>
  <key>CFBundleInfoDictionaryVersion</key>
  <string>6.0</string>
  <key>CFBundleShortVersionString</key>
  <string>$NUMERIC_VERSION</string>
  <key>CFBundleVersion</key>
  <string>$NUMERIC_VERSION</string>
  <key>LSMinimumSystemVersion</key>
  <string>$MINIMUM_MACOS_VERSION</string>
  <key>LSApplicationCategoryType</key>
  <string>$APP_CATEGORY</string>
  <key>NSHighResolutionCapable</key>
  <true/>
  <key>CFBundleDocumentTypes</key>
  <array>
$(document_type "$SYSTEM_TYPE_ID" "$SYSTEM_TYPE_NAME")
$(document_type "$PLAN_TYPE_ID" "$PLAN_TYPE_NAME")
  </array>
  <key>UTExportedTypeDeclarations</key>
  <array>
$(exported_type "$SYSTEM_TYPE_ID" "$SYSTEM_TYPE_NAME" "$SYSTEM_FILE_EXTENSION")
$(exported_type "$PLAN_TYPE_ID" "$PLAN_TYPE_NAME" "$PLAN_FILE_EXTENSION")
  </array>
</dict>
</plist>
EOF
}

# The installer only adds and replaces files, so each package first removes
# the folder of the version installed before, or files that version shipped
# and this one doesn't would stay behind.
write_preinstall_script() {
  local scriptsDir="$1"
  local previousInstall="$2"

  mkdir -p "$scriptsDir"
  cat > "$scriptsDir/preinstall" <<EOF
#!/bin/sh
rm -rf "$previousInstall"
exit 0
EOF
  chmod 755 "$scriptsDir/preinstall"
}

# Installed files must not be group- or world-writable, whatever the builder's
# umask is. The app package's top folder stands for /Applications, so it keeps
# that folder's group write.
normalize_permissions() {
  chmod -R u=rwX,go=rX "$APP_ROOT" "$CLI_ROOT"
  chmod 775 "$APP_ROOT"
}

# Prints a cpio archive, in the old portable format the installer reads, of
# every file under a folder, all owned by one user and group.
cpio_archive_of() {
  local rootDir="$1"
  local groupId="$2"

  (cd "$rootDir" && find . | cpio -o --quiet --format odc --owner "$ROOT_USER_ID:$groupId")
}

# Writes one package: its files (Payload), their list (Bom), its preinstall
# script (Scripts) and its description (PackageInfo).
write_component_package() {
  local packageDir="$1"
  local rootDir="$2"
  local packageId="$3"
  local installLocation="$4"
  local groupId="$5"
  local scriptsDir="$6"

  local fileCount
  local installKBytes
  fileCount=$(find "$rootDir" | wc -l)
  installKBytes=$(du -sk "$rootDir" | cut -f1)

  cpio_archive_of "$rootDir" "$groupId" | gzip -9n > "$packageDir/Payload"
  cpio_archive_of "$scriptsDir" "$WHEEL_GROUP_ID" | gzip -9n > "$packageDir/Scripts"
  mkbom -u "$ROOT_USER_ID" -g "$groupId" "$rootDir" "$packageDir/Bom"

  cat > "$packageDir/PackageInfo" <<EOF
<?xml version="1.0" encoding="utf-8"?>
<pkg-info format-version="2" identifier="$packageId" version="$NUMERIC_VERSION" install-location="$installLocation" auth="root">
  <payload numberOfFiles="$fileCount" installKBytes="$installKBytes"/>
  <scripts>
    <preinstall file="./preinstall"/>
  </scripts>
</pkg-info>
EOF
}

build_component_packages() {
  local appScripts=$STAGING_DIR/app-scripts
  local cliScripts=$STAGING_DIR/cli-scripts

  write_preinstall_script "$appScripts" "$APP_INSTALL_LOCATION/$APP_BUNDLE"
  write_preinstall_script "$cliScripts" "$CLI_INSTALL_LOCATION/$CLI_LIB_DIR"

  write_component_package \
    "$STAGING_DIR/flat/$APP_PACKAGE" \
    "$APP_ROOT" \
    "$APP_PACKAGE_ID" \
    "$APP_INSTALL_LOCATION" \
    "$ADMIN_GROUP_ID" \
    "$appScripts"

  write_component_package \
    "$STAGING_DIR/flat/$CLI_PACKAGE" \
    "$CLI_ROOT" \
    "$CLI_PACKAGE_ID" \
    "$CLI_INSTALL_LOCATION" \
    "$WHEEL_GROUP_ID" \
    "$cliScripts"
}

# Prints a package's entry in the Distribution file, with its size from its
# PackageInfo.
package_ref() {
  local packageId="$1"
  local packageFile="$2"
  local installKBytes
  installKBytes=$(grep -o 'installKBytes="[0-9]*"' "$STAGING_DIR/flat/$packageFile/PackageInfo" | grep -o '[0-9]*')

  echo "  <pkg-ref id=\"$packageId\" version=\"$NUMERIC_VERSION\" installKBytes=\"$installKBytes\">#$packageFile</pkg-ref>"
}

# The Distribution file is what the Installer app reads: the title, the Macs it
# installs on, and the packages it installs, with no choices for the user.
write_distribution() {
  cat > "$STAGING_DIR/flat/Distribution" <<EOF
<?xml version="1.0" encoding="utf-8"?>
<installer-gui-script minSpecVersion="2">
  <title>$PRODUCT_NAME $VERSION</title>
  <options customize="never" require-scripts="false" hostArchitectures="$HOST_ARCHITECTURE"/>
  <domains enable_localSystem="true"/>
  <volume-check>
    <allowed-os-versions>
      <os-version min="$MINIMUM_MACOS_VERSION"/>
    </allowed-os-versions>
  </volume-check>
  <choices-outline>
    <line choice="default">
      <line choice="$APP_PACKAGE_ID"/>
      <line choice="$CLI_PACKAGE_ID"/>
    </line>
  </choices-outline>
  <choice id="default"/>
  <choice id="$APP_PACKAGE_ID" visible="false">
    <pkg-ref id="$APP_PACKAGE_ID"/>
  </choice>
  <choice id="$CLI_PACKAGE_ID" visible="false">
    <pkg-ref id="$CLI_PACKAGE_ID"/>
  </choice>
$(package_ref "$APP_PACKAGE_ID" "$APP_PACKAGE")
$(package_ref "$CLI_PACKAGE_ID" "$CLI_PACKAGE")
</installer-gui-script>
EOF
}

# A .pkg is a xar archive of the Distribution file and the package folders.
# The installer expects its parts stored as they are, not compressed again.
archive_pkg() {
  local pkgPath
  pkgPath="$(pwd)/$PKG_FILE"

  rm -f "$pkgPath"
  (cd "$STAGING_DIR/flat" && xar --compression none -cf "$pkgPath" Distribution "$APP_PACKAGE" "$CLI_PACKAGE")
}

check_tools_installed
build_binaries
reset_staging_dir
stage_app_bundle
stage_cli
normalize_permissions
build_component_packages
write_distribution
archive_pkg
