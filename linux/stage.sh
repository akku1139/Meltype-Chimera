#!/bin/bash
# SPDX-License-Identifier: GPL-3.0-or-later
# Copyright (C) 2026 Meltype Contributors
#
# linux/build.sh で組み立てたもの (または Meltype-<版>-linux.zip を展開したフォルダー) を、パッケージの中身として <出力先> の下に並べる。
# Linux 版の配置はここにだけ書く。build-deb.sh・build-rpm.sh と、ディストリビューションのパッケージ (PKGBUILD など) はこれを呼ぶ。
# 例外は Nix の fcitx5 のアドオン (nix/fcitx5-meltype) で、fcitx5 のアドオンの決まりの場所に linux/fcitx5/CMakeLists.txt の install() で置く。
# パッケージ管理の外にファイルを置くインストーラーは廃止したので、利用者に直接実行させない。
# <出力先> が / なのは、Nix のように --prefix がパッケージ自身の場所のときだけ。
#   linux/stage.sh [--prefix <dir>] [--meltype-dir <dir>] [--fcitx5-addondir <dir>] <組み立てたフォルダー> <出力先>
#   例: linux/stage.sh --fcitx5-addondir /usr/lib/fcitx5 Meltype-linux "$pkgdir"
# --prefix (既定 /usr) の下に IBus の component・設定画面の .desktop・bin/meltype-chimera-settings を、
# --meltype-dir (既定 /opt/meltype-chimera) に本体・Mozc・Zenzai・IBus のエンジン・設定アプリを置く。どちらも実行時のパス。
# fcitx5 のアドオンは、組み立てたフォルダーに fcitx5/meltype-chimera.so があるときだけ --fcitx5-addondir に置く。
# アドオンは入れる先の fcitx5 に対してビルドしたものに差し替えておく (zip のものは Ubuntu 24.04 の fcitx5 向け):
#   cmake -S linux/fcitx5 -B build/fcitx5 -DMELTYPE_DIR=<--meltype-dir> -DCMAKE_BUILD_TYPE=Release && cmake --build build/fcitx5
#   cp build/fcitx5/meltype-chimera.so <組み立てたフォルダー>/fcitx5/meltype-chimera.so
# --fcitx5-addondir の既定は pkg-config の Fcitx5Core の libdir の下の fcitx5。
set -euo pipefail

usage="使い方: linux/stage.sh [--prefix <dir>] [--meltype-dir <dir>] [--fcitx5-addondir <dir>] <組み立てたフォルダー> <出力先>"
prefix=/usr
meltype_dir=/opt/meltype-chimera
addondir=
while [[ $# -gt 2 ]]; do
    case "$1" in
        --prefix) prefix="$2" ;;
        --meltype-dir) meltype_dir="$2" ;;
        --fcitx5-addondir) addondir="$2" ;;
        *) echo "$usage" >&2; exit 1 ;;
    esac
    shift 2
done
if [[ $# -ne 2 ]]; then
    echo "$usage" >&2
    exit 1
fi
src="$1"
destdir="$2"

for f in libMeltypeNative.so ibus-engine-meltype-chimera meltype-chimera-settings libSkiaSharp.so libHarfBuzzSharp.so ibus-setup-meltype-chimera.desktop meltype-chimera.xml icon.png LICENSE THIRD-PARTY-NOTICES.md mozc/mozc_server mozc/mozc.data mozc/MOZC-UT-NOTICE.txt zenzai/llama-server; do
    if [[ ! -e "$src/$f" ]]; then
        echo "必要なファイルがありません: $src/$f (先に linux/build.sh を実行してください)" >&2
        exit 1
    fi
done
if [[ -f "$src/fcitx5/meltype-chimera.so" && -z "$addondir" ]]; then
    if ! libdir="$(pkg-config --variable=libdir Fcitx5Core 2> /dev/null)"; then
        echo "fcitx5 のアドオンの置き場所が分かりません。--fcitx5-addondir を指定してください" >&2
        exit 1
    fi
    addondir="$libdir/fcitx5"
fi

root="$destdir$meltype_dir"
install -d -m 755 "$root" "$destdir$prefix/share/ibus/component" "$destdir$prefix/share/applications" "$destdir$prefix/bin"
install -m 644 "$src/libMeltypeNative.so" "$src/libSkiaSharp.so" "$src/libHarfBuzzSharp.so" "$src/icon.png" "$src/LICENSE" "$src/THIRD-PARTY-NOTICES.md" "$root/"
install -m 755 "$src/ibus-engine-meltype-chimera" "$src/meltype-chimera-settings" "$root/"
# -L: Nix は組み立てたフォルダーを読み取り専用のファイルへのシンボリックリンクで渡す。実体をコピーし、下の chmod をコピーにかける
cp -RL "$src/mozc" "$src/zenzai" "$root/"
find "$root/mozc" "$root/zenzai" -type d -exec chmod 755 {} +
find "$root/zenzai" -type f -exec chmod 644 {} +
chmod 755 "$root/mozc/mozc_server" "$root/zenzai/llama-server"
sed "s|@DIR@|$meltype_dir|g" "$src/meltype-chimera.xml" > "$destdir$prefix/share/ibus/component/meltype-chimera.xml"
sed "s|@DIR@|$meltype_dir|g" "$src/ibus-setup-meltype-chimera.desktop" > "$destdir$prefix/share/applications/ibus-setup-meltype-chimera.desktop"
chmod 644 "$destdir$prefix/share/ibus/component/meltype-chimera.xml" "$destdir$prefix/share/applications/ibus-setup-meltype-chimera.desktop"
ln -sfn "$meltype_dir/meltype-chimera-settings" "$destdir$prefix/bin/meltype-chimera-settings"

if [[ -f "$src/fcitx5/meltype-chimera.so" ]]; then
    install -d -m 755 "$destdir$addondir" "$destdir$prefix/share/fcitx5/addon" "$destdir$prefix/share/fcitx5/inputmethod"
    install -m 644 "$src/fcitx5/meltype-chimera.so" "$destdir$addondir/meltype-chimera.so"
    install -m 644 "$src/fcitx5/meltype-chimera-addon.conf" "$destdir$prefix/share/fcitx5/addon/meltype-chimera.conf"
    sed "s|@DIR@|$meltype_dir|g" "$src/fcitx5/meltype-chimera.conf" > "$destdir$prefix/share/fcitx5/inputmethod/meltype-chimera.conf"
    chmod 644 "$destdir$prefix/share/fcitx5/inputmethod/meltype-chimera.conf"
else
    echo "fcitx5 のアドオン ($src/fcitx5/meltype-chimera.so) が無いので、IBus の分だけ置きます。"
fi
