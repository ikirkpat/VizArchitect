# Dependencies

What you need on a Linux (Debian/Ubuntu) machine to build and release VizArchitect.
`./builders/build-release.sh` checks for the packaging tools before it runs the tests.

## Release and Version Control

| Tool | Needed for | Install |
| :--- | :--- | :--- |
| Git | Committing, pushing and tagging each release. | `sudo apt install git` |
| GitHub CLI (`gh`) | Publishing the release and uploading its installers to GitHub. Run `gh auth login` once. | https://cli.github.com |

## Build and test

| Dependency | Needed for | Install |
| :--- | :--- | :--- |
| .NET 10 SDK | Building and testing the apps. | https://dotnet.microsoft.com/download |
| Node.js 18+ and npm | Building the TypeScript reader the TypeScript adapter ships with, and running it in the TypeScript tests. | https://nodejs.org (or nvm) |
| Python 3 and Pillow | Only to remake the app icons with `builders/assets/make-icon.py` after the logo changes. | `sudo apt install python3-pil` |

## Packaging

| Tool | Needed for | Install |
| :--- | :--- | :--- |
| `dpkg-deb` | Building the Linux `.deb` package. | Comes with `dpkg`. |
| `makensis` | Building the Windows `-setup.exe` installer. | `sudo apt install nsis` |
| `xar` | Wrapping the macOS `.pkg` installer. | Ubuntu 26.04+: `sudo apt install xar`. Older: build from source (see below). |
| `mkbom` | Writing the macOS installer's file list (its "bill of materials"). | Build from source (see below). |
| `cpio` | Packing the macOS installer's payload. | Usually already installed; `sudo apt install cpio` |
| `gcc` and `make` | Building `mkbom` (and, before Ubuntu 26.04, `xar`) from source. | `sudo apt install build-essential` |

### xar

Ubuntu 26.04 and later have a `xar` package. Older versions, such as 24.04, don't, so build it into `~/.local`. It needs `libxml2-dev` and `autoconf`.

```bash
sudo apt install libxml2-dev autoconf
git clone https://github.com/mackyle/xar && cd xar/xar
# xar's build looks for an OpenSSL function that OpenSSL 3 removed; check for its replacement.
sed -i 's/\[OpenSSL_add_all_ciphers\]/[OPENSSL_init_crypto]/' configure.ac
./autogen.sh --prefix=$HOME/.local && make && make install
```

### mkbom

Part of bomutils. Build it and copy the binary onto your `PATH`.

```bash
git clone https://github.com/hogliux/bomutils && make -C bomutils
cp bomutils/build/bin/mkbom ~/.local/bin/
```

`~/.local/bin` must be on your `PATH` for the release script to find `xar` and `mkbom`.
