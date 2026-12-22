#!/bin/bash
# SPDX-License-Identifier: GPL-3.0-or-later
# Copyright (C) 2026 Meltype Contributors
#
# Linux のフロント (linux/・tui/) が同梱する本体を、指定したフォルダーに組み立てる。
# 置くもの: libMeltypeNative.so (C#, NativeAOT)、mozc/ (Mozc の mozc_server と、Meltype の語と Mozc-UT の辞書を足した Mozc のデータ mozc.data)、LICENSE・THIRD-PARTY-NOTICES.md
#   native/build-core-linux.sh <出力先> <作業用のフォルダー>
# 先に Mozc (mozc_server) を native/mozc/build-mozc.sh で (native/mozc/bin/linux/) ビルドしておく。
# 必要なもの: .NET 11 SDK、clang (NativeAOT のリンクに使う)、zlib (zlib1g-dev)
# 配布物と同じく glibc 2.34 (RHEL 9 系) で動くようにするには、環境変数 MELTYPE_SYSROOT に sysroot を設定し、lld も入れる (src/Directory.Build.props)。
# 設定しなければ、ビルドするマシンの glibc に対してリンクする
set -euo pipefail
out="$1"
work="$2"
root="$(cd "$(dirname "$0")/.." && pwd)"
mozc="$root/native/mozc/bin/linux"
version="$(dotnet msbuild "$root/src/Meltype.Core/Meltype.Core.csproj" -nologo -getProperty:Version)"
if [[ ! "$version" =~ ^[0-9]+\.[0-9]+\.[0-9]+(-[A-Za-z0-9.-]+)?$ ]]; then
    echo "版番号が不正です: $version" >&2
    exit 1
fi
if [[ "${GITHUB_REF:-}" == refs/tags/v* && "${GITHUB_REF#refs/tags/v}" != "$version" ]]; then
    echo "タグの版と本体の版が一致しません: $GITHUB_REF / $version" >&2
    exit 1
fi

case "$(uname -m)" in
    x86_64) rid=linux-x64 ;;
    aarch64) rid=linux-arm64 ;;
    *) echo "対応していない CPU です: $(uname -m)" >&2; exit 1 ;;
esac
if [[ ! -x "$mozc/mozc_server" || ! -f "$mozc/mozc.data" ]]; then
    echo "Mozc (mozc_server と mozc.data) がありません。先に native/mozc/build-mozc.sh を実行してください。" >&2
    exit 1
fi

mkdir -p "$out/mozc"

echo "== 本体 (C#, NativeAOT) をビルド"
dotnet publish "$root/src/Meltype.Core.CApi/Meltype.Core.CApi.csproj" -c Release -r "$rid" \
    -p:PublishAot=true -p:NativeLib=Shared -p:StripSymbols=true -p:TreatWarningsAsErrors=true -o "$work/native"
cp "$work/native/libMeltypeNative.so" "$out/libMeltypeNative.so"
cp "$root/LICENSE" "$root/THIRD-PARTY-NOTICES.md" "$out/"

echo "== Mozc"
cp "$mozc/mozc_server" "$mozc/mozc.data" "$mozc/MOZC-LICENSE.txt" "$mozc/MOZC-CREDITS.html" "$mozc/MOZC-UT-NOTICE.txt" "$out/mozc/"
chmod +x "$out/mozc/mozc_server"

