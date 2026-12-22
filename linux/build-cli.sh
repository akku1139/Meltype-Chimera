#!/usr/bin/env bash
# SPDX-License-Identifier: GPL-3.0-or-later
# Copyright (C) 2026 Meltype Contributors
#
# WSL / Linux (Ubuntu・Debian・Fedora) の CLI から Meltype をビルドするための入口。
#   linux/build-cli.sh --setup --test --package
#   linux/build-cli.sh --install
# From any directory in Ubuntu/WSL:
#   bash "$HOME/Meltype/linux/build-cli.sh" --setup --all
# Subsequent builds:
#   bash "$HOME/Meltype/linux/build-cli.sh" --build
set -euo pipefail

here="$(cd "$(dirname "$0")" && pwd)"
root="$(dirname "$here")"
export PATH="$HOME/.dotnet:$HOME/.local/bin:$PATH"

setup=0
test_core=0
build_mozc=0
package=0
install=0
all=1
mozc_source="${HOME}/mozc"
bazel_cache=""

usage() {
    cat <<'EOF'
Usage: linux/build-cli.sh [options]

Options:
  --setup                 Install build dependencies with apt (Ubuntu, Debian, WSL) or dnf (Fedora).
  --test                  Run Meltype.Core.Tests.
  --mozc                  Build the Linux mozc_server.
  --build                 Build mozc_server and the Linux package.
  --package               Build linux/build/Meltype-linux.
  --install               Build a .pkg.tar.zst (pacman) from linux/build/Meltype-linux and install it.
  --all                   Run --test --mozc --package. This is the default.
  --mozc-source DIR       Mozc checkout directory. Default: ~/mozc.
  --bazel-cache DIR       Optional Bazel disk cache directory.
  -h, --help              Show this help.

Examples:
  linux/build-cli.sh --setup --all
  linux/build-cli.sh --package
  linux/build-cli.sh --install
EOF
}

need() {
    command -v "$1" >/dev/null 2>&1 || {
        echo "Missing command: $1" >&2
        echo "Run linux/build-cli.sh --setup, or install the dependency manually." >&2
        exit 1
    }
}

while [[ $# -gt 0 ]]; do
    case "$1" in
        --setup) setup=1; all=0 ;;
        --test) test_core=1; all=0 ;;
        --mozc) build_mozc=1; all=0 ;;
        --build) build_mozc=1; package=1; all=0 ;;
        --package) package=1; all=0 ;;
        --install) install=1; all=0 ;;
        --all) all=1 ;;
        --mozc-source)
            [[ $# -ge 2 ]] || { echo "--mozc-source needs a directory" >&2; exit 1; }
            mozc_source="$2"
            shift
            ;;
        --bazel-cache)
            [[ $# -ge 2 ]] || { echo "--bazel-cache needs a directory" >&2; exit 1; }
            bazel_cache="$2"
            shift
            ;;
        -h|--help) usage; exit 0 ;;
        *) echo "Unknown option: $1" >&2; usage; exit 1 ;;
    esac
    shift
done

if [[ $all -eq 1 ]]; then
    test_core=1
    build_mozc=1
    package=1
fi

if [[ "$(uname -s)" != Linux ]]; then
    echo "Run this script inside Linux/WSL. For macOS use mac/build-cli.sh." >&2
    exit 1
fi

# --setup と --install は、パッケージの形式 (Ubuntu・Debian は apt と .deb、Fedora は dnf と .rpm) を合わせる
if command -v pacman >/dev/null 2>&1; then
    distro=pacman
else
    distro=""
fi
if [[ ( $setup -eq 1 || $install -eq 1 ) && -z "$distro" ]]; then
    echo "--setup and --install support pacman-based (Arch Linux) distros." >&2
    exit 1
fi

if [[ $setup -eq 1 ]]; then
    case "$distro" in
        pacman)
            sudo pacman -Syu --noconfirm --needed \
                base-devel cmake clang lld curl git ibus python python-gobject zlib \
                pkgconf fcitx5
            ;;
    esac
    if ! command -v dotnet >/dev/null 2>&1; then
        # /tmp の固定名は別ユーザーに差し替えられるので、自分専用の一時ディレクトリに置く。
        dotnet_tmp="$(mktemp -d)"
        trap 'rm -rf "$dotnet_tmp"' EXIT
        curl -fsSL https://dot.net/v1/dotnet-install.sh -o "$dotnet_tmp/dotnet-install.sh"
        bash "$dotnet_tmp/dotnet-install.sh" --channel 11.0 --install-dir "$HOME/.dotnet"
        rm -rf "$dotnet_tmp"
        trap - EXIT
        echo 'Add this to your shell profile if dotnet is still not found:'
        echo '  export PATH="$HOME/.dotnet:$PATH"'
        export PATH="$HOME/.dotnet:$PATH"
    fi
    if ! command -v bazel >/dev/null 2>&1; then
        # CI の .github/actions/linux-mozc と同じ Bazelisk の版・SHA-256 を使う。
        case "$(uname -m)" in
            x86_64)
                bazelisk_arch=amd64
                bazelisk_sha256=5a408715e932c0250d28bd84555f12edbf70117de42f9181691c736eacc4a992
                ;;
            aarch64|arm64)
                bazelisk_arch=arm64
                bazelisk_sha256=e20e8b0f4f240091b7a55bf17b9398bd4f40ee70ae0208dff95dd4c445fb4010
                ;;
            *) echo "Unsupported CPU for automatic Bazelisk install: $(uname -m)" >&2; exit 1 ;;
        esac
        mkdir -p "$HOME/.local/bin"
        (
            bazelisk_tmp="$(mktemp -d "$HOME/.local/bin/.bazelisk.XXXXXX")"
            trap 'rm -rf "$bazelisk_tmp"' EXIT
            cd "$bazelisk_tmp"
            curl -fsSL "https://github.com/bazelbuild/bazelisk/releases/download/v1.29.0/bazelisk-linux-${bazelisk_arch}" -o bazel
            printf '%s  bazel\n' "$bazelisk_sha256" | sha256sum -c -
            chmod +x bazel
            mv -T bazel "$HOME/.local/bin/bazel"
        )
        export PATH="$HOME/.local/bin:$PATH"
        echo 'Add this to your shell profile if bazel is still not found:'
        echo '  export PATH="$HOME/.local/bin:$PATH"'
    fi
fi

if [[ $test_core -eq 1 ]]; then
    need dotnet
    # dotnet test は、カレントディレクトリから探す global.json でテストの実行方法 (Microsoft.Testing.Platform) を決める
    (cd "$root" && dotnet test --project src/Meltype.Core.Tests)
fi

if [[ $build_mozc -eq 1 ]]; then
    need git
    need clang
    need bazel
    if [[ -n "$bazel_cache" ]]; then
        bash "$root/native/mozc/build-mozc.sh" "$mozc_source" "$bazel_cache"
    else
        bash "$root/native/mozc/build-mozc.sh" "$mozc_source"
    fi
fi

if [[ $package -eq 1 ]]; then
    need dotnet
    need clang
    bash "$root/linux/build.sh"
fi

if [[ $install -eq 1 ]]; then
    if [[ ! -f "$root/linux/build/Meltype-linux/libMeltypeNative.so" ]]; then
        echo "Build output is missing. Run linux/build-cli.sh --package first." >&2
        exit 1
    fi
    # 同じ版のまま入れ直しても更新として入るように、+dev.<日時> を付ける (同じ版のリリース版よりも新しい扱いになる)
    version="$(sed -n 's|.*<version>\(.*\)</version>.*|\1|p' "$root/linux/build/Meltype-linux/meltype-chimera.xml" | head -n 1)+dev.$(date +%Y%m%d%H%M%S)"
    case "$distro" in
        pacman)
            rm -f "$root"/linux/build/pacman/meltype-chimera-*.pkg.tar.zst
            bash "$root/linux/build-pacman.sh" "$version" "$root/linux/build/Meltype-linux" "$root/linux/build/pacman"
            sudo pacman -U --noconfirm "$root"/linux/build/pacman/meltype-chimera-*.pkg.tar.zst
            ;;
    esac
fi
