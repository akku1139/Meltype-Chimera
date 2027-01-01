# Linux 版

利用者向けの説明 (インストール・使い方・困ったとき) は [docs/LINUX.md](../docs/LINUX.md) にあります。

| 部分 | 中身 |
| --- | --- |
| IBus のエンジン (`ibus-engine-meltype-chimera`, Python) | IBus からキーを受け取り、判定の本体に渡して、変換中の文字・候補・確定を入力欄に反映する |
| fcitx5 のアドオン (`fcitx5/`, C++) | fcitx5 からキーを受け取り、判定の本体に渡す |
| 設定アプリ (`meltype-chimera-settings`) | `src/Meltype.Settings` を NativeAOT でビルドしたもの。IBus・fcitx5 の設定と、アプリの一覧の「Meltype-Chimera」から開く |
| 判定の本体 (`libMeltypeNative.so`) | C# の部分 (`src/Meltype.Core`) を NativeAOT で Linux 用のライブラリにしたもの |
| 漢字変換 | Mozc (mozc_server) (`native/mozc`) |
| 文脈を見た変換 (Zenzai) | llama.cpp の llama-server と zenz のモデル (ユーザーが用意する。Meltype には同梱しない) |

全体の仕組み・テストは [docs/dev/DEVELOPMENT.md](../docs/dev/DEVELOPMENT.md) にあります。

fcitx5 のトレイのアイコン (日本語入力はピンクの「あ」、英数は水色の「A」) は `linux/icons/hicolor/` に置き、`linux/make-icons.py` が作ります (`uv run --with fonttools python3 linux/make-icons.py`。手で編集しない)。

## ビルドする

.NET 11 SDK を使います。公式配布物の NativeAOT は glibc 2.34 を基準にビルドします。手元では、`MELTYPE_SYSROOT` を指定しなければビルド環境の glibc が基準になります。古いディストリビューションへ配る場合は [native/build-core-linux.sh](../native/build-core-linux.sh) と [CI の sysroot 設定](../.github/actions/linux-native/action.yml) を参照してください。
パッケージのビルドには変換辞書 `meltype.dic` (`native/dictionary/meltype.dic` に置くか環境変数 `MELTYPE_DIC` で指定。[native/mozc/README.md](../native/mozc/README.md)) が必要です。

Linux でビルドできます (必要なものは `linux/build-cli.sh` の先頭にあります。`--setup` は Arch Linux の pacman で入れます)。

```bash
bash linux/build-cli.sh --setup --all
```

`--all` は、本体のテスト → パッケージの作成までをまとめて行います。できたものは `linux/build/Meltype-linux/` に入ります。

一部だけ行うときは、次のように分けて実行できます。

```bash
linux/build-cli.sh --test            # テストだけ
bash linux/build-cli.sh --build      # ビルドだけ
linux/build-cli.sh --package         # パッケージを作るだけ (Mozc (mozc_server) は無いときと mozc.patch・MOZC_COMMIT が変わったときだけビルドする)
linux/build-cli.sh --mozc --package  # Mozc (mozc_server) も作り直してパッケージにする
```

## インストールする

`--package` で作った `linux/build/Meltype-linux/` が配布物の中身です。このリポジトリーから Arch Linux のパッケージは作りません。Arch Linux は AUR の `meltype-chimera-git` が `linux/build.sh` と `linux/stage.sh` でソースからビルドして配置します。使い方は [docs/LINUX.md](../docs/LINUX.md) にあります。

入力ソースの一覧に Meltype-Chimera が出てこないときは、Linux のセッションを入り直してください。
エンジンの動きを調べるときは、次のように手で起動するとログが見られます。

```bash
ibus restart
sleep 2
pkill -f ibus-engine-meltype-chimera || true
/opt/meltype-chimera/ibus-engine-meltype-chimera --version   # 版だけ確認するとき
/opt/meltype-chimera/ibus-engine-meltype-chimera
```
