#!/usr/bin/env python3
# SPDX-License-Identifier: GPL-3.0-or-later
# Copyright (C) 2026 Meltype Contributors
#
# fcitx5 の入力モードのアイコン (かな「あ」と英数「A」) を作り直す。
# ロゴ (docs/images/logo.png) の あ (ピンク) / A (青) の角丸バッジと同じ配色で、設定アプリと同じフォント
# (src/Meltype.Settings/Fonts/ZenMaruGothic-Bold.ttf、SIL OFL 1.1) の字形を SVG の図形 (パス) にして埋め込む
# (見る人のフォントに左右されない)。scalable の SVG と、hicolor の各サイズ (16〜256) の PNG を作る。
#   uv run --with fonttools python3 linux/make-icons.py
#   (fonttools と rsvg-convert が要る。ほかの画像のスクリプト (docs/images/make-headings.py) と同じく pip install fonttools でもよい)
# 作るもの (linux/icons/hicolor/…): scalable/apps/meltype-chimera-{kana,latin}.svg と <N>x<N>/apps/ の .png。
# 小さいサイズで字が読めるように、枠線や影は付けない (16px では字の線と融合して読めなくなる)。字形はタイルの 72 %。
import os
import subprocess
import sys
import tempfile

from fontTools.pens.boundsPen import BoundsPen
from fontTools.pens.svgPathPen import SVGPathPen
from fontTools.pens.transformPen import TransformPen
from fontTools.ttLib import TTFont

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
FONT = os.path.join(ROOT, "src/Meltype.Settings/Fonts/ZenMaruGothic-Bold.ttf")
OUT = os.path.join(ROOT, "linux/icons/hicolor")
SIZES = (16, 22, 24, 32, 48, 64, 128, 256)
VIEW = 128
# ロゴと見出しの画像 (docs/images/make-headings.py の THEMES) と同じ配色
MODES = {
    "kana": ("あ", "#ff6f9f", "#ffa6c6"),
    "latin": ("A", "#3aaee8", "#7fd0f5"),
}
GLYPH_HEIGHT = 0.72  # タイルに対する字形の高さ (残りは余白)

font = TTFont(FONT)
glyphs = font.getGlyphSet()
cmap = font.getBestCmap()

def path_and_transform(character):
    name = cmap.get(ord(character))
    if name is None:
        sys.exit(f"フォントに {character} がありません: {FONT}")
    bounds = BoundsPen(glyphs)
    glyphs[name].draw(bounds)
    xmin, ymin, xmax, ymax = bounds.bounds
    scale = VIEW * GLYPH_HEIGHT / (ymax - ymin)
    tx = VIEW / 2 - scale * (xmin + xmax) / 2
    ty = VIEW / 2 + scale * (ymin + ymax) / 2
    pen = SVGPathPen(glyphs)
    glyphs[name].draw(TransformPen(pen, (scale, 0, 0, -scale, tx, ty)))
    return pen.getCommands()

def make_svg(character, top, bottom):
    d = path_and_transform(character)
    inset = VIEW * 0.02
    radius = VIEW * 0.20
    w = VIEW - 2 * inset
    return f'''<svg xmlns="http://www.w3.org/2000/svg" width="{VIEW}" height="{VIEW}" viewBox="0 0 {VIEW} {VIEW}">
  <!-- linux/make-icons.py が作る (手で編集しない)。字形は Zen Maru Gothic Bold (SIL OFL 1.1)、ロゴと同じ配色 -->
  <defs>
    <linearGradient id="tile" x1="0" y1="0" x2="0" y2="1">
      <stop offset="0" stop-color="{top}"/>
      <stop offset="1" stop-color="{bottom}"/>
    </linearGradient>
  </defs>
  <rect x="{inset:.2f}" y="{inset:.2f}" width="{w:.2f}" height="{w:.2f}" rx="{radius:.2f}" fill="url(#tile)"/>
  <path d="{d}" fill="#ffffff"/>
</svg>
'''

def main():
    for mode, (character, top, bottom) in MODES.items():
        svg = make_svg(character, top, bottom)
        dirs = [os.path.join(OUT, "scalable", "apps")] + [os.path.join(OUT, f"{size}x{size}", "apps") for size in SIZES]
        for directory in dirs:
            os.makedirs(directory, exist_ok=True)
        svg_path = os.path.join(OUT, "scalable", "apps", f"meltype-chimera-{mode}.svg")
        with open(svg_path, "w", encoding="utf-8") as f:
            f.write(svg)
        for size in SIZES:
            png = os.path.join(OUT, f"{size}x{size}", "apps", f"meltype-chimera-{mode}.png")
            subprocess.run(["rsvg-convert", "-w", str(size), "-h", str(size), "-o", png, svg_path], check=True)
        print(f"作りました: {mode} ({character})")

if __name__ == "__main__":
    main()
