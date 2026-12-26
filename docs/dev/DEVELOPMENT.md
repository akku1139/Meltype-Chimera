# Meltype の開発

ソースからのビルド、テスト、動作の仕組みです。全体の案内は [文書一覧](../README.md) にあります。

文書は main の実装を説明します。公開済みの版との差は [リリースノート](../release-notes/) で確認してください。
使い方は [USAGE.md](../USAGE.md)、貢献の方法は [CONTRIBUTING.md](../../CONTRIBUTING.md)、リリースの手順は [RELEASE.md](RELEASE.md) にあります。

## フォルダーの構成

| フォルダー | 中身 |
|---|---|
| `src/Meltype.Core/` | 入力の判定を受け持つ部分 (Linux・TTY・Android 共通)。英語 / 日本語の判定・ローマ字・変換ボックスの中身・辞書・学習・設定 |
| `src/Meltype.Core.CApi/` | Linux・TTY・Android 版から呼ぶ C の関数 (Meltype.Core を NativeAOT で so にする) |
| `tui/` | Linux の pty で動く端末版 (`meltype-tty`) |
| `android/` | Android のソフトウェアキーボード (Kotlin・JNI・NativeAOT) |
| `src/Meltype.Settings/` | 設定アプリ (Avalonia)。設定・ユーザー辞書・定型文・学習データ・バックアップ。Linux のビルドが NativeAOT で同梱する |
| `linux/` | Linux 版 (IBus・fcitx5 のエンジン) |
| `native/` | Mozc (mozc_server) の取得とビルド ([native/mozc/README.md](../../native/mozc/README.md)) |
| `src/Meltype.Core.Tests/` | 共通部分のテスト (判定・変換ボックス・学習・品質テスト。xUnit) |
| `src/Meltype.Core.DevTools/` | 共通部分の調査・計測の CLI (`--repro`・`--perf`・`--accuracy` など) と、テストと共有する打鍵の土台 |
| `dictionaries/words/` | 組み込みの語の辞書 (`表記<Tab>CLASS …<Tab>READING …`。候補辞書・絵文字・分野の辞書など)。形式は `src/Meltype.Core/Libraries/Lexicon/WordDictionary.cs` |
| `dictionaries/tables/` | 組み込みの表 (読みの一覧・英単語・かな配列など)。形式はファイルごとに違い、`tools/check-dictionaries.ts` が検査する |
| `tools/` | 辞書の生成と検査 |
| `docs/` | 利用者向けの文書 (インストール・使い方・環境ごとの説明)。`docs/release-notes/` はリリースノート |
| `docs/dev/` | 開発者向けの文書 (開発・設計・リリースの手順) |

`src/Meltype.Core/` の中は、次のように分かれています。参照の向きは AGENTS.md の「構成」のとおりです。

- `Ime/`: `ImeHost`・`ImeSession` (入力の判定を受け持ち、各 OS のフロントはこれを呼ぶ)・部品の組み立て (`MeltypeRuntime`)・コードの行の判定
- `Composition/`: 変換ボックスの状態と出来事の処理 (場面の遷移・キー・F6〜F10・文節の移動・候補の選択・確定・学習の呼び出し)
- `Conversion/`: 打ったキーの読み・英日の区間分け・文節を作る処理・候補の元の一覧・変換サービス。`Conversion/Utility/` はユーティリティ変換 (計算・日付・再生中の曲など)、`Conversion/Engines/` は変換エンジン (Mozc・Zenzai) とのやり取り
- `Detection/`: ローマ字・英語・辞書・かなの判定と、英単語か日本語かの学習
- `Learning/`: 変換の学習と予測変換
- `Dictionary/`: ユーザー辞書・補助辞書・英訳・意味・もしかしての辞書・スニペット
- `Libraries/Chars/`・`Libraries/Lexicon/`: どこからでも使う文字の判定と、同梱の辞書の読み込み
- `Input/`・`Config/`・`Diagnostics/`: キーの表し方・設定・ログと誤判定の報告

## Linux・TTY・Android でビルドする

- Linux 版 (WSL を含む): [linux/README.md](../../linux/README.md)
- TTY 版: [tui/README.md](../../tui/README.md)
- Android 版: [android/README.md](../../android/README.md#ビルド)

## テスト

```bash
dotnet test --project src/Meltype.Core.Tests --filter-class '*TypingKeysTests'   # クラスの名前で絞る (--filter-method でメソッドの名前)
```

OS に依存しない部分 (`src/Meltype.Core`) とそのテストは、Linux で動きます (.NET 11 SDK を入れて実行します)。GitHub Actions でも、Ubuntu で毎回流しています。

```bash
dotnet test --project src/Meltype.Core.Tests                    # すべてのテスト
dotnet run --project src/Meltype.Core.DevTools -- --eval        # 品質テストの正解率と外れた例
dotnet run --project src/Meltype.Core.DevTools -- --explain konnichiwa hello   # 1 文字ずつの判定理由
dotnet run --project src/Meltype.Core.DevTools -- --version     # 版 (Meltype.Core)
dotnet run --project src/Meltype.Core.DevTools -- --repro kyouhagoogle enter   # 打ったときの見え方と確定の結果
dotnet run --project src/Meltype.Core.DevTools -- --repro 26niti space --learn "niti → （日）"  # 先に niti を （日） と確定して学習させてから打つ (--learn は 5 つまで)
dotnet run --project src/Meltype.Core.DevTools -- --expect src/Meltype.Core.DevTools/data/issue-cases.tsv out.json  # 報告された誤変換
dotnet run --project src/Meltype.Core.DevTools -- --mixed-context  # 英単語が決め手になる変換の、種類ごとの正解率
dotnet run -c Release --project src/Meltype.Core.DevTools -- --perf perf.json  # 遅延 (p95 / p99)・候補の数・控え・メモリ
```

打って変換するコマンド (`--repro`・`--henkan`・`--jht`・`--perf`) は、Mozc の `mozc_server` で漢字に変換します。`mozc_server` は `node tools/fetch-mozc.ts` で公開版の zip から取得します (`native/mozc/MOZC_RELEASE` の版)。環境変数 `MELTYPE_MOZC` を指定すれば、その `mozc_server` を使います。どちらも無ければエラーになります。漢字にせず判定だけで打つときは、コマンドの前に `--judge-only` を付けます (`-- --judge-only --repro kyouhagoogle enter`)。
`mozc_server` は、隣の `mozc.data` (語の辞書 `dictionaries/words/` の語と、変換エンジンの補正の語句 (`dictionaries/special/` の `cheap-zenzai-clone.txt`・`zenzai-guesses-wrong.txt`) を足した Mozc のデータ) を読みます。`mozc.data` が無ければ、語の辞書の語は Mozc の変換に出ません。公開版の `mozc.data` は、その版のときの辞書で作ったものです。`dictionaries/words/` や変換エンジンの補正の語句を変えたときと、`native/mozc/mozc.patch` や `MOZC_COMMIT` を変えたときは、[手元でビルド](../../native/mozc/README.md) した `mozc_server` (隣に `mozc.data` を置いたもの) を `MELTYPE_MOZC` に指定します。CI の `core` も、ブランチでビルドした `mozc_server` と `mozc.data` で「精度の比較」と `ConversionCases/` の例を確かめます。

`--repro`・`--jht` で Zenzai も比べるには、`MELTYPE_ZENZAI_SERVER` に llama-server、`MELTYPE_ZENZAI_MODEL` に Zenzai の GGUF を指定します (Mozc だけの結果と並べて `zenzai` に出ます)。

`mixed-context-cases.tsv` は、変換ボックスの中の英単語で同音の語が決まる例 (`TypeScriptの型`・`mergeしたら競合`・`pianoを弾く`) と、その対照 (英単語の無い文・英単語が関係ない文) です。どの例も英単語が英語として区切られることを確かめてあります。1 行に「打つキー<Tab>期待する確定結果<Tab>種類」で、種類は技術・ゲーム・日常・対照・表記ゆれです。表記ゆれ (`coffeeを淹れる` / `coffeeを入れる`) の例は、4 列目からほかの正しい表記を書いてあります。`--mixed-context` は、種類ごとに Mozc だけ (A)・Zenzai も使ったとき (B) の Enter で確定した結果の正解率と、Space で変換したときに出てほしい表記が文節ごとに候補の 10 番目以内にある割合 (C) を表にします (B は `MELTYPE_ZENZAI_*` があるときだけ)。
多くの文の正解率を測るときは、`--jht-batch 1` に「出てほしい文 / 読み」を 1 行ずつ渡します (打ち方を 1 通りだけ試す)。結果の `rank` は、文節ごとに出てほしい表記が候補の何番目にあるかの最大で、候補から選び直せば届くかを数えるのに使えます。

Linux 版のエンジンの版は `ibus-engine-meltype-chimera --version`、Core の版は DevTools の `--version` で出せます。

変更の前と後の性能は、両方の版で `--perf` を動かして `--perf-compare 前.json 後.json` で比べます。手順と測る項目は [src/Meltype.Core.DevTools/PERFORMANCE.md](../../src/Meltype.Core.DevTools/PERFORMANCE.md) にあります。

<a name="精度の比較"></a>

### 精度の比較

Pull Request とマージキューの必須チェック `core` のステップ「精度の比較」は、関連する変更があるとき、`--accuracy` で次の 2 種類の例を統合結果とそのベースの両方で確かめます。変更調査や必要な辞書検査に失敗するとチェックも失敗します。
期待のある例 (品質テスト) で、main で通っていて外れた例と、新しく足して外れた例があれば失敗にします。
期待の無い例 (よく使う語) を含めて、正解・不正解は同じで結果が変わった例は、Summary に 200 個まで一覧にします (失敗にはしません。全件はログと、成果物 `accuracy` の `changes.tsv` にあります)。

- **品質テスト** の例 ([品質テスト](#品質テスト))
- **報告の例** (`src/Meltype.Core.DevTools/data/issue-cases.tsv`): GitHub の issue (open / closed) から「打ったもの」と「期待した結果」を取り出したコーパスです。Mozc で変換し、[期待する打鍵と変換](../../AGENTS.md#pr-の期待する打鍵と変換) と同じ比べ方で確かめます
- **よく使う語** ([下の説明](#よく使う語の判定の変化)): 期待は無く、判定だけで確定した見え方を比べます

`--accuracy 出力 [相手の版の結果 …]` に相手の版の結果を渡すと、その報告の例とよく使う語もこの版で確かめます。チェックでは、main の側に Pull Request の結果を、Pull Request の側に main の結果を渡すので、まだ直していない報告を足しても、辞書から語を足した・消しても、同じ例どうしを比べます。
手元では次のように比べます (`MELTYPE_MOZC` が要ります)。`dictionaries/words/` を変えたときは、`mozc.data` を側ごとに作ります。ブランチの側はブランチでビルドした `mozc_server` と `mozc.data`、main の側は同じ `mozc_server` と main の語の辞書で作った `mozc.data` を使います (チェックも同じように比べます)。

```bash
tmp=$(mktemp -d)
git worktree add ../meltype-base main
native/mozc/build-mozc.sh                                     # ブランチの側 (native/mozc/bin/linux/)
MELTYPE_WORDS="$PWD/../meltype-base/dictionaries/words" MELTYPE_MOZC_OUT="$tmp/base-mozc" native/mozc/build-mozc.sh   # main の側
MELTYPE_MOZC=native/mozc/bin/linux/mozc_server dotnet run -c Release --project src/Meltype.Core.DevTools -- --accuracy "$tmp/first.json"
(cd ../meltype-base && MELTYPE_MOZC="$tmp/base-mozc/mozc_server" dotnet run -c Release --project src/Meltype.Core.DevTools -- --accuracy "$tmp/base.json" "$tmp/first.json")
MELTYPE_MOZC=native/mozc/bin/linux/mozc_server dotnet run -c Release --project src/Meltype.Core.DevTools -- --accuracy "$tmp/current.json" "$tmp/base.json"
node bots/github/pr-checks.ts compare "$tmp/base.json" "$tmp/current.json" "$tmp/changes.tsv"
```

### 品質テスト

`src/Meltype.Core.DevTools/Quality.cs` に、日本語の文・英文・混在・英語とも日本語とも読める語・英語の後の短い語・記号と数字・小書き文字・大文字・かな入力・コードの行・文章ファイル・絵文字・もしかして の例をまとめてあります。
期待値は説明できる仕様と実装が満たす結果に合わせ、未実装の理想はコメントに残します。`--eval` でカテゴリーごとの正解率と外れた例を表示します。

- 通常のテストでは、全体 95% 以上・どのカテゴリーも 80% 以上を基準にしています (ある直しで別の場所が壊れたら気づけるように)
- Pull Request では「精度の比較」のチェックが main と比べ、新しく外れた例があれば失敗にします
- 新しい不具合の報告を受けたら、まずここに例を足してから直すのがおすすめです
- 直した語だけでなく、**偽陽性になりそうな似た入力の例** も足してください。たとえば `midi` を英語にする直し (#1122) は、`midika` (身近) を `midiか` にしてしまいました (#1179)。英語にする直しなら、その語で始まる日本語の語を、日本語にする直しなら、その語を含む英単語を足します

<a name="よく使う語の判定の変化"></a>
**よく使う語の判定の変化 (影響範囲の確認)**: 品質テストの例は数百個なので、そこに無い語が変わっても気づけません。
「精度の比較」は、よく使う語の読み (`dictionaries/tables/readings.txt` をローマ字にしたもの)・英単語 (`dictionaries/tables/english-words.txt`)・日本語の文の中に英単語を入れた入力 (`soredealcoholicwotsukau` など約 550 例) を 1 つずつ打って確定し、main と見え方が変わった語を「結果が変わった例」に出します。
変わった語が間違いとは限らない (直したかった語は変わって当然) ので期待を持たず、意図しない語が変わっていないかを人が確かめるための参考にします。

## 動作の仕組み

入力の判断は [ImeHost](../../src/Meltype.Core/Ime/ImeHost.cs) が行います。OS ごとのフロントは入力欄・キー・キャレットの事実を送り、[ImeOutput](../../src/Meltype.Core/Ime/ImeProtocol.cs) の確定・表示・キーの受け取り方を適用します。

```mermaid
flowchart TD
    subgraph front["OS ごとのフロント"]
        desktop["IBus / fcitx5 / TTY"]
        android["Android: Kotlin / JNI"]
    end
    desktop --> capi["C API / NativeAOT"]
    android --> capi
    capi --> host["ImeHost / ImeSession"]
    host --> composition["CompositionController"]
    composition --> engine["HybridConverter"]
    engine --> mozc["Mozc"]
    engine --> zenzai["Zenzai"]
```

デスクトップ・TTY は Mozc (mozc_server) と Zenzai (llama-server) を別プロセスで動かします。Android は同じプロセス内の Mozc に JNI コールバックで要求し、Zenzai は同梱しません。辞書・学習・エンジンの組み立ては [MeltypeRuntime](../../src/Meltype.Core/Ime/MeltypeRuntime.cs) が受け持ちます。

### 変更後の確認

文書だけを変更した場合は、相対リンク・見出しへのリンク・図の構文を確認します。

C# を変更した場合のフォーマットと静的解析は次のとおりです。

```bash
dotnet format whitespace --folder --verify-no-changes
dotnet format whitespace --folder
dotnet build Meltype.sln -c Release -p:AnalysisLevel=latest-recommended -p:TreatWarningsAsErrors=true
```

設定アプリ (`src/Meltype.Settings`) の画面が組み立てられるかは、窓を開いてすぐ閉じる `--self-check` で確かめます (CI の lint.yml の csharp も実行します)。画面の無い環境では Xvfb などで X を用意してから実行します。

```bash
xvfb-run -a dotnet src/Meltype.Settings/bin/Release/net11.0/linux-x64/MeltypeSettings.dll --self-check
```

JavaScript・TypeScript を変更した場合は、ルートで `pnpm install` の後にフォーマットと型検査を実行します。

```bash
pnpm run format
pnpm run typecheck
```

Core の JSON は NativeAOT でも動くソース生成のシリアライザーを使います。通常のテストだけでなく、C API と設定アプリの AOT 解析も [windows.yml](../../.github/workflows/windows.yml) が行います。
