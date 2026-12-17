// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 Meltype Contributors and Akari Tsuyukusa
//
// git が追跡しているソースファイルの、ライセンス・著作権の表記を確かめる (.github/workflows/lint.yml の license-header で使う)。
//   node tools/check-license-headers.ts
//   ファイルの先頭の 2 行が、そのファイルのコメントで書いた次の 2 行か
//     SPDX-License-Identifier: <GPL-3.0-or-later を OR で選択できる式>
//     Copyright (C) <年> <著作者>
// 違反があれば終了コード 1。
import { execFileSync } from "node:child_process";
import fs from "node:fs";
import path from "node:path";

/**
 * 先頭に表記を書くソースファイルの拡張子と、表記を書く行コメントの記号。辞書・文書・設定ファイル・画像は見ない。
 * Mozc から取ってきた .proto (Google の著作権) と、Mozc に組み込む .cc (SPDX の行が無く、どのライセンスにするか決めていない) は見ない。
 */
const Comments = new Map(
  Object.entries({
    cs: "//|/\\*",
    swift: "//|/\\*",
    kt: "//|/\\*",
    kts: "//|/\\*",
    cpp: "//|/\\*",
    c: "//|/\\*",
    h: "//|/\\*",
    hpp: "//|/\\*",
    m: "//|/\\*",
    mm: "//|/\\*",
    mjs: "//|/\\*",
    js: "//|/\\*",
    ts: "//|/\\*",
    rs: "//|/\\*",
    ps1: "#",
    psm1: "#",
    sh: "#",
    py: "#",
    nix: "#",
    lisp: ";",
    iss: ";",
  }),
);

/** 表記の前に置いてよい 1 行 (ほかのものより先に書く決まりの行): shebang と Package.swift の swift-tools-version */
const Preamble = /^(#!|\/\/ swift-tools-version:)/;

/** comment で始まる行の本文 (/* … *\/ の閉じは除く)。違えば null */
function commentBody(line: string, comment: string) {
  const match = new RegExp(`^(?:${comment})\\s*(.*?)\\s*(?:\\*/)?\\s*$`).exec(
    line,
  );
  return match ? match[1]! : null;
}

/** 式全体を囲む対応の取れた外側の括弧をすべて剥がす。括弧の対応が不正なら null */
function unwrapOuterParens(expr: string): string | null {
  let s = expr.trim();
  while (s.startsWith("(") && s.endsWith(")")) {
    let depth = 0;
    let enclosesAll = true;
    for (let i = 0; i < s.length - 1; i++) {
      if (s[i] === "(") depth++;
      else if (s[i] === ")") depth--;
      if (depth === 0) {
        enclosesAll = false;
        break;
      }
    }
    if (!enclosesAll) break;
    s = s.slice(1, -1).trim();
  }

  // 全体の括弧バランスを最終確認
  let balance = 0;
  for (const ch of s) {
    if (ch === "(") balance++;
    else if (ch === ")") balance--;
    if (balance < 0) return null;
  }
  return balance === 0 ? s : null;
}

/** ネスト深さ 0 の位置にある "OR" 演算子で式を分割する */
function splitTopLevelOr(expr: string): string[] {
  const choices: string[] = [];
  let depth = 0;
  let current = "";

  for (const token of expr.split(/(\s+|\(|\))/)) {
    if (!token) continue;
    if (token === "(") depth++;
    else if (token === ")") depth--;

    if (depth === 0 && token === "OR") {
      choices.push(current.trim());
      current = "";
    } else {
      current += token;
    }
  }
  choices.push(current.trim());
  return choices;
}

/** SPDX-License-Identifier の本文が GPL-3.0-or-later 単体、または OR で選択可能な式か */
function hasGpl3OrLaterChoice(spdxBody: string | null): boolean {
  if (!spdxBody?.startsWith("SPDX-License-Identifier:")) return false;

  const root = unwrapOuterParens(
    spdxBody.slice("SPDX-License-Identifier:".length),
  );
  if (!root) return false;

  return splitTopLevelOr(root).some((choice) => {
    const unwrapped = unwrapOuterParens(choice);
    return unwrapped !== null && /^GPL-3\.0-or-later$/i.test(unwrapped);
  });
}

function check(comment: string, text: string): string[] {
  // 先頭の BOM (.ps1) と、CRLF の \r は除く
  const lines = text
    .replace(/^﻿/, "")
    .split("\n")
    .map((l) => l.replace(/\r$/, ""));
  if (Preamble.test(lines[0] ?? "")) lines.shift();

  const problems: string[] = [];
  if (!hasGpl3OrLaterChoice(commentBody(lines[0] ?? "", comment))) {
    problems.push(
      "1 行目 (shebang の後) の `SPDX-License-Identifier:` が `GPL-3.0-or-later` 単体、または `OR` で選択可能な形式になっていません",
    );
  }

  const copyright = commentBody(lines[1] ?? "", comment);
  if (!copyright || !/^Copyright \(C\) \S+/.test(copyright)) {
    problems.push(
      "2 行目 (shebang の後) が `Copyright (C) ...` のコメントでありません",
    );
  }

  return problems;
}

let failed = 0;
for (const file of execFileSync("git", ["ls-files", "-z"], {
  encoding: "utf8",
}).split("\0")) {
  const comment = Comments.get(path.extname(file).slice(1).toLowerCase());
  if (comment === undefined) continue;
  for (const problem of check(comment, fs.readFileSync(file, "utf8"))) {
    failed++;
    console.log(
      process.env.GITHUB_ACTIONS
        ? `::error file=${file},line=1::${problem}`
        : `${file}: ${problem}`,
    );
  }
}
if (failed) {
  console.log(
    [
      "",
      "ソースファイルの先頭には、次の 2 行を入れてください (コメントの記号はファイルに合わせてください)。",
      "// SPDX-License-Identifier: GPL-3.0-or-later",
      "// Copyright (C) 2026 Meltype Contributors",
    ].join("\n"),
  );
  process.exitCode = 1;
}
