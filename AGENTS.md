## 方針

- 状態マシン
- 代数的データ型
- 疎結合
- 関心の分離
- 純粋関数
- SSOT
- 根本原因分析
- fail-fast
- Parse, don't validate
- Structure-insensitive (Test Desiderata)
- YAGNI
- Stay in scope: プラットフォームに任せられるものは、Meltype で管理しない

## 機能を無くすとき

CONTRIBUTING.md の原則「打ち方は変えさせない」を守るための決まり。利用者から見える機能・設定・操作を無くす変更と、既定の動きを変える変更は、メンテナーの PR も含めて次に従う。

- 誤変換・判定の誤りなど、仕様どおりに動かない不具合を直して結果が変わるものは対象外。不具合の修正でも、機能・設定・操作を無くすときや、仕様の動き・設定の既定値を変えるときは対象。
- 次の 2 つは合意が要らない: 同じことをする設定へ値を引き継ぐ置き換えと、根本の不具合を直して要らなくなったワークアラウンドの設定のうち、利用者から見える動きが変わらないものの削除。
- 先に Issue でオーナー (yksr-melt) の合意を取り、PR の本文にその Issue を書く。オーナー自身の PR は、ほかのメンテナー (人間) 1 人の合意を取る。「メンテナーの判断」は合意の代わりにならない。
- Issue と PR に、影響を受ける人と移行先を書く。移行先が無いときは、そう書く。
- PR の本文に、リリースノートの「先に読んでほしいこと」に載せる下書きを書く。`docs/release-notes/<版>.md` は PR では編集せず、リリースの準備で下書きを反映する ([docs/dev/RELEASE.md](docs/dev/RELEASE.md))。
- 「必要ない」「代わりの操作がある」「外部ツールでできる」「ワークアラウンドだった」は、それだけでは合意を省く理由にならない。
- 合意できるのは人間だけ。これらの変更では、エージェントは、オーナーやメンテナーのアカウントで動いていても、合意のコメント・承認・マージをしない。
- レビューするエージェントは、機能・設定の削除や既定の動きの変更を見つけたら、承認せず、無くなるもの・影響を受ける人・合意した Issue の有無をオーナーに報告して止まる。合意の Issue があっても、承認は人間が決める。
- PR の本文に削除の記載が無くても、差分で確かめる (設定の項目・キーの操作が減っていないか、利用者から見える動きや過去の不具合のテストが減ったり弱まったりしていないか。検証が同じままのテストの移動・分割・改名は除く)。

## アンチパターン

- XY 問題
- stringly typed
- change-detector test
- 車輪の再発明

## 構成

入力の判定は `src/Meltype.Core` の `ImeHost` が行う。フロントエンドは OS の事実を `ImeEvent` で送り、返ってきた `ImeOutput` を適用する (`src/Meltype.Core/Ime/ImeProtocol.cs`)。

| フロントエンド | 場所 | Core との接続 |
| --- | --- | --- |
| Linux: IBus | `linux/ibus-engine-meltype-chimera` | `src/Meltype.Core.CApi` を Linux 向けにビルドした `libMeltypeNative.so` を dlopen する |
| Linux: fcitx5 | `linux/fcitx5/meltype.cpp` | `libMeltypeNative.so` を dlopen する |
| 端末 (pty) | `tui/meltype-tty` | 同じフォルダーの `libMeltypeNative.so` を dlopen する。`tui/build.sh` が同梱する |
| Android | `android/app/src/main/kotlin/app/meltype/keyboard/KeyboardService.kt`・`core/ImeJson.kt` (イベントと応答の JSON) | `src/Meltype.Core.CApi` を Android 向けにビルドした `libMeltypeNative.so` を JNI (`android/app/src/main/cpp/meltype_jni.cpp`) から呼ぶ |

変換エンジンは Core 内の `MeltCore` (`meltype.dic` を読み込み、インプロセスで同期変換) を使う。Zenzai は llama.cpp の `llama-server` を別プロセスで実行する (ユーザーが用意する。Meltype には同梱しない)。

`src/Meltype.Base` (変換エンジンとの契約 `Engines.IConversionEngine`・文字の判定 `Libraries.Chars`・ログ `Diagnostics.Log`) は Core から分けたプロジェクト。Core で変換エンジンを持つのは変換サービス (`Conversion.ConversionService`) だけで、変換・逆変換・ユーザー辞書の入れ替えはすべて変換サービスに頼む。

`src/Meltype.Core` の namespace は `Ime` → `Composition` → `Conversion` (と `Conversion.Utility`) → `Detection`・`Learning`・`Dictionary`・`Notation`・`Rewriting` → `Libraries.Chars`・`Libraries.Lexicon`・`Libraries.CodeText` の向きにだけ参照する。`Detection`・`Learning`・`Dictionary`・`Notation`・`Rewriting` どうしと、`Libraries` の中どうしは参照しない。どこからでも使えるのは `Config`・`Input`・`Diagnostics`。 `ClipboardHistory` は入力の判定・変換から独立し、`Config`・`Diagnostics` だけを参照する。

`CompositionController` はイベントの入口だけを担当し、キー・変換・確定・表示を別の class に分離する。

## 暗黙知

- Linux 版の Core は NativeAOT で動作し、テストは JIT で動作する。reflection に依存するコードはテストが通っても配布版で動作しないので、JSON はソース生成の `JsonSerializerContext` (`CoreJsonContext` など) で読み書きする。
- キーを処理するスレッドでは待機せず、I/O もしない。時間のかかる処理はバックグラウンドのスレッドで実行し、キーの処理では結果を即座に返す。`ImeHost` は 1 つのスレッドから呼ぶ前提で排他制御しない。
- 設定と学習データは、前の版が書いたファイルも読む。前の版にあった設定の値は今の値に変換し、前の版が誤って学習したものは読み込むときに破棄する。設定や機能を無くすときは「機能を無くすとき」に従う。
- 短縮読み (`SHORTENED`) の語と、カタカナを英語にする候補 (りなっくす → Linux) は、ライブ変換で出さず、Space の候補にだけ出す。Mozc に渡す語から `SHORTENED` の読みと英字の語を除き (`native/mozc/make-meltype-dictionary.py`・`UserDictionary.cs`)、ライブ変換はかなで打った文節の英字の候補を除く (`LiveConversion.cs`)。
- 略称の読み (`SHORTENED`) の語は、略称そのものの語より後ろの候補に出す (`src/MeltCore/Lexicon/DictionaryBuilder.cs`)。略称そのもの (民泊法) が辞書に無いと、正式な語 (住宅宿泊事業法) が最初の候補になるので、略称も語として足す。
- かなで打った語を英字にする (りなっくす → Linux) かは `MeltCore` の順で決め、Zenzai の答えは `KanaKanjiConverter.TakeOver` で読みに合う部分だけを採用する。
- ほかの PR に依存する変更は、依存先の PR のブランチに向けた PR にする。依存先をマージすると、GitHub がそのブランチを削除し、base を main に付け替える。
- 変換・判定のエッジケース
  - 日英の区切りが 2 通り以上ある: `bottoshuuseisita` → botと修正した / ボット修正した
  - 文脈依存: `nijigadeta` → 虹が出た / (AI に) 自我出た
  - `tone` / `soretone`
  - `dottonetto` / `dottonet`
  - 大分 → だいぶ / だいぶん / おおいた
  - Mozc が文節の区切りを誤り、Zenzai が正しい: `majidenodoitai` → マジで喉痛い / `genteigachakiterujan` → 限定ガチャ来てるじゃん
  - Zenzai のハルシネーション: `suiikirokujou` → 水域測定値上 (#3007)
- `tools/make-*` の出力は手で編集せず、スクリプトを実行して再生成する。辞書は先頭のコメントに生成元のスクリプトが書いてある。

## Issue に取り組むとき

- 実装する前に、Issue の困りごとが今の main で残っているかを確かめる。解決済み・既存の機能で足りるときは、実装せず、理由をコメントして Issue を閉じる。追加する価値が無いと考えたときは、実装せず、理由をコメントし、閉じるかはオーナーが決める。
- 機能・設定を追加する要望は、たいてい追加せずに解決できる。
- 新しい仕組み (bot・設定など) を作る前に、既存の仕組みで解決できないか検討する。

## コードを書くとき

- シンプルさを何よりも優先する。
- 分岐・状態・ルールは追加せず、既存のものを削減して解決する。追加するのは削減で解決できないときだけにする。ルールを追加するなら、リンター (`.editorconfig` の `dotnet_diagnostic`) で強制できるものはリンターで設定する。
- 同じ機能に複数の経路を作らない。
- 不具合の原因のある構造の整理は、利用者から見える動きを変えず、1 つの機能の中ならそのまま PR にしてよい。
- 新しいソースファイルの先頭にライセンスヘッダーを入れる。著作者の名前は原則 `git config user.name` の出力にする。

```
// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 `git config user.name`
```

### コメント

既存のコメントがこの決まりに合っていなければ、模倣せずにこの決まりで書く。

コードから読めないことは、必ずコメントに書く。数値・分岐・順序には、たいてい読めないことがある (なぜその値か・どの入力のためか)。

- ファイルに決まりを入れるときは、そのファイルのコメントに理由も書く。
- ワークアラウンドには `ワークアラウンド:` を付ける。利用者から見える設定や機能は、ワークアラウンドでも、無くすときは「機能を無くすとき」に従う。
- コードを削除したら、そのコードに言及したコメントも削除する。「〜はもう無い」とだけ書いたコメントに置き換えない。
- Issue 番号は、不具合を修正したコードにだけ書く。機能を追加したコードには書かない。

### OS ごとのコード

OS 間の差分はできるだけ作らない。差分をなくすときは足りない OS に足す (その OS の標準の機能で同じ使い方ができるなら、足さなくてよい)。ある OS から機能を無くしてそろえるのは、機能の削除として扱う。

`src/Meltype.Core.CApi` (Core を C の関数で公開する層)・`linux/`・`android/`・`tui/` はプラットフォーム層で、OS の事実を読む・結果を書く・画面を描画するだけにする。

- 機能の判定と処理は、1 つの OS でしか使わない機能も `src/Meltype.Core` に書く。プラットフォーム層からは呼ぶだけにする
- OS の API を呼ぶ機能は、Core でビルドできれば (P/Invoke。NativeAOT で動作する) Core に置く。機能のフォルダーに OS の名前を付けて並べ (`Ime/LinuxGameWindow.cs`)、`OperatingSystem.IsLinux()` などで選択する
- 英単語の判定は全 OS で同梱の一覧 (`english-words.txt`) だけ (#1508)
- 設定・辞書・学習データと変換エンジンは、どの OS も `MeltypeRuntime` で生成する
- 変換エンジンは全 OS で `MeltCore` (`meltype.dic`) と Zenzai だけ

## ビルドとテスト

```bash
dotnet build Meltype.sln

# コアのテスト（xUnit）
dotnet test --project src/Meltype.Core.Tests
dotnet test --project src/Meltype.Core.Tests --filter-class '*TypingKeysTests' # クラスの名前で絞る (--filter-method でメソッドの名前)
dotnet test --project src/Meltype.Core.Tests --filter-class '*ConversionCaseTests' # Mozc の変換の例

# 調査・計測の CLI（src/Meltype.Core.DevTools）
dotnet run --project src/Meltype.Core.DevTools -- --eval # 品質テスト（正解率と外れた例）
dotnet run --project src/Meltype.Core.DevTools -- --repro kyouhagoogle enter # 打ったときの表示と確定結果
dotnet run --project src/Meltype.Core.DevTools -- --repro # 打ったキーを 1 行ずつ読んで続けて試す
(echo kyouhagoogle; echo exit node) | dotnet run --project src/Meltype.Core.DevTools -- --repro # 標準入力から何語もまとめて試す
dotnet run --project src/Meltype.Core.DevTools -- --repro 26niti space --learn "niti → （日）" # 先に学習させてから打つ
dotnet run --project src/Meltype.Core.DevTools -- --explain konnichiwa hello # 1文字ずつの判定理由
dotnet run --project src/Meltype.Core.DevTools -- --segments kyouhagoogle # 単位と英日区間分け
dotnet run --project src/Meltype.Core.DevTools -- --expect src/Meltype.Core.DevTools/data/issue-cases.tsv out.json # 報告された誤変換
dotnet run --project src/Meltype.Core.DevTools -- --version

# 辞書を変更したとき (dictionaries/tables/ は check-dictionaries.ts、dictionaries/words/ は WordDictionaryTests が検査する)
node tools/check-dictionaries.ts
dotnet test --project src/Meltype.Core.Tests --filter-class '*WordDictionaryTests'
```

テストと、`--repro`・`--perf` など打って変換するコマンドは、環境変数 `MELTYPE_DIC` (または同梱の `meltype.dic`) を読む `MeltCore` を使う (`python3 native/mozc/build-dictionary.py` で生成できる)。判定だけで打つならコマンドの前に `--judge-only` を付ける。`--repro` は、`MELTYPE_ZENZAI_SERVER` (llama-server) と `MELTYPE_ZENZAI_MODEL` (zenz の .gguf) も指定すると、Zenzai も使って打った結果を `zenzai` に出力する (どちらもユーザーが用意する。Meltype には同梱しない)。

その他のフラグ（`--perf`・`--accuracy`・`--henkan` など）は `src/Meltype.Core.DevTools/Program.cs` のコメントを参照する。

変更の前と後の比較:

- 性能: main とブランチで `--perf` を交互に 2 回ずつ動かし、`--perf-compare` の表を PR に貼る ([src/Meltype.Core.DevTools/PERFORMANCE.md](src/Meltype.Core.DevTools/PERFORMANCE.md))
- 精度: チェック `core` のステップ「精度の比較」が、品質テスト・よく使う語の判定を `--accuracy` で main と比べる。手元での比べ方は [docs/dev/DEVELOPMENT.md](docs/dev/DEVELOPMENT.md#精度の比較)

## 作業前の準備

```bash
mise install
```

失敗したら飛ばさずに、直してから作業を始める。


## 作業後の確認

この変更で使わなくなったコードを削除する。

```bash
# フォーマットを修正する（CI は --verify-no-changes で同じ検査をする）
dotnet format whitespace --folder

# JavaScript・TypeScript のフォーマット (CI は biome format で同じ検査をする) と型検査
pnpm run format
pnpm run typecheck

# 静的解析（CI は警告が 1 件でもあれば失敗する）
dotnet build Meltype.sln -c Release -p:AnalysisLevel=latest-recommended -p:TreatWarningsAsErrors=true

# ソースファイルの先頭のライセンス・著作権の表記
node tools/check-license-headers.ts

```

## 判定・変換を修正するとき

- 報告された入力は症状の 1 例。原因を特定し、同じ原因で起きる入力をまとめて修正する。
- 辞書には、今の実装で正しく判定される語も追加する。
- 条件を過剰に一般化しない。`i18n`・`p2p` を英語にするために「英字 + 数字 + 英字」を英語と判定したら、`huusoku6me-toru` が `ふうそku6meーとる` になった。

## テストと CI

過去のバグはテストに書く。

CI は、前提 (署名の鍵などのシークレット) が無くて手順を実行できないときも、手順をスキップせずに失敗にする。

CI のジョブはランナーごとにまとめる (GitHub Free プランの同時実行の上限は 20 ジョブで、Pull Request 1 本が枠を占めると他の PR が待たされるため)。
検査を足すときは新しいジョブを作らず、Linux で動くものは core.yml の `core` にステップとして足す。

PR では、CI が `src/Meltype.Core.Tests` のテストと、チェック `core` のステップ「精度の比較」を実行する。「精度の比較」は Core 等を変更した PR とマージキューで、精度の例 (`--accuracy`) を統合結果のベースと比較し、期待のある例が新しく外れたら失敗にする。変更調査や必要な辞書検査の失敗も必須チェックを失敗にする。結果が変わった例は Summary に出力し、全件は Artifacts の `accuracy` の `changes.tsv` にある。

次のジョブは PR では実行されない。PR の変更がこれらに影響するなら、PR のブランチで `gh workflow run <ワークフロー> --ref <ブランチ>` を手動で実行して検証する。

- `linux`・`tui` の `app` の arm64 のビルド (PR は x64 だけ)
- `android-preview` (Android のビルド。手動実行だけ)

判定・変換を変更したら、次をテストに追加する。

- 報告された例
- 偽陽性になりそうな似た入力（`midi` を英語にする修正 (#1122) に対して `midika` → `身近` (#1179) など）

報告された例は `src/Meltype.Core.DevTools/data/issue-cases.tsv` にも `打ったもの<Tab>期待する結果` の形で追加する。

競合の無い語を辞書に足すだけの PR でも、`ConversionCases/` に TSV を足す。期待する結果は Mozc で変換した結果を書く (`--judge-only --repro` が出す、かなのままの結果は書かない)。

PR の実装で満たせない変換の期待は `*.skip.tsv` に置く。ほかのテストでは、満たせない期待をテストにしない。残すならコメントに書く。

テストを通すために実装を曲げない。既存のテストのケースが仕様として説明できないなら、実装を合わせずにテストを修正し、PR にそう書く。ただし、利用者から見える動き・過去に直した不具合のテストは、消したり期待を変えたりする前に、Issue で「機能を無くすとき」の合意を取る。

## 設定

設定は最小限にする。同じことをする設定を足すときは、同じ PR で古い設定の値を新しい設定に移し、古い設定を削除する。無くすときは「機能を無くすとき」に従う。

全員が ON にして困るケースがない機能は、設定にせず常に ON にする。慣れた操作が変わる機能は、困るケースがあるものとして扱い、設定にして、既定は今の動きにする。

設定はユーザーの好みであって、判別を省略する理由にはならない。

## アップストリームの追従

`meltype/Meltype:main` を `akku1139/Meltype-Chimera:main` にマージするときの決まり。

- 上流のマージと、それに伴う Chimera の前提の修正は、main に直接 push せず、作業ブランチにコミットして `akku1139/Meltype-Chimera` に Pull Request を立てる。
- マージでやるのはコンフリクトの解決だけ。アップストリームと前提が違うテストは、マージでは直さず、マージが終わってから Chimera の前提に合わせて直す。
- 削除したプラットフォーム (Windows TSF・`Meltype.Windows*`・macOS・Nix など) は、マージで復活させない。削除したファイルに依存する上流のコードは、Chimera のプラットフォーム方針に合わせて外す。
- アップストリームの開発は速いので、削除・変更された旧 API をテストを通すために復活させない。テストを新しい API に合わせる。
- Chimera 側で実装した機能がマージで失われたら、原則として再実装する。
- Chimera で直したバグがアップストリームでも直されたなら、アップストリームの修正だけを採り、Chimera の独自の修正コードは捨てる。

## 守ること

- PR は [テンプレート](.github/PULL_REQUEST_TEMPLATE.md) どおりに書く。
- PR のタイトルの先頭に、変更した場所のタグを付ける（`Core/Composition:`・`Core/Ime:`・`linux/fcitx5:`・`linux:`・`ci:`・`bot:` など）。
- PR のブランチに main の変更を取り込むときは、rebase ではなくそのブランチに main をマージしてコンフリクトを解く (force-push しない)。
- 誰にとっても迷惑になるので `https://github.com/meltype/Meltype` にプルリクエストを送信しない。
- AI を使ったことを PR に書く。テンプレートの「AI を使った」にチェックを入れ、使った部分を書く。
- Issue・PR の本文・コメントと文書は日本語で書く。
- PR に関係する箇所の文書が古ければ、利用者向けでも開発者向けでも更新する。利用者向けの文書（ルートの `README.md` と `docs/*.md`）は常時メンテ対象で、挙動を変更する PR では影響する箇所を探して同じ PR で更新する。
- 利用者が知る必要がないことを利用者向けの文書に書かない。
- 機能実装・枠組みの変更・状態や設定の追加は、先に Issue で相談する。メンテナー (GitHub の `OWNER`・`MEMBER`・`COLLABORATOR`) の PR は除く。
- 1つの論理的変更について1つのコミットにすること
- AI はコミットに `Signed-off-by:` タグを付けてはいけない。 (法的にダメ)
- 指示が無い場合はコミットに `Co-Authored-By:` タグをつけてはいけない。 (存在しないコントリビューターが増えるため)
- 指示が無い場合はコミットに `Assisted-by:` タグをつけてはいけない。 (AIモデルは自分が何のモデルかを把握していないため)

## ほかの文書

Chimera が上流から削除・追加・改変した機能とプラットフォーム、注意点は [FEATURES.md](FEATURES.md) に記録する。Chimera 側の機能・プラットフォーム・挙動を変える PR では、同じ PR で FEATURES.md を更新する。
配布用のパッケージを作成するときは [docs/dev/RELEASE.md](docs/dev/RELEASE.md) を読む。
機能を追加・削除するか判断するときは [CONTRIBUTING.md](CONTRIBUTING.md) の「運営の方針」、PR を出すときは「Pull Request を送る場合」を読む。
画面・画像の色を変更するときは、先に [docs/dev/VISUAL_DESIGN.md](docs/dev/VISUAL_DESIGN.md) を読み、変更した色を同じ PR で更新する。
コード入力 (`src/Meltype.Core/Ime/LineContext.cs`・`src/Meltype.Core/Libraries/CodeText/`・`CodeLines` のコードの行の判定) を変更するときは、先に [docs/dev/CODE_INPUT.md](docs/dev/CODE_INPUT.md) を読み、変更した仕様を同じ PR で更新する。
テキスト入力の開始・終了で入力モードを変える処理 (ゲームのチャット欄の判定・アプリに通した Esc で英数に戻す処理) を変更するときは、先に [docs/dev/TEXT_ENTRY.md](docs/dev/TEXT_ENTRY.md) を読み、変更した仕様を同じ PR で更新する。

## AGENTS.md の書き方

このリポジトリ固有のルールと、エージェントが知らない知識だけを書く。エージェントが知っている一般知識は書かない。
