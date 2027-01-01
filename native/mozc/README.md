# Mozc / Mozc-UT 辞書データ

Meltype はデスクトップ・TTY で、[Mozc](https://github.com/google/mozc)
(Google 日本語入力のオープンソース版、BSD-3-Clause) の変換サーバー `mozc_server` を別のプロセスで動かし、Mozc の IPC で Mozc の命令 (`src/protocol/commands.proto`) を送って変換します。
`mozc_server` は Mozc に小さなパッチ (`mozc.patch`) を当ててビルドしたもので、利用者が別に入れた Mozc とはプロファイルと IPC の名前を共有しません。

Android では同じプロセス内の Mozc を JNI 経由で使い、1 行の要求形式 (`src/Meltype.Core/Conversion/Engines/LineMozcEngine.cs`) をコールバックで受け渡します ([Android の構成](../../android/README.md#リポジトリ構成))。

| ファイル | 中身 |
| --- | --- |
| `mozc.patch` | Mozc に当てるパッチ (下の「パッチ」) |
| `src/` | Mozc の `src/` のうち、Core が使う命令の定義 (`.proto`) と品詞の表の写し (`MOZC_COMMIT` の版と同じもの) |
| `MOZC_COMMIT` | ビルドする Mozc の commit (動作を確かめた版に固定)。版を上げるときは、`mozc.patch` を当てられることと `src/` が同じことを確かめ (ビルドスクリプトが止める)、`src/data/dictionary_oss/BUILD.bazel` に `"dictionary09.txt",` の行が 1 か所だけあることを確かめる (`dictionary_ut.txt` を足す処理が目印にしている。直す場所は `build-mozc.sh` のコメントに書いてある) |
| `MOZC_RELEASE` | 開発の道具 (`src/Meltype.Core.DevTools`) が使う `mozc_server` のリリースのタグ。`node tools/fetch-mozc.ts` がそのリリースの zip から `bin/release/<タグ>/` に取り出す。`mozc.patch` や `MOZC_COMMIT` を変えたら、その変更を含むリリースのタグに上げる。リリースの `mozc.data` はそのリリースのときの語の辞書で作ったもので、`dictionaries/words/` の変更は入っていない (語の辞書を変えたら `build-mozc.sh` でビルドして `MELTYPE_MOZC` に指定する) |
| `BAZEL_SHA256` | Bazelisk が取得する Bazel の SHA-256。`MOZC_COMMIT` を上げて Mozc の Bazel の版が変わったら、ファイルの先頭のコメントに従って置き換える (無いとビルドが止まる) |
| `build-mozc.sh` | Mozc を取得してパッチを当て、`mozc_server` と `mozc.data` (下の「Mozc のデータ」) を Linux 向けにビルドし、`bin/linux/` にライセンスと一緒に置く |
| `make-meltype-dictionary.py` | Meltype の語の辞書 (`dictionaries/words/`) から、Mozc の辞書に無い語を Mozc の辞書の形にする (下の「Mozc のデータ」) |
| `merge-ut-dictionary.py` | `UT_DICTIONARIES` の Mozc-UT の辞書を取ってきて、Mozc の辞書の形にする (下の「Mozc のデータ」) |
| `UT_DICTIONARIES` | `mozc.data` に入れる Mozc-UT の辞書の版 (commit と SHA-256) |
| `MOZC-UT-NOTICE.txt` | Mozc-UT の辞書のライセンスと帰属の表示。配布物で `mozc_server` の隣に同梱する |
| `bazel-downloader.cfg` | Linux の Bazel が、GitHub Releases の依存ファイルを公式ミラーからも取得するための設定 |
| `tests/` | `merge-ut-dictionary.py`・`make-meltype-dictionary.py` のテスト。本物の Mozc も Mozc-UT の辞書も要らない |
| `bin/linux/` | ビルドした `mozc_server` と `mozc.data` (Git には入れない)。`linux/stage.sh` が配布物の `mozc/` に同梱する。`bin/release/` は `tools/fetch-mozc.ts` が取り出したもの |

## 組み込まれる辞書

`meltype.dic` は、Mozc の辞書データ (`src/data/dictionary_oss`) に次を組み合わせて生成します。

- Meltype の語の辞書 (`dictionaries/words/`) および誤変換を直す語句 (`dictionaries/special/cheap-zenzai-clone.txt`・`zenzai-guesses-wrong.txt`)
- Mozc-UT の辞書 (`UT_DICTIONARIES`)。人名・地名・SudachiDict・NEologd・EDICT2・SKK-JISYO の 6 つで、コストを上げて組み込みます (値の理由は `merge-ut-dictionary.py` の `COST_OFFSET`)。新しい版が出たら `ut-dictionaries-update.yml` が Issue を立てるので、`UT_DICTIONARIES` の commit と SHA-256 を替え、`MOZC-UT-NOTICE.txt` を確かめます

## `meltype.dic` を手元で作る

必要なものは Python 3.10 以降、Git、.NET 11 SDK です。リポジトリのルートから実行します。スクリプトは `MOZC_COMMIT` と `UT_DICTIONARIES` に固定された Mozc と Mozc-UT の辞書データを取得し、Mozc-UT の圧縮ファイルを SHA-256 で検証します。Mozc 本体のビルドは不要です。

Linux・macOS:

`mozc.patch` は、利用者が別に入れた Mozc (OSS 版) とプロファイル・IPC を共有しないためのものです。変換の手順は Core (`src/Meltype.Core/Conversion/Engines/MozcServer.cs`) が Mozc の命令で組み立て、パッチには入れません。

| 箇所 | 消すとどうなるか | パッチを使わない方法 |
| --- | --- | --- |
| `base/system_util.cc`: プロファイルの場所を環境変数 `MELTYPE_MOZC_PROFILE` で受け取る | 利用者が別に入れた Mozc とプロファイル (`~/.config/mozc`) を共有し、その `user_dictionary.db` を Meltype の語で上書きする (Core がデータフォルダーの `mozc/` を指定する) | 無い |
| `ipc/ipc_path_manager.cc`: IPC のキーにプロファイルの場所を混ぜる | 利用者の Mozc と同じ名前のソケットを使い、取り違える | 無い |
| `engine/*`・`session/*`・`protocol/commands.proto`: 文全体の N-best の候補を返す `CONVERT_SENTENCES` の命令を足す (Core の `MozcServer` が使う) | Meltype の変換が Mozc から文全体の候補を受け取れない | 無い |

Google 日本語入力は名前 (`googlejapaneseinput.`・`com.google…`) が違うので、パッチが無くても共有しません。
`mozc_server` は root で起動すると断ります (`base/run_level.cc`)。root で動かした Meltype は、漢字に変換しません。

## ビルド

必要なもの: Linux、clang と Mozc の Linux のビルドに要るライブラリ、Git、[Bazelisk](https://github.com/bazelbuild/bazelisk)、Perl、Python 3.10 以降 (`build-mozc.sh` の先頭に詳しい条件があります)。

```bash
native/mozc/build-mozc.sh
```

初回は Mozc の依存関係 (LLVM など約 1 GB) を取得します。
GitHub Actions では `.github/actions/linux-mozc` が同じスクリプトでビルドし、CI のジョブと配布物のビルドが使います。

Linux では `native/mozc/build-mozc.sh` でビルドします。GitHub Releases の依存ファイルは Bazel の公式ミラー (`mirror.bazel.build`) を先に試し、なければ元の URL から取得します。取得した内容は、依存関係の定義にあるハッシュで Bazel が検証します。

Mozc と Mozc-UT のデータは OS の一時ディレクトリに取得し、スクリプトの終了時に削除します。実行するたびに取得します。`native/dictionary/meltype.dic` が生成されます。
